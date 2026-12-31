using System.Text.Json;
using System.Text.RegularExpressions;
using PocketCards.Models;

/// <summary>
/// 화면 글의 번역(PocketCards/wwwroot/i18n)을 검사합니다. 화면 글은 코드의 T["한국어"]와 Labels, keywords.json, updates.json에서 모읍니다.
/// 실행: dotnet run --project DocGen -- --translations   (검사만 합니다. 산출물을 만들 때도 먼저 검사합니다.)
/// </summary>
static class Translations
{
    /// <returns>빠졌거나 잘못된 번역이 없으면 true. 업데이트 내역의 번역은 없어도 되므로(한국어로 나옵니다) 알리기만 합니다.</returns>
    public static bool Check(string root)
    {
        var site = Path.Combine(root, "PocketCards");
        var needed = CodeTexts(site).Concat(LabelTexts()).Concat(KeywordTexts(site)).ToHashSet();
        var optional = UpdateTexts(site).ToHashSet();
        var ok = true;
        foreach (var (language, _, _) in Labels.Languages.Skip(1))
        {
            var texts = JsonSerializer.Deserialize(File.ReadAllText(Path.Combine(site, "wwwroot", "i18n", $"{language}.json")), SiteJsonContext.Default.DictionaryStringString)!;
            Report("번역 없음", needed.Except(texts.Keys), fail: true);
            Report("{0}, **, [[ ]] 표시가 원문과 다름", texts.Where(t => t.Value.Split("||").Any(v => Marks(v) != Marks(t.Key))).Select(t => t.Key), fail: true);
            Report("업데이트 내역 번역 없음(한국어로 표시)", optional.Except(texts.Keys), fail: false);
            // 카드·기술 이름 키워드는 카드 글에 그 언어 이름이 없을 때만 적습니다.
            Report("쓰지 않는 번역", texts.Keys.Except(needed).Except(optional).Except(NameKeywordTexts(site)), fail: false);

            void Report(string problem, IEnumerable<string> keys, bool fail)
            {
                var list = keys.ToList();
                if (list.Count == 0) return;
                if (fail) ok = false;
                Console.WriteLine($"{(fail ? "[오류]" : "[알림]")} {language} {problem}: {list.Count}개");
                foreach (var key in list) Console.WriteLine($"    {key}");
            }
        }
        Console.WriteLine($"화면 글 {needed.Count}개, 업데이트 내역 {optional.Count}개, 번역 {(ok ? "이상 없음" : "확인 필요")}");
        return ok;
    }

    // 번역에서도 그대로 있어야 하는 표시: 값 자리({0}), 굵은 글씨(**)와 칩의 개수, 칩의 에너지 아이콘
    private static string Marks(string text) => string.Join(' ',
        Regex.Matches(text, @"\{\d").Select(m => m.Value).Distinct().Order()
            .Append($"**{Regex.Matches(text, @"\*\*").Count}").Append($"[[{Regex.Matches(text, @"\[\[").Count}").Append($"]]{Regex.Matches(text, @"\]\]").Count}")
            .Concat(Regex.Matches(text, @"\[\[([a-z]+):").Select(m => m.Value).Order()));

    private static IEnumerable<string> CodeTexts(string site) =>
        Directory.EnumerateFiles(site, "*.*", SearchOption.AllDirectories)
            .Where(f => Path.GetExtension(f) is ".razor" or ".cs" && !Regex.IsMatch(Path.GetRelativePath(site, f), @"^(bin|obj)[\\/]"))
            // 주석에 적은 예시는 빼고 봅니다.
            .SelectMany(f => File.ReadLines(f).Where(line => !line.TrimStart().StartsWith("//")).SelectMany(line => Regex.Matches(line, @"\bT\[""((?:[^""\\]|\\.)*)""")))
            .Select(m => Regex.Unescape(m.Groups[1].Value));

    private static IEnumerable<string> LabelTexts() =>
        new[] { Labels.Elements, Labels.Types, Labels.Stages, Labels.Abilities, Labels.Rarities, Labels.Sorts }.SelectMany(l => l).Select(l => l.Name)
            .Concat(Labels.Languages.Select(l => l.Country))
            // TCG 카드 사전의 선택지와 시리즈 이름
            .Concat(new[] { CardGame.Tcg.Types, CardGame.Tcg.Rarities, CardGame.Tcg.Stages }.SelectMany(l => l).Select(l => l.Name))
            .Concat(CardGame.Tcg.SeriesNames.Values).Append(CardGame.Pocket.SeriesName)
            .Where(name => name.Any(c => c is >= '가' and <= '힣')); // "◇◇"처럼 기호뿐인 이름은 번역하지 않습니다.

    // Pocket과 TCG 키워드. TCG 키워드는 Pocket과 같은 번호를 다시 쓰므로 Id로 한 번만 셉니다.
    private static List<KeywordDto> Keywords(string site) =>
        new[] { "keywords.json", Path.Combine("tcg", "keywords.json") }
            .Select(f => Path.Combine(site, "wwwroot", "data", f)).Where(File.Exists)
            .SelectMany(f => JsonSerializer.Deserialize(File.ReadAllText(f), SiteJsonContext.Default.ListKeywordDto)!)
            .DistinctBy(k => (k.Id, k.Name)).ToList();

    private static bool IsNumbered(KeywordDto keyword) => Regex.IsMatch(keyword.Id, @"^[KT]\d+$");

    private static IEnumerable<string> KeywordTexts(string site) =>
        Keywords(site).SelectMany(k => IsNumbered(k) ? [k.Category, k.Name] : new[] { k.Category });

    private static IEnumerable<string> NameKeywordTexts(string site) => Keywords(site).Where(k => !IsNumbered(k)).Select(k => k.Name);

    private static IEnumerable<string> UpdateTexts(string site) =>
        JsonSerializer.Deserialize(File.ReadAllText(Path.Combine(site, "wwwroot", "updates.json")), SiteJsonContext.Default.ListUpdateDto)!
            .SelectMany(u => u.Sections).SelectMany(s => s.Items.Prepend(s.Title));
}
