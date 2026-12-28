using System.Globalization;
using System.Net.Http.Json;
using PocketCards.Models;

namespace PocketCards.Services;

/// <summary>DataBuilder가 만든 wwwroot/data의 JSON을 읽어 카드 목록을 만듭니다.</summary>
public sealed class CardCatalog(HttpClient http)
{
    private Dictionary<string, Card> _byId = [];
    private ILookup<string, Card> _byCardId = Array.Empty<Card>().ToLookup(c => c.Info.Id);
    private ILookup<string, Card> _byName = Array.Empty<Card>().ToLookup(c => c.Name);
    private Dictionary<string, KeywordDto> _keywordById = [];
    private List<Card> _distinct = [];

    public IReadOnlyList<Card> Cards { get; private set; } = [];

    /// <summary>최신 세트가 앞에 옵니다.</summary>
    public IReadOnlyList<CardSet> Sets { get; private set; } = [];

    public IReadOnlyList<KeywordDto> Keywords { get; private set; } = [];

    /// <summary>검색 필터의 선택지(팩 트리, 키워드, 후퇴 에너지, HP·데미지 범위).</summary>
    public FilterOptions Options { get; private set; } = FilterOptions.Empty;

    public Card? Find(string? id) => id is null ? null : _byId.GetValueOrDefault(id);

    /// <summary>"PK_022330" 같은 카드 ID로 찾습니다. 일러스트가 여럿이면 처음 나온 것입니다.</summary>
    public Card? FirstPrint(string cardId) => _distinct.FirstOrDefault(c => c.Info.Id == cardId);

    /// <summary>같은 카드의 다른 일러스트와 재수록.</summary>
    public IEnumerable<Card> OtherPrints(Card card) => _byCardId[card.Info.Id].Where(c => c != card);

    /// <summary>카드 효과에 해당하는 키워드.</summary>
    public IEnumerable<KeywordDto> KeywordsOf(Card card) => (card.Info.Keywords ?? []).Select(k => _keywordById.GetValueOrDefault(k)).OfType<KeywordDto>();

    /// <summary>이름은 같지만 능력이 다른 카드. 일러스트만 다른 것은 하나로 칩니다.</summary>
    public IEnumerable<Card> SameName(Card card) => _byName[card.Name].Where(c => c.Info.Id != card.Info.Id);

    /// <summary>진화로 이어지거나, 효과가 이름으로 지목하거나 지목받는 카드.</summary>
    public IReadOnlyList<(Card Card, string Relation)> Related(Card card)
    {
        var result = new List<(Card, string)>();
        var seen = SameName(card).Select(c => c.Info.Id).Append(card.Info.Id).ToHashSet();
        void Add(IEnumerable<Card> cards, string relation) => result.AddRange(cards.Where(c => seen.Add(c.Info.Id)).Select(c => (c, relation)));

        var names = new HashSet<string> { card.Name };
        for (var name = card.Info.EvolvesFrom; name is not null && names.Add(name); name = _byName[name].FirstOrDefault()?.Info.EvolvesFrom)
            Add(_byName[name], "진화 전");

        for (HashSet<string> from = [card.Name]; from.Count > 0;)
        {
            var next = _distinct.Where(c => c.Info.EvolvesFrom is { } before && from.Contains(before)).ToList();
            Add(next, "진화 후");
            from = next.Select(c => c.Name).Where(names.Add).ToHashSet();
        }

        Add(_distinct.Where(c => Mentions(card, c)), "효과 대상");
        Add(_distinct.Where(c => Mentions(c, card)), "이 카드를 지목");
        return result;
    }

    private static bool Mentions(Card from, Card to) => from.Info.Mentions?.Any(m =>
        m == Plain(to.Info.EnglishName) || to.Info.Attacks?.Any(a => m == $"{Plain(a.Name)} attack") == true) == true;

    private static string? Plain(string? name) => name?.Replace('’', '\'');

