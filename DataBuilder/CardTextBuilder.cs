using System.Formats.Tar;
using System.IO.Compression;
using System.Text.Json;
using System.Text.RegularExpressions;
using PocketCards.Models;

namespace DataBuilder;

using TsObject = Dictionary<string, object?>;

/// <summary>
/// 언어별 카드 이름, 기술, 효과를 만듭니다. 찾는 순서는 다음과 같습니다.
/// 1. PocketCards/json/card-texts.{언어}.json  2. TCGdex의 같은 카드  3. 영어 원문이 같은 다른 카드의 글
/// 4. 숫자만 다른 문장의 글. 그래도 없으면 비워 둡니다(다른 언어로 대신하지 않습니다).
/// </summary>
public static partial class CardTextBuilder
{
    private const string TcgdexUrl = "https://codeload.github.com/tcgdex/cards-database/tar.gz/refs/heads/master";
    private const string Folder = "/data/Pokémon TCG Pocket/";

    // 사이트 언어 코드, 카드 이름 파일의 코드, TCGdex의 언어 키
    private static readonly (string Site, string Names, string[] Tcgdex)[] Languages =
    [
        ("ko_KR", "ko", ["ko"]), ("ja_JP", "ja", ["ja"]), ("zh_TW", "zh", ["zh-tw"]), ("fr_FR", "fr", ["fr"]), ("de_DE", "de", ["de"]),
        ("es_ES", "es", ["es"]), ("it_IT", "it", ["it"]), ("pt_BR", "pt", ["pt-br", "pt"]),
    ];

    public static async Task<Dictionary<string, Dictionary<string, CardTextDto>>> BuildAsync(
        HttpClient http, string namesUrl, List<CardDto> cards, List<PrintDto> prints, string supplementFolder)
    {
        var archiveTask = http.GetByteArrayAsync(TcgdexUrl);
        var nameTasks = Languages.ToDictionary(l => l.Site, l => http.GetStringAsync($"{namesUrl}/cards.{l.Names}.json"));
        await Task.WhenAll(nameTasks.Values.Append<Task>(archiveTask));

        var cardIdByPrint = prints.ToDictionary(p => (p.Set, p.Number), p => p.CardId);
        var official = ReadTcgdex(await archiveTask, cardIdByPrint);
        var result = new Dictionary<string, Dictionary<string, CardTextDto>>
        {
            ["en_US"] = cards.ToDictionary(c => c.Id, c => new CardTextDto(
                c.EnglishName ?? c.Name,
                c.Ability is null ? null : new LocalTextDto(c.Ability.Name, c.Ability.Effect),
                c.Attacks?.Select(a => new LocalTextDto(a.Name, a.Effect)).ToArray(), c.TrainerEffect)),
        };

        foreach (var (site, _, keys) in Languages)
        {
            var names = new Dictionary<string, string>();
            foreach (var n in JsonSerializer.Deserialize<List<NameSource>>(await nameTasks[site], Json.Read)!)
                if (cardIdByPrint.TryGetValue((n.Set, n.Number), out var id)) names.TryAdd(id, n.Name);

            var path = Path.Combine(supplementFolder, $"card-texts.{site}.json");
            var supplement = File.Exists(path)
                ? JsonSerializer.Deserialize<Dictionary<string, SupplementSource>>(File.ReadAllText(path), Json.Read)!
                : [];
            result[site] = BuildLanguage(cards, names, official, keys, supplement);
        }
        return result;
    }

