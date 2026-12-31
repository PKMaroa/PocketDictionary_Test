using System.Globalization;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using PocketCards.Models;

namespace PocketCards.Services;

/// <summary>DataBuilder가 만든 JSON(Pocket은 wwwroot/data, TCG는 wwwroot/data/tcg)을 읽어 카드 목록을 만듭니다. 게임마다 하나씩 있습니다(<see cref="CardCatalogs"/>).</summary>
public sealed class CardCatalog(HttpClient http, CardTexts texts, UiText T, CardGame game)
{
    public CardGame Game => game;

    private Dictionary<string, Card> _byId = [];
    private ILookup<string, Card> _byCardId = Array.Empty<Card>().ToLookup(c => c.Info.Id);
    private ILookup<string, Card> _byName = Array.Empty<Card>().ToLookup(c => c.Name);
    private Dictionary<string, Card> _byEnglishName = [];
    private List<KeywordDto> _keywords = [];
    private Dictionary<string, KeywordDto> _keywordById = [];
    private List<Card> _distinct = [];

    /// <summary>최신 세트가 앞에 오고, 같은 세트에서는 번호순입니다(CardFilter의 기본 정렬).</summary>
    public IReadOnlyList<Card> Cards { get; private set; } = [];

    /// <summary>최신 세트가 앞에 옵니다.</summary>
    public IReadOnlyList<CardSet> Sets { get; private set; } = [];

    /// <summary>검색 필터의 선택지(팩 트리, 레어도 트리, 키워드, 후퇴 에너지, HP·데미지 범위).</summary>
    public FilterOptions Options { get; private set; } = new() { Game = game };

    public Card? Find(string? id) => id is null ? null : _byId.GetValueOrDefault(id);

    /// <summary>"PK_022330" 같은 카드 ID로 찾습니다. 일러스트가 여럿이면 처음 나온 것입니다.</summary>
    public Card? FirstPrint(string cardId) => _distinct.FirstOrDefault(c => c.Info.Id == cardId);

    /// <summary>진화 전 포켓몬처럼 한국어 이름으로 적힌 카드의 지금 언어 이름.</summary>
    public string LocalName(string korean) => _byName[korean].FirstOrDefault() is { } card ? texts.Name(card) : korean;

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
            Add(_byName[name], T["진화 전"]);

        for (HashSet<string> from = [card.Name]; from.Count > 0;)
        {
            var next = _distinct.Where(c => c.Info.EvolvesFrom is { } before && from.Contains(before)).ToList();
            Add(next, T["진화 후"]);
            from = next.Select(c => c.Name).Where(names.Add).ToHashSet();
        }

