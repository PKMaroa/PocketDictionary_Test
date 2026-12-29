using PocketCards.Services;

namespace PocketCards.Models;

/// <summary>검색 필터의 선택지. 카드 데이터에서 언어를 정할 때마다 한 번 만들어 카드 검색과 덱 빌드가 함께 씁니다.</summary>
public sealed class FilterOptions
{
    public static readonly FilterOptions Empty = new();

    public IReadOnlyList<(string Code, string Name)> Packs { get; private init; } = [];
    public IReadOnlyList<(string Code, string Name)> Keywords { get; private init; } = [];
    public IReadOnlyList<(string Code, string Name)> Retreats { get; private init; } = [];
    public IReadOnlyList<(string Code, string Name)> CostTotals { get; private init; } = [];
    public IReadOnlyList<(string Code, string Name)> Rarities { get; private init; } = [];
    public (int? Min, int? Max) Hp { get; private init; }
    public (int? Min, int? Max) Damage { get; private init; }

    private Dictionary<string, string?> _packParents = [];
    private Dictionary<string, string> _keywordGroups = [];

    public string? PackParent(string code) => _packParents.GetValueOrDefault(code);
    public string KeywordGroup(string id) => _keywordGroups.GetValueOrDefault(id, "");

    public static FilterOptions Build(IReadOnlyList<Card> cards, IEnumerable<CardSet> sets, IEnumerable<KeywordDto> keywords, UiText T)
    {
        var packs = PackTree(sets, T).ToList();
        var keywordList = keywords.ToList();
        return new FilterOptions
        {
            Packs = packs.Select(p => (p.Code, p.Name)).ToArray(),
            _packParents = packs.ToDictionary(p => p.Code, p => p.Parent),
            Keywords = keywordList.Select(k => (k.Id, k.Name)).ToArray(),
            _keywordGroups = keywordList.ToDictionary(k => k.Id, k => k.Category),
            Retreats = cards.Select(c => c.Info.RetreatCost).OfType<int>().Distinct().Order().Select(n => (n.ToString(), T["{0}개", n])).ToArray(),
            CostTotals = Enumerable.Range(0, EnergyCost.MaxTotal + 1).Select(n => (n.ToString(), n == EnergyCost.MaxTotal ? T["{0}개 이상", n] : T["{0}개", n])).ToArray(),
            Rarities = T.Options(Labels.Rarities),
            Hp = cards.Count == 0 ? default : (cards.Min(c => c.Info.Hp), cards.Max(c => c.Info.Hp)),
            Damage = cards.Count == 0 ? default : (cards.Min(c => c.DamageRange?.Min), cards.Max(c => c.DamageRange?.Max)),
        };
    }

    // 시리즈 > 세트 > 팩. 발매 순서대로 두고 프로모는 시리즈마다 맨 뒤에 둡니다.
    // 팩이 하나뿐인 세트는 세트와 같고, 프로모의 팩은 배포 회차(Vol.)라서 나누지 않습니다.
    private static IEnumerable<(string Code, string Name, string? Parent)> PackTree(IEnumerable<CardSet> sets, UiText T)
    {
        foreach (var series in sets.GroupBy(s => s.Series).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            yield return (series.Key, T["{0}시리즈", series.Key], null);
            foreach (var set in series.OrderBy(s => s.IsPromo).ThenBy(s => s.ReleaseDate).ThenBy(s => s.Code, StringComparer.Ordinal))
            {
                yield return (set.Code, set.Name, series.Key);
                if (set.IsPromo || set.Packs.Count < 2) continue;
                foreach (var pack in set.Packs) yield return (pack.Id, pack.Name, set.Code);
            }
        }
    }

    public HashSet<string> ExpandPacks(IReadOnlySet<string> packs) => Expand(Packs, PackParent, packs);
    public HashSet<string> TopPacks(IReadOnlySet<string> packs) => Top(PackParent, packs);
    public HashSet<string> ExpandRarities(IReadOnlySet<string> rarities) => Expand(Rarities, Labels.RarityParent, rarities);
    public static HashSet<string> ExpandTypes(IReadOnlySet<string> types) => Expand(Labels.Types, Labels.TypeParent, types);
    public static HashSet<string> TopTypes(IReadOnlySet<string> types) => Top(Labels.TypeParent, types);
    public static HashSet<string> TopRarities(IReadOnlySet<string> rarities) => Top(Labels.RarityParent, rarities);

    /// <summary>주소에는 맨 위에 고른 값만 적으므로, 읽을 때 그 아래를 모두 채웁니다. 목록에 없는 값은 화면에서 해제할 수 없으므로 뺍니다.</summary>
    private static HashSet<string> Expand(IReadOnlyList<(string Code, string Name)> options, Func<string, string?> parentOf, IReadOnlySet<string> selected)
    {
        var result = new HashSet<string>();
        foreach (var (code, _) in options) // 상위 값이 항상 먼저 나옵니다.
            if (selected.Contains(code) || (parentOf(code) is { } parent && result.Contains(parent))) result.Add(code);
        // 하위 값을 모두 적은 주소면 상위 값도 고른 것입니다. 아래쪽부터 봐야 하므로 거꾸로 훑습니다.
        foreach (var (code, _) in options.Reverse())
        {
            var children = options.Where(o => parentOf(o.Code) == code).ToList();
            if (children.Count > 0 && children.All(c => result.Contains(c.Code))) result.Add(code);
        }
        return result;
    }

    /// <summary>상위 값이 함께 골라진 하위 값은 빼고 맨 위의 값만 남깁니다.</summary>
    private static HashSet<string> Top(Func<string, string?> parentOf, IReadOnlySet<string> selected) =>
        selected.Where(v => parentOf(v) is not { } parent || !selected.Contains(parent)).ToHashSet();
}