    private static Dictionary<string, CardTextDto> BuildLanguage(
        List<CardDto> cards, Dictionary<string, string> names, Dictionary<string, List<TsObject>> official, string[] keys,
        Dictionary<string, SupplementSource> supplement)
    {
        // 카드마다 바로 알 수 있는 글을 먼저 모으고, 영어 원문을 열쇠로 다른 카드에서도 다시 씁니다.
        var direct = cards.ToDictionary(c => c.Id, c => Direct(c, official.GetValueOrDefault(c.Id, []), keys, supplement.GetValueOrDefault(c.Id)));
        var known = new Dictionary<string, string>();
        foreach (var card in cards)
        {
            var text = direct[card.Id];
            Learn(card.Ability?.Name, text.Ability?.Name);
            Learn(card.Ability?.Effect, text.Ability?.Effect);
            Learn(card.TrainerEffect, text.TrainerEffect);
            foreach (var (attack, local) in (card.Attacks ?? []).Zip(text.Attacks ?? []))
            {
                Learn(attack.Name, local.Name);
                Learn(attack.Effect, local.Effect);
            }
        }
        var templates = known.GroupBy(k => Number().Replace(k.Key, "#")).ToDictionary(g => g.Key, g => g.First());

        return cards.ToDictionary(c => c.Id, c =>
        {
            var text = direct[c.Id];
            return new CardTextDto(
                names.GetValueOrDefault(c.Id, c.Name),
                c.Ability is null ? null : Fill(c.Ability.Name, c.Ability.Effect, text.Ability),
                c.Attacks?.Select((a, i) => Fill(a.Name, a.Effect, text.Attacks?[i])).ToArray(),
                Find(c.TrainerEffect, text.TrainerEffect));
        });

        void Learn(string? english, string? local)
        {
            if (english is not null && local is not null) known.TryAdd(Normalize(english), local);
        }

        LocalTextDto Fill(string name, string? effect, LocalTextDto? text) => new(Find(name, text?.Name), Find(effect, text?.Effect));

        string? Find(string? english, string? local)
        {
            if (english is null || local is not null) return local;
            var key = Normalize(english);
            if (known.TryGetValue(key, out var same)) return same;
            return templates.TryGetValue(Number().Replace(key, "#"), out var similar) ? ReplaceNumbers(similar.Key, similar.Value, key) : null;
        }
    }