        Add(_distinct.Where(c => Mentions(card, c)), T["효과 대상"]);
        Add(_distinct.Where(c => Mentions(c, card)), T["이 카드를 지목"]);
        return result;
    }

    /// <summary>이 카드에서 메가진화하는 포켓몬 ex. 이름마다 일러스트가 다른 카드를 모두 묶습니다. 리자드처럼 이름이 둘인 포켓몬도 있습니다.
    /// 하이클래스팩에 같은 일러스트로 다시 실린 카드는 뺍니다.</summary>
    public IReadOnlyList<IReadOnlyList<Card>> MegaEvolutions(Card card) =>
        Cards.Where(c => c.IsMega && !c.IsReprint && c.Info.EvolvesFrom == card.Name).GroupBy(c => c.Name).Select(g => g.ToList()).ToList();

    /// <summary>이 포켓몬 V에서 다이맥스하는 포켓몬 VMAX. TCG 데이터에는 진화 전 이름이 없어 "리자몽 V" → "리자몽 VMAX"처럼 이름으로 찾습니다.</summary>
    public IReadOnlyList<IReadOnlyList<Card>> Dynamaxes(Card card) => !card.Name.EndsWith(" V", StringComparison.Ordinal) ? [] :
        Cards.Where(c => c.Name == card.Name + "MAX").GroupBy(c => c.Name).Select(g => g.ToList()).ToList();

    // Pocket은 영문 이름과 "Psychic attack" 같은 기술 이름으로, TCG는 한국어 카드 이름으로 지목합니다.
    private static bool Mentions(Card from, Card to) => from.Info.Mentions?.Any(m =>
        m == Plain(to.Info.EnglishName) || (to.Game.UsesLanguageData ? to.Info.Attacks?.Any(a => m == $"{Plain(a.Name)} attack") == true : m == to.Name)) == true;

    private static string? Plain(string? name) => name?.Replace('’', '\'');

    public async Task LoadAsync()
    {
        if (Cards.Count > 0) return;

        var json = SiteJsonContext.Default;
        var path = game.DataPath;
        var infosTask = http.GetFromJsonAsync($"{path}cards.json", json.ListCardDto);
        var printsTask = http.GetFromJsonAsync($"{path}prints.json", json.ListPrintDto);
        var setsTask = http.GetFromJsonAsync($"{path}sets.json", json.DictionaryStringListSetDto);
        var keywordsTask = http.GetFromJsonAsync($"{path}keywords.json", json.ListKeywordDto);
        await Task.WhenAll(infosTask, printsTask, setsTask, keywordsTask);

        var infos = (await infosTask)!.ToDictionary(c => c.Id);

        var source = (await setsTask)!;
        var starts = source.Where(s => game.IsSeries(s.Key)).Select(s => (Series: s.Key, Date: s.Value.Min(ReleaseDate))).OrderBy(s => s.Date).ToList();
        // "첫 파트너"처럼 시리즈에 속하지 않은 세트는 나올 당시의 시리즈에 넣습니다.
        string SeriesAt(DateOnly date) => starts.LastOrDefault(s => s.Date <= date, starts[0]).Series;

        var sets = source.SelectMany(g => g.Value.Select(s => ToSet(s, game.IsSeries(g.Key) ? g.Key : SeriesAt(ReleaseDate(s)))))
            .OrderByDescending(s => s.ReleaseDate).ThenBy(s => s.Code, StringComparer.Ordinal).ToList();
        var setByCode = sets.ToDictionary(s => s.Code);

        var cards = new List<Card>();
        foreach (var print in (await printsTask)!)
        {
            // 세트 목록보다 카드가 먼저 추가된 경우에도 카드는 보여 줍니다.
            if (!setByCode.TryGetValue(print.Set, out var set))
            {
                set = new CardSet(print.Set, new Dictionary<string, string>(), SeriesAt(DateOnly.MaxValue), DateOnly.MaxValue, []);
                setByCode.Add(print.Set, set);
                sets.Insert(0, set);
            }

            var id = print.Key ?? $"{print.Set}-{print.Number}";
            var info = infos[print.CardId];
            cards.Add(new Card
            {
                Game = game,
                Image = print.Image,
                Regulation = print.Regulation,
                Id = id,
                Set = set,
                Number = print.Number,
                Rarity = print.Rarity,
                PackIds = print.Packs ?? [],
                Info = info,
                IsReprint = print.Reprint == true,
                SearchKey = CardFilter.Normalize($"{info.Name}|{info.EnglishName}|{id}"),
            });
        }

        // 검색할 때마다 정렬하지 않도록 기본 순서(최신순, CardFilter의 기본 정렬)로 한 번 늘어놓습니다. TCG는 2만 장이 넘습니다.
        cards = [.. cards.OrderByDescending(c => c.Set.ReleaseDate).ThenBy(c => c.Set.Code, StringComparer.Ordinal).ThenBy(c => c.Number)];
        _byId = cards.ToDictionary(c => c.Id);
        _byCardId = cards.ToLookup(c => c.Info.Id);
        // 같은 카드가 여러 번 수록됐으면 처음 나온 것을 대표로 씁니다.
        _distinct = cards.OrderBy(c => c.Set.IsPromo).ThenBy(c => c.Set.ReleaseDate).ThenBy(c => c.Number).DistinctBy(c => c.Info.Id).ToList();
        _byName = _distinct.ToLookup(c => c.Name);
        // 영문 이름으로 카드를 찾습니다. 팩과 키워드의 이름을 번역하는 데 씁니다.
        _byEnglishName = _distinct.Where(c => c.Info.EnglishName is not null).DistinctBy(c => Plain(c.Info.EnglishName)).ToDictionary(c => Plain(c.Info.EnglishName)!);
        _keywords = (await keywordsTask)!;
        Sets = sets;
        Cards = cards;
    }

    /// <summary>세트, 팩, 키워드의 이름과 필터의 선택지를 지금 언어로 바꿉니다. 카드 글(CardTexts)을 먼저 바꿔 두어야 합니다.</summary>
    public void Localize()
    {
        foreach (var set in Sets)
        {
            // TCG는 한국판 카드만 있어 세트 이름도 한국어 하나뿐입니다.
            if (!game.UsesLanguageData)
            {
                set.Name = set.Names.GetValueOrDefault("ko", set.Code);
                continue;
            }
            var english = set.Names.GetValueOrDefault("en", set.Code);
            set.Name = set.IsPromo && T.IsKorean ? $"프로모 {set.Code[CardSet.PromoPrefix.Length..]}" : set.Names.GetValueOrDefault(T.Language[..2], english);
            // 팩이 하나뿐인 세트는 팩 이름이 세트 이름과 같습니다.
            foreach (var pack in set.Packs) pack.Name = set.Packs.Count == 1 && !set.IsPromo ? set.Name : PackName(pack.Id, english);
        }

        var keywords = _keywords.Select(k => k with { Category = T[k.Category], Name = KeywordName(k) }).ToList();
        // 카드 이름 키워드는 한국어 가나다순으로 저장돼 있어 다른 언어에서는 다시 늘어놓습니다.
        if (!T.IsKorean) keywords = [.. keywords.Where(k => IsNumbered(k.Id)), .. keywords.Where(k => !IsNumbered(k.Id)).OrderBy(k => k.Name, StringComparer.Ordinal)];
        _keywordById = keywords.ToDictionary(k => k.Id);
        Options = FilterOptions.Build(game, Cards, Sets, keywords, T);
    }

    // "K001"처럼 번호가 있는 효과 키워드인지 여부(TCG에만 있는 키워드는 "T001"). 나머지는 영문 카드 이름이나 "Psychic attack" 같은 기술 이름입니다.
    private static bool IsNumbered(string id) => Regex.IsMatch(id, @"^[KT]\d+$");

    private string KeywordName(KeywordDto keyword)
    {
        if (T.IsKorean || IsNumbered(keyword.Id)) return T[keyword.Name];
        if (_byEnglishName.TryGetValue(keyword.Id, out var card)) return texts.Name(card);
        if (T.Has(keyword.Name)) return T[keyword.Name];
        // 기술 이름은 그 기술을 가진 카드의 글에서 찾고, 없으면 영문 이름을 씁니다.
        var attack = keyword.Id.EndsWith(" attack", StringComparison.Ordinal) ? keyword.Id[..^7] : keyword.Id;
        return _distinct.Select(c => texts.Find(c)?.Attacks?.ElementAtOrDefault(Array.FindIndex(c.Info.Attacks ?? [], a => Plain(a.Name) == attack))?.Name)
            .FirstOrDefault(name => name is not null) ?? attack;
    }

    private static DateOnly ReleaseDate(SetDto dto) => DateOnly.Parse(dto.ReleaseDate, CultureInfo.InvariantCulture);

    private static CardSet ToSet(SetDto dto, string series) =>
        new(dto.Code, dto.Name, series, ReleaseDate(dto), (dto.Packs ?? []).Select(p => new Pack(p)).ToList());

    private string PackName(string pack, string setName)
    {
        // "Dual Fusion Pikachu"처럼 세트 이름이 앞에 붙은 팩은 포켓몬 이름만 남깁니다.
        var key = pack.StartsWith(setName + " ", StringComparison.Ordinal) ? pack[(setName.Length + 1)..] : pack;
        if (_byEnglishName.TryGetValue(key, out var card)) return texts.Name(card);
        // ex로만 나온 포켓몬이면 끝의 ex를 뗍니다. 언어에 따라 "-ex"나 붙여 쓴 "ex"입니다.
        return _byEnglishName.TryGetValue(key + " ex", out card) ? Regex.Replace(texts.Name(card), "[ -]?ex$", "") : pack;
    }
}
