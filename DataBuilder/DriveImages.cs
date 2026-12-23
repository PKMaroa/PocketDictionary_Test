using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DataBuilder;

/// <summary>image-map.json의 드라이브 폴더 목록을 읽어 언어별 "세트-번호 -> 파일 ID" 표를 만듭니다.</summary>
public static partial class DriveImages
{
    public const string Korean = "ko_KR";

    public static ImageMapSource ReadMap(string path) =>
        JsonSerializer.Deserialize<ImageMapSource>(File.ReadAllText(path), Json.Read)!;

    /// <summary>한국어는 image-map.json에 파일 ID가 있어 드라이브를 조회하지 않습니다.</summary>
    public static Dictionary<string, string> KoreanFiles(ImageMapSource map) =>
        map.Images.ToDictionary(i => $"{i.Set}-{i.Number}", i => i.DriveFileId);

    /// <summary>다른 언어는 공개 폴더의 목록 페이지에서 파일 이름으로 찾습니다.</summary>
    public static async Task<Dictionary<string, Dictionary<string, string>>> ListOtherLanguagesAsync(HttpClient http, ImageMapSource map)
    {
        var jobs = map.DriveFolders
            .SelectMany(s => s.Value.Languages.Where(l => l.Key != Korean).Select(l => (Set: s.Key, Language: l.Key, FolderId: l.Value)))
            .ToList();
        var imagesBySet = map.Images.ToLookup(i => i.Set);
        var result = jobs.Select(j => j.Language).Distinct().ToDictionary(l => l, _ => new Dictionary<string, string>());

        await Parallel.ForEachAsync(jobs, new ParallelOptions { MaxDegreeOfParallelism = 6 }, async (job, cancel) =>
        {
            var files = await ListFolderAsync(http, job.FolderId, cancel);
            var byName = files.GroupBy(f => f.Name).ToDictionary(g => g.Key, g => g.First().Id);
            var byKey = files.ToLookup(f => ImageKey().Match(f.Name).Groups[1].Value);

            foreach (var image in imagesBySet[job.Set])
            {
                // 파일 이름에 언어 코드가 있으면 바꾸고, 그래도 없으면 이미지 키가 같은 파일이 하나뿐일 때만 씁니다.
                if (!byName.TryGetValue(image.DriveFile.Replace(Korean, job.Language), out var id))
                {
                    var same = byKey[image.ImageKey].ToList();
                    if (same.Count != 1) continue;
                    id = same[0].Id;
                }
                lock (result) result[job.Language][$"{image.Set}-{image.Number}"] = id;
            }
        });
        return result;
    }

    private static async Task<List<(string Id, string Name)>> ListFolderAsync(HttpClient http, string folderId, CancellationToken cancel)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                var html = await http.GetStringAsync($"https://drive.google.com/embeddedfolderview?id={folderId}", cancel);
                var files = Entry().Matches(html).Select(m => (m.Groups[1].Value, WebUtility.HtmlDecode(m.Groups[2].Value))).ToList();
                if (files.Count > 0) return files;
                throw new InvalidDataException($"드라이브 폴더가 비어 있거나 목록 형식이 바뀌었습니다: {folderId}");
            }
            catch (Exception ex) when (attempt < 3 && ex is (HttpRequestException or InvalidDataException))
            {
                await Task.Delay(TimeSpan.FromSeconds(attempt * 3), cancel);
            }
        }
    }

    [GeneratedRegex(@"^c?((?:PK|TR)_\d{2}_\d{6}_\d{2})")]
    private static partial Regex ImageKey();

    [GeneratedRegex("""id="entry-([\w-]+)".*?class="flip-entry-title">([^<]+)<""", RegexOptions.Singleline)]
    private static partial Regex Entry();
}
