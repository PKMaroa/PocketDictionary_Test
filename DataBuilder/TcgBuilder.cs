using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using PocketCards.Models;

namespace DataBuilder;

/// <summary>
/// type-null/PTCG-database의 한국판 카드(data_ko)로 TCG 카드 사전용 JSON(wwwroot/data/tcg)을 만듭니다.
/// 실행: dotnet run --project DataBuilder -- --tcg <PTCG-database를 받은 폴더>
/// 저장소가 크므로 data_ko만 받아 둡니다(git sparse-checkout). 검사를 통과하지 못하면 기존 파일을 건드리지 않습니다.
/// </summary>
public static partial class TcgBuilder
{
    // 공식 사이트(포켓몬코리아)의 예전 이미지 주소. 지금 주소는 사이트(CardImages)가 경로 앞에 붙입니다.
    private const string ImagePrefix = "/data/wmimages/";

    // 사이트의 CardSet.PromoPrefix와 같아야 합니다. 프로모 세트는 시리즈마다 맨 뒤에 둡니다.
    private const string PromoPrefix = "PROMO-";

    private static readonly Dictionary<string, string> Elements = new()
    {
        ["Grass"] = "grass", ["Fire"] = "fire", ["Water"] = "water", ["Lightning"] = "lightning", ["Psychic"] = "psychic",
        ["Fighting"] = "fighting", ["Dark"] = "darkness", ["Darkness"] = "darkness", ["Metal"] = "metal", ["Fairy"] = "fairy",
        ["Dragon"] = "dragon", ["Colorless"] = "colorless",
    };

    // 효과 글의 에너지 이름을 사이트의 에너지 기호(EffectText)로 바꿉니다.
    private static readonly Dictionary<string, string> Symbols = new()
    {
        ["Grass"] = "G", ["Fire"] = "R", ["Water"] = "W", ["Lightning"] = "L", ["Psychic"] = "P", ["Fighting"] = "F",
        ["Darkness"] = "D", ["Dark"] = "D", ["Metal"] = "M", ["Fairy"] = "Y", ["Dragon"] = "N", ["Colorless"] = "C",
    };

    // 세트 이름 앞에 붙은 게임·시리즈 이름. 팩 필터에서 시리즈 아래에 두므로 뗍니다.
    private static readonly string[] NamePrefixes =
        ["포켓몬 카드 게임 ", "스칼렛&바이올렛 ", "소드&실드 ", "소드 & 실드 ", "썬&문 ", "XY BREAK ", "XY ", "BW ", "DP ", "MEGA ", "강화 확장팩 ", "확장팩 "];

