// GitHub의 카드 데이터와 image-map.json(구글 드라이브 이미지)을 합쳐 사이트용 JSON을 만듭니다.
// 실행: dotnet run --project DataBuilder
//       dotnet run --project DataBuilder -- --images   (한국어 외 언어의 드라이브 이미지 목록도 새로 만들기)
//       dotnet run --project DataBuilder -- --tcg <폴더> (TCG 카드 사전 데이터만 만들기. 폴더는 type-null/PTCG-database를 받은 곳: TcgBuilder.cs)
// 검사를 하나라도 통과하지 못하면 기존 파일을 건드리지 않고 종료 코드 1로 끝납니다.

using System.Formats.Tar;
using System.IO.Compression;
using System.Text.Json;
using System.Text.RegularExpressions;
using DataBuilder;
using PocketCards.Models;

const string NamesUrl = "https://raw.githubusercontent.com/flibustier/pokemon-tcg-pocket-database/main/dist";
const string DetailsUrl = "https://codeload.github.com/Vociferix/ptcgp-data/tar.gz/refs/heads/master";

if (Array.IndexOf(args, "--tcg") is var tcg and >= 0)
{
    if (tcg + 1 >= args.Length)
    {
        Console.Error.WriteLine("--tcg 뒤에 PTCG-database를 받은 폴더를 적어 주세요.");
        return 1;
    }
    return TcgBuilder.Run(FindRoot(), args[tcg + 1]);
}

try
{
    var root = FindRoot();
    var output = Path.Combine(root, "PocketCards", "wwwroot", "data");
    var imageMapPath = Path.Combine(root, "PocketCards", "json", "image-map.json");

    using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
    var namesTask = http.GetStringAsync($"{NamesUrl}/cards.ko.json");
    var setsTask = http.GetStringAsync($"{NamesUrl}/sets.json");
    var detailsTask = http.GetByteArrayAsync(DetailsUrl);
    await Task.WhenAll(namesTask, setsTask, detailsTask);

    var names = JsonSerializer.Deserialize<List<NameSource>>(await namesTask, Json.Read)!;
    var sets = JsonSerializer.Deserialize<Dictionary<string, List<SetDto>>>(await setsTask, Json.Read)!;
    var details = ReadDetails(await detailsTask);

    var (cards, prints) = Merge(names, details, sets);
    var map = File.Exists(imageMapPath) ? DriveImages.ReadMap(imageMapPath) : null;
    var images = new Dictionary<string, Dictionary<string, string>>();
    if (map is not null)
    {
        if (args.Contains("--images")) images = await DriveImages.ListOtherLanguagesAsync(http, map);
        images[DriveImages.Korean] = DriveImages.KoreanFiles(map);
    }
    Validate(cards, prints, sets, Path.Combine(output, "prints.json"));

    var texts = await CardTextBuilder.BuildAsync(http, NamesUrl, cards, prints, Path.GetDirectoryName(imageMapPath)!);

    var keywords = new KeywordBuilder(Path.GetDirectoryName(imageMapPath)!);
    var mentions = new CardMentions(cards, texts["ko_KR"]);
    cards = cards.Select(c => c with
    {
        Keywords = keywords.Find(c).Concat(mentions.Find(c)).ToArray() is { Length: > 0 } found ? found : null,
        Mentions = mentions.MentionedBy(c),
    }).ToList();

    Directory.CreateDirectory(Path.Combine(output, "images"));
    Directory.CreateDirectory(Path.Combine(output, "texts"));
    Write("cards.json", cards);
    Write("prints.json", prints);
    Write("sets.json", sets);
    Write("keywords.json", keywords.Keywords.Concat(mentions.Keywords));
    foreach (var (language, cardTexts) in texts) Write($"texts/{language}.json", cardTexts);

    Console.WriteLine($"하이클래스팩 재수록(같은 일러스트): {string.Join(", ", prints.Where(p => p.Reprint == true).GroupBy(p => p.Set).Select(g => $"{g.Key} {g.Count()}장"))}");
    Console.WriteLine($"카드 {cards.Count}종, 수록 {prints.Count}장, 세트 {sets.Values.Sum(s => s.Count)}개");
    Report("상세 정보가 없는 카드", cards.Where(c => c.Type is null).Select(c => $"{c.Id} {c.Name}"));
    Console.WriteLine($"효과가 이름으로 지목하는 카드와 기술: {mentions.Keywords.Count}개");
    Report("규칙으로 키워드를 붙인 새 카드", cards.Where(c => c.Type is not null && !keywords.IsKnown(c)).Select(c => $"{c.Id} {c.Name}"));
    Report("card-keywords.json과 지금 규칙의 결과가 다른 카드", cards.Where(c => c.Type is not null && keywords.IsKnown(c) && !keywords.Classify(c).SequenceEqual(keywords.Find(c))).Select(c => $"{c.Id} {c.Name}"));
    foreach (var (language, cardTexts) in texts)
        Report($"{language} 글이 빠진 카드", cards.Where(c => IsTextMissing(c, cardTexts[c.Id])).Select(c => $"{c.Id} {c.Name}"));
    if (map is null) Console.WriteLine("image-map.json이 없어 드라이브 이미지 목록은 만들지 않았습니다.");
    foreach (var (language, files) in images.OrderBy(i => i.Key))
    {
        Write($"images/{language}.json", files);
        Report($"{language} 드라이브 이미지가 없는 카드", prints.Select(p => $"{p.Set}-{p.Number}").Where(k => !files.ContainsKey(k)));
    }
    return 0;

    void Write<T>(string file, T data) =>
        File.WriteAllText(Path.Combine(output, file), JsonSerializer.Serialize(data, Json.Write));
}
catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or InvalidDataException)
{
    Console.Error.WriteLine($"데이터를 만들지 못했습니다. 기존 파일은 그대로입니다: {ex.Message}");
    return 1;
}

