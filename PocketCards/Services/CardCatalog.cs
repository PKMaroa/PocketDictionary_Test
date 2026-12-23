using System.Globalization;
using System.Net.Http.Json;
using PocketCards.Models;

namespace PocketCards.Services;

/// <summary>DataBuilder가 만든 wwwroot/data의 JSON을 읽어 카드 목록을 만듭니다.</summary>
public sealed class CardCatalog(HttpClient http)
{
    private Dictionary<string, Card> _byId = [];
    private ILookup<string, Card> _byCardId = Array.Empty<Card>().ToLookup(c => c.Info.Id);

    public IReadOnlyList<Card> Cards { get; private set; } = [];

    /// <summary>최신 세트가 앞에 옵니다.</summary>
    public IReadOnlyList<CardSet> Sets { get; private set; } = [];

    public IReadOnlyList<KeywordDto> Keywords { get; private set; } = [];

    public Card? Find(string? id) => id is null ? null : _byId.GetValueOrDefault(id);

    /// <summary>같은 카드의 다른 일러스트와 재수록.</summary>
    public IEnumerable<Card> OtherPrints(Card card) => _byCardId[card.Info.Id].Where(c => c != card);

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

        var sets = (await setsTask)!.Values.SelectMany(s => s).Select(s => ToSet(s, korean))
            .OrderByDescending(s => s.ReleaseDate).ThenBy(s => s.Code, StringComparer.Ordinal).ToList();
        var setByCode = sets.ToDictionary(s => s.Code);

        var cards = new List<Card>();
        foreach (var print in (await printsTask)!)
        {
            // 세트 목록보다 카드가 먼저 추가된 경우에도 카드는 보여 줍니다.
            if (!setByCode.TryGetValue(print.Set, out var set))
            {
                set = new CardSet(print.Set, print.Set, DateOnly.MaxValue, []);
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
        Keywords = (await keywordsTask)!;
        Sets = sets;
        Cards = cards;
    }

    private static CardSet ToSet(SetDto dto, Dictionary<string, string> korean)
    {
        var english = dto.Name.GetValueOrDefault("en", dto.Code);
        var promo = dto.Code.StartsWith(CardSet.PromoPrefix, StringComparison.Ordinal);
        var name = promo ? $"프로모 {dto.Code[CardSet.PromoPrefix.Length..]}" : dto.Name.GetValueOrDefault("ko", english);
        var ids = dto.Packs ?? [];
        // 팩이 하나뿐인 세트는 팩 이름이 세트 이름과 같습니다.
        var packs = ids.Select(p => new Pack(p, ids.Length == 1 && !promo ? name : PackName(p, english, korean))).ToList();
        return new CardSet(dto.Code, name, DateOnly.Parse(dto.ReleaseDate, CultureInfo.InvariantCulture), packs);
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