    public static int Run(string root, string source)
    {
        try
        {
            var folder = Path.Combine(source, "data_ko");
            if (!Directory.Exists(folder)) throw new InvalidDataException($"{folder} 폴더가 없습니다.");
            var output = Path.Combine(root, "PocketCards", "wwwroot", "data", "tcg");
            var rules = JsonSerializer.Deserialize<KeywordRule[]>(File.ReadAllText(Path.Combine(root, "PocketCards", "json", "tcg-keywords.json")), Json.Read)!;

            var sources = Directory.EnumerateFiles(folder, "*.json", SearchOption.AllDirectories)
                .Select(f => ReadSource(f)).OfType<Source>().ToList();
            var (cards, prints, sets) = Build(sources, new Keywords(rules));
            Validate(cards, prints, sets, Path.Combine(output, "prints.json"));

            Directory.CreateDirectory(output);
            Write("cards.json", cards);
            Write("prints.json", prints);
            Write("sets.json", sets);
            Write("keywords.json", rules.Select(r => new KeywordDto(r.Id, r.Category, r.Name)));

            Console.WriteLine($"TCG 카드 {cards.Count}종, 수록 {prints.Count}장, 세트 {sets.Values.Sum(s => s.Count)}개");
            Console.WriteLine($"키워드가 있는 카드: {cards.Count(c => c.Keywords is not null)}종, 지목하는 카드가 있는 카드: {cards.Count(c => c.Mentions is not null)}종");
            foreach (var rule in rules.Where(r => r.Pattern is not null))
            {
                var count = cards.Count(c => c.Keywords?.Contains(rule.Id) == true);
                if (count == 0) Console.WriteLine($"카드가 없는 키워드: {rule.Id} {rule.Name}");
            }
            return 0;

            void Write<T>(string file, T data) => File.WriteAllText(Path.Combine(output, file), JsonSerializer.Serialize(data, Json.Write));
        }
        catch (Exception ex) when (ex is IOException or JsonException or InvalidDataException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"TCG 데이터를 만들지 못했습니다. 기존 파일은 그대로입니다: {ex.Message}");
            return 1;
        }
    }

    /// <summary>카드 파일 하나. 공식 사이트를 읽은 결과라 빠지거나 형식이 다른 값이 있어 하나씩 확인하며 읽습니다.</summary>
    private sealed record Source(
        string KoId, string Name, string CardType, string? Image, string Series, string SetCode, string SetName,
        string Number, string? Rarity, string? Regulation, string? Stage, int? Hp, string[] Types, string? Weakness, string? Resistance,
        int? Retreat, AttackDto[] Attacks, EffectDto? Ability, string? Effect, string[] Tags);

    private static Source? ReadSource(string file)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(file));
        var c = doc.RootElement;
        var koId = Text(c, "ko_id");
        var name = Text(c, "name");
        var img = Text(c, "img");
        if (koId is null || name is null || img is null) return null;

        // ".../data/wmimages/MEGA/M2/M2_001.png" -> "MEGA/M2/M2_001"
        var index = img.IndexOf(ImagePrefix, StringComparison.Ordinal);
        var image = index < 0 ? null : Path.ChangeExtension(img[(index + ImagePrefix.Length)..], null);
        var folders = image?.Split('/') ?? [];
        var series = folders.Length > 2 ? folders[0] : "ETC";

        var setCode = Text(c, "set_name") ?? (folders.Length > 2 ? folders[1] : "ETC");
        // 프로모는 여러 시리즈의 카드가 한 세트에 섞여 있어 시리즈별로 나눕니다. 카드 번호가 SVP, SP, SMP, MP로 시작하는 카드도 프로모입니다.
        if (setCode is "promo" or "dppromo" || PromoIdRegex().IsMatch(koId)) setCode = PromoPrefix + series;

        return new Source(
            koId, CardName(name), Text(c, "card_type") ?? "", image, series, setCode, Text(c, "set_full_name") ?? setCode,
            // 썬&문 초기의 A 마크는 공식 사이트에 소문자(a)로 적혀 있습니다.
            Text(c, "number") ?? "", Text(c, "rarity"), Text(c, "regulation") is { } reg && reg != "none" ? (reg.Length == 1 ? reg.ToUpperInvariant() : reg) : null,
            Text(c, "stage"), Int(c, "hp"),
            Array(c, "types_en").Select(t => Elements.GetValueOrDefault(t)).OfType<string>().ToArray(),
            FirstType(c, "weakness"), FirstType(c, "resistance"), Int(c, "retreat"),
            Items(c, "attacks").Select(ReadAttack).ToArray(),
            Items(c, "abilities").Select(a => Text(a, "name") is { } n && Text(a, "effect") is { } e ? new EffectDto(Clean(n), Effect(e)) : null).FirstOrDefault(a => a is not null),
            Text(c, "effect") is { } effect ? Effect(effect) : null,
            Array(c, "tags"));
    }

    private static AttackDto ReadAttack(JsonElement a)
    {
        // "No Energy Cost"는 에너지가 필요 없는 기술이고, 그 밖의 모르는 값은 버립니다.
        var cost = Array(a, "cost").Select(c => Elements.GetValueOrDefault(c)).OfType<string>().ToArray();
        var damage = Text(a, "damage")?.Replace('＋', '+').Replace('x', '×').Replace('－', '-');
        return new AttackDto(Clean(Text(a, "name") ?? ""), cost, damage, Text(a, "effect") is { } e ? Effect(e) : null);
    }

    private static string? Text(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && v.GetString()!.Trim() is { Length: > 0 } s ? s : null;

    private static int? Int(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n) ? n
        : Text(e, name) is { } s && int.TryParse(s, out var parsed) ? parsed : null;

    private static string[] Array(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Array
            ? v.EnumerateArray().Where(i => i.ValueKind == JsonValueKind.String).Select(i => i.GetString()!.Trim()).Where(s => s.Length > 0).ToArray()
            : [];

    private static IEnumerable<JsonElement> Items(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Array ? v.EnumerateArray().Where(i => i.ValueKind == JsonValueKind.Object) : [];

    private static string? FirstType(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Object
            ? Array(v, "type").Select(t => Elements.GetValueOrDefault(t)).FirstOrDefault(t => t is not null)
            : null;

    // "[s]번개[/s]" 같은 표시와 엑셀에서 옮기며 남은 줄바꿈 표시(_x000D_)를 없앱니다.
    private static string Clean(string text) => SpacesRegex().Replace(MarkupRegex().Replace(text, " "), " ").Trim();

    // 레지에레키 VMAX 한 장은 공식 사이트에 "레지에레키 VMAX [다이맥스]"로 적혀 있어, 다른 VMAX와 같은 이름 꼴로 맞춥니다.
    private static string CardName(string text)
    {
        var name = Clean(text);
        return name.EndsWith(" VMAX [다이맥스]", StringComparison.Ordinal) ? name[..^" [다이맥스]".Length] : name;
    }

    /// <summary>효과 글을 다듬습니다. 에너지 이름은 기호로 바꾸고, 아이콘이 있던 자리에 남은 빈칸을 없앱니다.</summary>
    public static string Effect(string text)
    {
        text = Clean(text);
        text = EnergyNameRegex().Replace(text, m => $"[{Symbols[m.Groups[1].Value]}]").Replace("[ [", "[").Replace("] ]", "]");
        text = StatusSpaceRegex().Replace(text, "$1");
        text = text.Replace("「 ", "「").Replace(" 」", "」").Replace("( ", "(").Replace(" ・ ", "・");
        return SpacesRegex().Replace(text, " ").Trim();
    }

    private static (List<CardDto>, List<PrintDto>, Dictionary<string, List<SetDto>>) Build(List<Source> sources, Keywords keywords)
    {
        var names = sources.Select(s => s.Name).ToHashSet();
        var cards = new Dictionary<string, CardDto>();
        var prints = new List<PrintDto>();
        foreach (var s in sources)
        {
            var card = ToCard(s);
            // 같은 카드(이름, 종류, HP, 기술, 효과가 모두 같은 카드)는 하나로 묶고, 수록은 따로 둡니다.
            var id = "TC_" + Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(card, Json.Write))))[..10];
            if (!cards.ContainsKey(id))
            {
                var mentions = Texts(card).SelectMany(t => MentionRegex().Matches(t).Select(m => m.Groups[1].Value))
                    .Where(n => n != card.Name && names.Contains(n)).Distinct().ToArray();
                var found = keywords.Find(Texts(card));
                cards[id] = card with
                {
                    Id = id,
                    Keywords = found.Length > 0 ? found : null,
                    Mentions = mentions.Length > 0 ? mentions : null,
                };
            }
            prints.Add(new PrintDto(s.SetCode, int.TryParse(DigitsRegex().Match(s.Number).Value, out var n) ? n : 0, id,
                s.Rarity ?? "none", null, Key: s.KoId, Image: s.Image, Regulation: s.Regulation));
        }

        // 공식 사이트에 출시일이 없어, 카드 번호(BS2025014001: 2025년의 14번째 확장팩)로 세트의 순서를 정합니다.
        // 같은 해 안에서는 확장팩, 덱, 그 밖의 순서이고, 날짜는 순서를 정하는 데만 씁니다(사이트는 연도만 보여 줍니다).
        var dates = sources.GroupBy(s => s.SetCode).ToDictionary(g => g.Key, g => g.Select(s => Order(s.KoId)).OfType<DateOnly>().DefaultIfEmpty(DateOnly.MaxValue).Min());
        var setSeries = sources.GroupBy(s => s.SetCode).ToDictionary(g => g.Key, g => g.GroupBy(s => s.Series).MaxBy(x => x.Count())!.Key);
        // 프로모는 출시 순서를 알 수 없어 그 시리즈의 가장 새 세트와 같은 날짜로 둡니다.
        foreach (var code in dates.Keys.Where(c => c.StartsWith(PromoPrefix, StringComparison.Ordinal)).ToList())
        {
            var latest = dates.Where(d => !d.Key.StartsWith(PromoPrefix, StringComparison.Ordinal) && setSeries[d.Key] == setSeries[code] && d.Value != DateOnly.MaxValue).Select(d => d.Value);
            dates[code] = latest.DefaultIfEmpty(dates[code]).Max();
        }

        var sets = sources.GroupBy(s => s.SetCode)
            .Select(g => (Series: setSeries[g.Key], Set: new SetDto(g.Key, dates[g.Key].ToString("yyyy-MM-dd"),
                new Dictionary<string, string> { ["ko"] = SetName(g.Key, g.First().SetName, setSeries[g.Key]) }, null)))
            .GroupBy(s => s.Series)
            .ToDictionary(g => g.Key, g => g.Select(s => s.Set).OrderBy(s => s.ReleaseDate, StringComparer.Ordinal).ThenBy(s => s.Code, StringComparer.Ordinal).ToList());
        return (cards.Values.ToList(), prints, sets);
    }

    private static DateOnly? Order(string koId)
    {
        var m = OrderRegex().Match(koId);
        if (!m.Success) return null;
        var rank = m.Groups[1].Value switch { "BS" => 0, "ST" or "EN" => 1, _ => 2 };
        return new DateOnly(int.Parse(m.Groups[2].Value), 1, 1).AddDays(Math.Min(rank * 120 + int.Parse(m.Groups[3].Value), 364));
    }

    private static string SetName(string code, string fullName, string series)
    {
        if (code.StartsWith(PromoPrefix, StringComparison.Ordinal)) return $"{series} 프로모";
        // "스칼렛&바이올렛 강화 확장팩 「트리플렛비트」"처럼 「」 안이 세트의 이름입니다.
        if (BracketRegex().Match(fullName) is { Success: true } m) return m.Groups[1].Value.Trim();
        var name = fullName;
        foreach (var prefix in NamePrefixes)
            if (name.StartsWith(prefix, StringComparison.Ordinal) && name.Length > prefix.Length) name = name[prefix.Length..];
        return name.Trim();
    }

    private static CardDto ToCard(Source s)
    {
        var type = s.CardType;
        var trainer = type.StartsWith("아이템") ? "item"
            : type.StartsWith("서포트") || type.StartsWith("서포터") ? "supporter"
            : type.StartsWith("포켓몬의 도구") ? "tool"
            : type.StartsWith("스타디움") ? "stadium"
            : type.StartsWith("기본 에너지") || type.StartsWith("특수 에너지") ? "energy"
            : null;
        if (trainer is not null || s.Hp is null)
        {
            var kind = type.StartsWith("기본 에너지") ? "basicenergy" : type.StartsWith("특수 에너지") ? "specialenergy" : null;
            return new CardDto("", s.Name, Type: trainer ?? "item", TrainerEffect: s.Effect, Kind: kind);
        }

        return new CardDto("", s.Name,
            Type: "pokemon", Elements: s.Types.Length > 0 ? s.Types : null, Stage: Stage(s), Hp: s.Hp, RetreatCost: s.Retreat ?? 0,
            Weakness: s.Weakness, Ability: s.Ability, Attacks: s.Attacks.Length > 0 ? s.Attacks : null, Kind: PokemonKind(s), Resistance: s.Resistance);
    }

    private static string Stage(Source s) => s.Stage switch
    {
        "1진화" => "1",
        "2진화" => "2",
        "M진화" => "mega",
        "BREAK진화" => "break",
        { } stage when stage.StartsWith("기본") => "basic",
        _ => s.CardType switch
        {
            "V진화" => "vevolve",
            "레벨업" => "levelup",
            "복원" => "restored",
            "V-UNION" => "vunion",
            { } t when t.StartsWith("1진화") => "1",
            { } t when t.StartsWith("2진화") => "2",
            _ => "basic",
        },
    };

    private static string PokemonKind(Source s)
    {
        var name = s.Name;
        if (name.EndsWith(" ex", StringComparison.Ordinal)) return "ex";
        if (VRegex().IsMatch(name) || s.CardType is "V진화" or "V-UNION") return "v";
        if (name.EndsWith("GX", StringComparison.Ordinal)) return "gx";
        if (name.EndsWith("EX", StringComparison.Ordinal)) return "oldex";
        if (name.StartsWith("찬란한 ", StringComparison.Ordinal) || s.Tags.Contains("찬란한")) return "radiant";
        if (name.Contains("프리즘스타") || s.Tags.Any(t => t.StartsWith("프리즘스타"))) return "prism";
        return "pokemon";
    }

    private static IEnumerable<string> Texts(CardDto card) =>
        (card.Attacks ?? []).Select(a => a.Effect).Append(card.Ability?.Effect).Append(card.TrainerEffect).OfType<string>();

    private static void Validate(List<CardDto> cards, List<PrintDto> prints, Dictionary<string, List<SetDto>> sets, string previousPath)
    {
        if (cards.Count == 0) throw new InvalidDataException("카드가 없습니다.");
        if (prints.DistinctBy(p => p.Key).Count() != prints.Count) throw new InvalidDataException("카드 번호(ko_id)가 겹치는 카드가 있습니다.");
        var codes = sets.Values.SelectMany(s => s).Select(s => s.Code).ToHashSet();
        if (prints.Any(p => !codes.Contains(p.Set))) throw new InvalidDataException("세트 목록에 없는 카드가 있습니다.");
        if (prints.Count(p => p.Image is null) > prints.Count / 50) throw new InvalidDataException("이미지 경로가 없는 카드가 너무 많습니다.");

        if (!File.Exists(previousPath)) return;
        var before = JsonSerializer.Deserialize<List<PrintDto>>(File.ReadAllText(previousPath), Json.Read)!.Count;
        if (prints.Count < before * 0.98) throw new InvalidDataException($"카드 수가 {before}장에서 {prints.Count}장으로 줄었습니다.");
    }

    /// <summary>tcg-keywords.json의 규칙을 한국어 효과 글에 적용합니다. 규칙 형식은 Pocket의 keywords.json과 같습니다.</summary>
    private sealed class Keywords(KeywordRule[] rules)
    {
        private readonly (KeywordRule Rule, Regex Include, Regex? Exclude)[] _patterns = rules.Where(r => r.Pattern is not null)
            .Select(r => (r, new Regex(r.Pattern!), r.Exclude is null ? null : new Regex(r.Exclude))).ToArray();
        private readonly Dictionary<string, string> _idByName = rules.ToDictionary(r => r.Name, r => r.Id);

        public string[] Find(IEnumerable<string> texts)
        {
            var list = texts.ToList();
            var found = new HashSet<string>();
            foreach (var (rule, include, exclude) in _patterns)
            {
                if (!list.Any(t => include.IsMatch(t) && exclude?.IsMatch(t) != true)) continue;
                found.Add(rule.Id);
                if (rule.Parent is not null) found.Add(_idByName[rule.Parent]);
            }
            return rules.Select(r => r.Id).Where(found.Contains).ToArray();
        }
    }

    [GeneratedRegex(@"\[/?s\]|\[P\]|_x000D_")] private static partial Regex MarkupRegex();
    [GeneratedRegex(@"(?<![A-Za-z])(Grass|Fire|Water|Lightning|Psychic|Fighting|Darkness|Dark|Metal|Fairy|Dragon|Colorless)(?![A-Za-z])")] private static partial Regex EnergyNameRegex();
    [GeneratedRegex(@"(독|화상|마비|잠듦|혼란|기절|후퇴) (?!에너지)(?=(으로|로|이|가|을|를|은|는|에|하|시|했|할|한|된|되|와|과))")] private static partial Regex StatusSpaceRegex();
    [GeneratedRegex(@"\s+")] private static partial Regex SpacesRegex();
    [GeneratedRegex(@"「([^」]+)」")] private static partial Regex MentionRegex();
    [GeneratedRegex(@"「([^」]+)」")] private static partial Regex BracketRegex();
    [GeneratedRegex(@"\d+")] private static partial Regex DigitsRegex();
    [GeneratedRegex(@"^(BS|ST|EN|PR)(\d{4})(\d{3})")] private static partial Regex OrderRegex();
    [GeneratedRegex(@"\s(V|VMAX|VSTAR|V-UNION)$")] private static partial Regex VRegex();
    [GeneratedRegex(@"^(SVP|SP|SMP|MP)\d")] private static partial Regex PromoIdRegex();
}