static bool IsTextMissing(CardDto card, CardTextDto text) =>
    (card.Ability is not null && text.Ability is not { Name: not null, Effect: not null })
    || (card.TrainerEffect is not null && text.TrainerEffect is null)
    || (card.Attacks ?? []).Where((a, i) => text.Attacks![i].Name is null || (a.Effect is not null && text.Attacks[i].Effect is null)).Any();

static string FindRoot()
{
    for (var dir = new DirectoryInfo(Environment.CurrentDirectory); dir is not null; dir = dir.Parent)
        if (File.Exists(Path.Combine(dir.FullName, "PocketCards.sln"))) return dir.FullName;
    throw new InvalidDataException("PocketCards.sln이 있는 폴더 안에서 실행해 주세요.");
}

static List<DetailSource> ReadDetails(byte[] archive)
{
    var result = new List<DetailSource>();
    using var tar = new TarReader(new GZipStream(new MemoryStream(archive), CompressionMode.Decompress));
    while (tar.GetNextEntry() is { } entry)
        if (entry.DataStream is not null && Regex.IsMatch(entry.Name, @"^[^/]+/data/cards/\d+\.json$"))
            result.Add(JsonSerializer.Deserialize<DetailSource>(entry.DataStream, Json.Read)!);
    return result;
}

static (List<CardDto>, List<PrintDto>) Merge(List<NameSource> names, List<DetailSource> details, Dictionary<string, List<SetDto>> sets)
{
    var detailByPrint = new Dictionary<(string, int), DetailSource>();
    foreach (var detail in details)
        foreach (var version in detail.Versions)
            detailByPrint.Add(ToNameKey(version), detail);

    // 영문 이름 -> 한국어 이름. 진화 전 포켓몬 이름에 씁니다.
    var korean = new Dictionary<string, string>();
    foreach (var name in names)
        if (detailByPrint.TryGetValue((name.Set, name.Number), out var detail))
            korean.TryAdd(detail.Name, name.Name);

    var cards = new Dictionary<string, CardDto>();
    var prints = new List<(PrintDto Print, string Illustration)>();
    foreach (var name in names)
    {
        var match = Regex.Match(name.Image ?? "", @"^c?(PK|TR)_(\d{2})_(\d{6})_\d{2}");
        if (!match.Success)
            throw new InvalidDataException($"{name.Set}-{name.Number}의 이미지 이름에서 카드 ID를 찾을 수 없습니다: {name.Image}");

        var id = $"{match.Groups[1].Value}_{match.Groups[3].Value}";
        // 가운데 숫자가 10이면 카드의 기본 일러스트입니다. 끝 번호만 다른 것은 테두리나 반짝임만 다른 같은 그림입니다.
        prints.Add((new PrintDto(name.Set, name.Number, id, name.Rarity, name.Packs), match.Groups[2].Value == "10" ? id : name.Image!));

        // 같은 카드의 일부 수록분에만 상세 정보가 있을 수 있으므로 비어 있으면 채웁니다.
        if (cards.TryGetValue(id, out var known) && known.Type is not null) continue;
        cards[id] = detailByPrint.TryGetValue((name.Set, name.Number), out var d)
            ? ToCard(id, name.Name, d, korean)
            : new CardDto(id, name.Name);
    }
    return (cards.Values.ToList(), MarkReprints(prints, sets));
}