    public async Task LoadAsync()
    {
        if (Cards.Count > 0) return;

        var json = SiteJsonContext.Default;
        var infosTask = http.GetFromJsonAsync("data/cards.json", json.ListCardDto);
        var printsTask = http.GetFromJsonAsync("data/prints.json", json.ListPrintDto);
        var setsTask = http.GetFromJsonAsync("data/sets.json", json.DictionaryStringListSetDto);
        var keywordsTask = http.GetFromJsonAsync("data/keywords.json", json.ListKeywordDto);
        await Task.WhenAll(infosTask, printsTask, setsTask, keywordsTask);

        var infos = (await infosTask)!.ToDictionary(c => c.Id);

        // 영문 이름 -> 한국어 이름. 팩 이름을 번역하는 데 씁니다.
        var korean = new Dictionary<string, string>();
        foreach (var info in infos.Values)
            if (info.EnglishName is not null) korean.TryAdd(info.EnglishName, info.Name);

        var source = (await setsTask)!;
        var starts = source.Where(s => IsSeries(s.Key)).Select(s => (Series: s.Key, Date: s.Value.Min(ReleaseDate))).OrderBy(s => s.Date).ToList();
        // "첫 파트너"처럼 시리즈에 속하지 않은 세트는 나올 당시의 시리즈에 넣습니다.
        string SeriesAt(DateOnly date) => starts.LastOrDefault(s => s.Date <= date, starts[0]).Series;

        var sets = source.SelectMany(g => g.Value.Select(s => ToSet(s, IsSeries(g.Key) ? g.Key : SeriesAt(ReleaseDate(s)), korean)))
            .OrderByDescending(s => s.ReleaseDate).ThenBy(s => s.Code, StringComparer.Ordinal).ToList();
        var setByCode = sets.ToDictionary(s => s.Code);

        var cards = new List<Card>();
        foreach (var print in (await printsTask)!)
        {
            // 세트 목록보다 카드가 먼저 추가된 경우에도 카드는 보여 줍니다.
            if (!setByCode.TryGetValue(print.Set, out var set))
            {
                set = new CardSet(print.Set, print.Set, SeriesAt(DateOnly.MaxValue), DateOnly.MaxValue, []);
                setByCode.Add(print.Set, set);
                sets.Insert(0, set);
            }

            var id = $"{print.Set}-{print.Number}";
            var info = infos[print.CardId];
            cards.Add(new Card
            {
                Id = id,
                Set = set,
                Number = print.Number,
                Rarity = print.Rarity,
                PackIds = print.Packs ?? [],
                Info = info,
                SearchKey = CardFilter.Normalize($"{info.Name}|{info.EnglishName}|{id}"),
            });
        }

        _byId = cards.ToDictionary(c => c.Id);
        _byCardId = cards.ToLookup(c => c.Info.Id);
        // 같은 카드가 여러 번 수록됐으면 처음 나온 것을 대표로 씁니다.
        _distinct = cards.OrderBy(c => c.Set.IsPromo).ThenBy(c => c.Set.ReleaseDate).ThenBy(c => c.Number).DistinctBy(c => c.Info.Id).ToList();
        _byName = _distinct.ToLookup(c => c.Name);
        Keywords = (await keywordsTask)!;
        _keywordById = Keywords.ToDictionary(k => k.Id);
        Sets = sets;
        Options = FilterOptions.Build(cards, sets, Keywords);
        Cards = cards;
    }

    private static bool IsSeries(string key) => key.Length == 1;

    private static DateOnly ReleaseDate(SetDto dto) => DateOnly.Parse(dto.ReleaseDate, CultureInfo.InvariantCulture);

    private static CardSet ToSet(SetDto dto, string series, Dictionary<string, string> korean)
    {
        var english = dto.Name.GetValueOrDefault("en", dto.Code);
        var promo = dto.Code.StartsWith(CardSet.PromoPrefix, StringComparison.Ordinal);
        var name = promo ? $"프로모 {dto.Code[CardSet.PromoPrefix.Length..]}" : dto.Name.GetValueOrDefault("ko", english);
        var ids = dto.Packs ?? [];
        // 팩이 하나뿐인 세트는 팩 이름이 세트 이름과 같습니다.
        var packs = ids.Select(p => new Pack(p, ids.Length == 1 && !promo ? name : PackName(p, english, korean))).ToList();
        return new CardSet(dto.Code, name, series, ReleaseDate(dto), packs);
    }

    private static string PackName(string pack, string setName, Dictionary<string, string> korean)
    {
        // "Dual Fusion Pikachu"처럼 세트 이름이 앞에 붙은 팩은 포켓몬 이름만 남깁니다.
        var key = pack.StartsWith(setName + " ", StringComparison.Ordinal) ? pack[(setName.Length + 1)..] : pack;
        if (korean.TryGetValue(key, out var name)) return name;
        if (korean.TryGetValue(key + " ex", out name)) return name[..^3];
        return pack;
    }
}