    private static CardTextDto Direct(CardDto card, List<TsObject> sources, string[] keys, SupplementSource? supplement)
    {
        LocalTextDto? ability = null;
        if (card.Ability is not null)
            ability = new LocalTextDto(
                supplement?.Ability?.Name ?? Official("abilities", card.Ability.Name, 0, "name"),
                supplement?.Ability?.Effect ?? Official("abilities", card.Ability.Name, 0, "effect"));

        var attacks = card.Attacks?.Select((a, i) => new LocalTextDto(
            supplement?.Attacks?.ElementAtOrDefault(i)?.Name ?? Official("attacks", a.Name, i, "name"),
            a.Effect is null ? null : supplement?.Attacks?.ElementAtOrDefault(i)?.Effect ?? Official("attacks", a.Name, i, "effect"))).ToArray();

        var trainer = card.TrainerEffect is null ? null
            : supplement?.TrainerEffect ?? sources.Select(s => Local(s.GetValueOrDefault("effect"))).FirstOrDefault(t => t is not null);
        return new CardTextDto(card.Name, ability, attacks, trainer);

        string? Official(string list, string englishName, int index, string field)
        {
            foreach (var source in sources)
            {
                var items = (source.GetValueOrDefault(list) as List<object?> ?? []).OfType<TsObject>().ToList();
                var item = items.FirstOrDefault(i => (i.GetValueOrDefault("name") as TsObject)?.GetValueOrDefault("en") is string en && Normalize(en) == Normalize(englishName))
                    ?? items.ElementAtOrDefault(index);
                if (Local(item?.GetValueOrDefault(field)) is { } text) return text;
            }
            return null;
        }

        string? Local(object? value) => value is not TsObject texts ? null
            : keys.Select(k => texts.GetValueOrDefault(k) as string).Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => Clean(t!)).FirstOrDefault();
    }

    private static Dictionary<string, List<TsObject>> ReadTcgdex(byte[] archive, Dictionary<(string, int), string> cardIdByPrint)
    {
        var setCodes = new Dictionary<string, string>();
        var files = new List<(string Set, int Number, string Source)>();
        using var tar = new TarReader(new GZipStream(new MemoryStream(archive), CompressionMode.Decompress));
        while (tar.GetNextEntry() is { } entry)
        {
            var at = entry.Name.IndexOf(Folder, StringComparison.Ordinal);
            if (at < 0 || entry.DataStream is null || !entry.Name.EndsWith(".ts")) continue;
            var source = new StreamReader(entry.DataStream).ReadToEnd();
            var parts = entry.Name[(at + Folder.Length)..^3].Split('/');
            if (parts.Length == 1) setCodes[parts[0]] = SetId().Match(source).Groups[1].Value.Replace("P-", "PROMO-");
            else if (int.TryParse(parts[1], out var number)) files.Add((parts[0], number, source));
        }
        if (files.Count == 0) throw new InvalidDataException("TCGdex에서 카드 글을 찾지 못했습니다.");

        var result = new Dictionary<string, List<TsObject>>();
        foreach (var (set, number, source) in files)
        {
            if (!setCodes.TryGetValue(set, out var code) || !cardIdByPrint.TryGetValue((code, number), out var id)) continue;
            if (!result.TryGetValue(id, out var list)) result[id] = list = [];
            list.Add(TsLiteral.ParseConst(source));
        }
        return result;
    }

    /// <summary>원문의 숫자와 번역문의 숫자가 빈틈없이 짝지어질 때만 바꿉니다.</summary>
    private static string? ReplaceNumbers(string fromEnglish, string local, string toEnglish)
    {
        var from = Number().Matches(fromEnglish).Select(m => m.Value).ToList();
        var to = Number().Matches(toEnglish).Select(m => m.Value).ToList();
        if (from.Distinct().Count() != from.Count) return null;
        var counts = Number().Matches(local).GroupBy(m => m.Value).ToDictionary(g => g.Key, g => g.Count());
        if (from.Where((n, i) => n != to[i]).Any(n => counts.GetValueOrDefault(n) != 1)) return null;
        return Number().Replace(local, m => from.IndexOf(m.Value) is >= 0 and var i ? to[i] : m.Value);
    }

    private static string Normalize(string english) =>
        Spaces().Replace(Braces().Replace(english, "[$1]").Replace('’', '\'').Replace('−', '-'), " ").Trim();

    /// <summary>TCGdex의 글에 남아 있는 게임 내부 태그를 정리합니다.</summary>
    public static string Clean(string text)
    {
        text = text.Replace("[Text:AdditionalName v=\"ADDITIONAL_NAME_Alora\" type=\"region\" ]", "알로라");
        text = NoBreak().Replace(text, "$1$2");
        text = Tag().Replace(text, " ");
        text = text.Replace("eul_reul", "을").Replace("Basic Pokémon기본", "기본")
            .Replace("i_라면", "이라면").Replace("{ex}", "ex").Replace("를 1에너지 1개만큼", "를 [C]에너지 1개만큼");
        text = Braces().Replace(text, "[$1]");
        // 태그와 함께 빠진 조사를 채웁니다: 「깨비물거미」 있을 때 -> 「깨비물거미」가 있을 때
        text = MissingSubject().Replace(text, m => $"{m.Groups[1].Value}」{(EndsWithConsonant(m.Groups[1].Value) ? "이" : "가")} {m.Groups[2].Value}");
        text = MissingObject().Replace(text, m => $"{m.Groups[1].Value}」{(EndsWithConsonant(m.Groups[1].Value) ? "을" : "를")} {m.Groups[2].Value}");
        return Spaces().Replace(text, " ").Trim();
    }

    private static bool EndsWithConsonant(string word) => word[^1] is >= '가' and <= '힣' && (word[^1] - '가') % 28 != 0;

    [GeneratedRegex(@"\d+")]
    private static partial Regex Number();
    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
    [GeneratedRegex(@"\{([A-Z])\}")]
    private static partial Regex Braces();
    [GeneratedRegex("""\bid:\s*["']([^"']+)""")]
    private static partial Regex SetId();
    [GeneratedRegex(@"\[/?(?:Text|Ctrl):[^\]]*\]")]
    private static partial Regex Tag();
    [GeneratedRegex(@"(?:\{[A-Z]\}|\d+|[A-Za-z]+)([×+\-])\s*(\d+[^\[\d]{0,6})\[/Ctrl:NoBreak\]")]
    private static partial Regex NoBreak();
    [GeneratedRegex(@"([^「」]+)」 (있)")]
    private static partial Regex MissingSubject();
    [GeneratedRegex(@"([^「」]+)」 (1마리 선택)")]
    private static partial Regex MissingObject();
}