// 하이클래스팩에 다시 실린 카드 중, 더 먼저 나온 세트에 같은 일러스트가 있는 카드를 표시합니다.
// 하이클래스팩에서 처음 나온 일러스트(아트 레어, 색이 다른 포켓몬 등)는 표시하지 않습니다.
static List<PrintDto> MarkReprints(List<(PrintDto Print, string Illustration)> prints, Dictionary<string, List<SetDto>> sets)
{
    var released = sets.Values.SelectMany(s => s).ToDictionary(s => s.Code, s => DateOnly.Parse(s.ReleaseDate));
    var highClass = sets.Values.SelectMany(s => s).Where(s => s.Name.GetValueOrDefault("en", "").StartsWith("Deluxe Pack", StringComparison.Ordinal)).Select(s => s.Code).ToHashSet();
    DateOnly Date(PrintDto print) => released.GetValueOrDefault(print.Set, DateOnly.MaxValue);
    var first = prints.GroupBy(p => p.Illustration).ToDictionary(g => g.Key, g => g.Min(p => Date(p.Print)));
    return prints.Select(p => highClass.Contains(p.Print.Set) && first[p.Illustration] < Date(p.Print) ? p.Print with { Reprint = true } : p.Print).ToList();
}

// 두 저장소의 표기 차이: 프로모 코드(P-A = PROMO-A), SP1의 뮤 3장(28, 29, 30 = -3, -2, -1)
static (string, int) ToNameKey(VersionSource v) =>
    v is { Set: "SP1", Number: >= 28 and <= 30 }
        ? (v.Set, v.Number - 31)
        : (Regex.Replace(v.Set, "^P-", "PROMO-"), v.Number);

static CardDto ToCard(string id, string name, DetailSource d, Dictionary<string, string> korean) => new(
    id, name, d.Name,
    Type: d.CardType == "pokemon" ? "pokemon"
        : d.TrainerEffect?.StartsWith("Play this card as if it were") == true ? "fossil"
        : d.TrainerKind?.ToLowerInvariant(),
    Elements: d.Element?.Select(e => e.ToLowerInvariant()).ToArray(),
    Stage: d.Stage?.Replace("Stage ", "").ToLowerInvariant(),
    Hp: d.Hp, RetreatCost: d.RetreatCost, Weakness: d.Weakness?.ToLowerInvariant(),
    EvolvesFrom: d.EvolvesFrom is null ? null : korean.GetValueOrDefault(d.EvolvesFrom, d.EvolvesFrom),
    Ability: d.Ability,
    Attacks: d.Attacks?.Select(a => new AttackDto(
        a.Name, (a.Cost ?? []).Select(c => c.ToLowerInvariant()).ToArray(),
        a.Damage is null or 0 ? null : $"{a.Damage}{a.DamageSuffix}", a.Effect)).ToArray(),
    TrainerEffect: d.TrainerEffect);

static void Validate(List<CardDto> cards, List<PrintDto> prints, Dictionary<string, List<SetDto>> sets, string previousPath)
{
    if (prints.Any(p => string.IsNullOrEmpty(p.Set) || string.IsNullOrEmpty(p.Rarity)) || cards.Any(c => string.IsNullOrEmpty(c.Name)))
        throw new InvalidDataException("세트, 레어도, 이름 중 빈 값이 있습니다.");
    if (prints.DistinctBy(p => (p.Set, p.Number)).Count() != prints.Count)
        throw new InvalidDataException("세트와 번호가 같은 카드가 있습니다.");
    if (sets.Values.SelectMany(s => s).Any(s => !DateOnly.TryParse(s.ReleaseDate, out _)))
        throw new InvalidDataException("출시일이 잘못된 세트가 있습니다.");
    if (cards.Count(c => c.Type is null) > cards.Count / 5)
        throw new InvalidDataException("상세 정보가 없는 카드가 너무 많습니다.");

    if (!File.Exists(previousPath)) return;
    var before = JsonSerializer.Deserialize<List<PrintDto>>(File.ReadAllText(previousPath), Json.Read)!.Count;
    if (prints.Count < before * 0.98)
        throw new InvalidDataException($"카드 수가 {before}장에서 {prints.Count}장으로 줄었습니다.");
}

static void Report(string title, IEnumerable<string> items)
{
    var list = items.ToList();
    Console.WriteLine($"{title}: {list.Count}{(list.Count == 0 ? "" : " (" + string.Join(", ", list.Take(10)) + (list.Count > 10 ? ", …)" : ")"))}");
}
