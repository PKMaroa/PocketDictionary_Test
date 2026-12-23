namespace PocketCards.Models;

/// <summary>항목마다 고른 값이 없으면 거르지 않고, 있으면 그중 하나라도 맞는 카드만 남깁니다. 키워드만은 고른 것을 모두 가진 카드를 남깁니다.</summary>
public sealed class CardFilter
{
    private static readonly IReadOnlySet<string> None = new HashSet<string>();

    public string Query { get; set; } = "";
    public IReadOnlySet<string> Sets { get; set; } = None;
    public IReadOnlySet<string> Packs { get; set; } = None;
    public IReadOnlySet<string> Types { get; set; } = None;
    public IReadOnlySet<string> Elements { get; set; } = None;
    public IReadOnlySet<string> Stages { get; set; } = None;
    public IReadOnlySet<string> Rarities { get; set; } = None;
    public IReadOnlySet<string> Keywords { get; set; } = None;
    public string Sort { get; set; } = "";

    /// <summary>값을 고른 항목 수.</summary>
    public int ActiveCount => new[] { Sets, Packs, Types, Elements, Stages, Rarities, Keywords }.Count(s => s.Count > 0);

    public bool IsEmpty => string.IsNullOrWhiteSpace(Query) && ActiveCount == 0;

    /// <summary>상세 정보가 있어야만 판단할 수 있는 조건을 쓰고 있는지 여부.</summary>
    private bool NeedsDetails => Types.Count + Elements.Count + Stages.Count + Keywords.Count > 0 || Sort == "hp";

    public static string Normalize(string text) =>
        string.Concat(text.Where(c => !char.IsWhiteSpace(c))).ToLowerInvariant();

    /// <param name="localName">선택한 언어의 카드 이름. 이 이름으로도 검색됩니다.</param>
    public List<Card> Apply(IEnumerable<Card> cards, Func<Card, string> localName, out int missingDetails)
    {
        // 띄어쓰기로 나눈 단어가 모두 들어간 카드를 찾습니다.
        var words = Query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(w => w.ToLowerInvariant()).ToArray();

        var basic = cards.Where(c =>
            words.All(w => c.SearchKey.Contains(w, StringComparison.Ordinal)
                || localName(c).Contains(w, StringComparison.OrdinalIgnoreCase))
            && (Sets.Count == 0 || Sets.Contains(c.Set.Code))
            && (Packs.Count == 0 || c.PackIds.Any(Packs.Contains))
            && (Rarities.Count == 0 || Rarities.Contains(c.Rarity))).ToList();

        missingDetails = NeedsDetails ? basic.Count(c => !c.HasDetails) : 0;

        var result = basic.Where(c =>
            (Types.Count == 0 || (c.Info.Type is { } type && Types.Contains(type)) || (Types.Contains("ex") && c.IsEx))
            && (Elements.Count == 0 || c.Info.Elements?.Any(Elements.Contains) == true)
            && (Stages.Count == 0 || (c.Info.Stage is { } stage && Stages.Contains(stage)))
            && Keywords.All(k => c.Info.Keywords?.Contains(k) == true)
            && (Sort != "hp" || c.HasDetails));

        return (Sort switch
        {
            "old" => result.OrderBy(c => c.Set.ReleaseDate).ThenBy(c => c.Set.Code, StringComparer.Ordinal).ThenBy(c => c.Number),
            "name" => result.OrderBy(localName, StringComparer.Ordinal).ThenByDescending(c => c.Set.ReleaseDate).ThenBy(c => c.Number),
            "hp" => result.OrderByDescending(c => c.Info.Hp ?? 0).ThenByDescending(c => c.Set.ReleaseDate).ThenBy(c => c.Number),
            _ => result.OrderByDescending(c => c.Set.ReleaseDate).ThenBy(c => c.Set.Code, StringComparer.Ordinal).ThenBy(c => c.Number),
        }).ToList();
    }
}
