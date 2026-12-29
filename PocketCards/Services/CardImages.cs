using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using PocketCards.Models;

namespace PocketCards.Services;

/// <summary>
/// 선택한 언어의 카드 이미지 주소를 만듭니다. 구글 드라이브 이미지가 기본이고,
/// 목록에 없는 카드나 드라이브 오류일 때만 GitHub의 영문 이미지를 씁니다.
/// </summary>
public sealed class CardImages(HttpClient http)
{
    private const string BackupRepo = "flibustier/pokemon-tcg-exchange";

    private readonly Dictionary<string, Dictionary<string, string>> _files = [];

    public string Language { get; private set; } = UiText.Korean;

    /// <summary><see cref="LoadAsync"/>로 받아 둔 언어로 바꿉니다.</summary>
    public void Use(string language) => Language = language;

    public IReadOnlyList<string> Urls(Card card, bool large)
    {
        var urls = new List<string>();
        // "-rw"를 붙이면 원본 PNG 대신 더 작은 WebP로 받습니다.
        if (_files.GetValueOrDefault(Language)?.GetValueOrDefault(card.Id) is { } fileId)
            urls.Add($"https://lh3.googleusercontent.com/d/{fileId}=w{(large ? 600 : 320)}-rw");

        // jsDelivr는 이 저장소의 일부 파일에 403을 돌려주므로 GitHub 원본 주소도 둡니다.
        var file = $"public/images/thumbnails/{card.Set.Code}/{card.Number}.webp";
        urls.Add($"https://cdn.jsdelivr.net/gh/{BackupRepo}@main/{file}");
        urls.Add($"https://raw.githubusercontent.com/{BackupRepo}/main/{file}");
        return urls;
    }

    public async Task LoadAsync(string language)
    {
        if (_files.ContainsKey(language)) return;
        try
        {
            _files[language] = (await http.GetFromJsonAsync($"data/images/{language}.json", SiteJsonContext.Default.DictionaryStringString))!;
        }
        catch (Exception ex) when (ex is HttpRequestException { StatusCode: HttpStatusCode.NotFound } or JsonException)
        {
            // 목록을 공개 저장소에 올리지 않은 경우입니다. 개발 서버는 없는 파일에 404 대신 index.html을 돌려줍니다.
            _files[language] = [];
        }
    }
}
