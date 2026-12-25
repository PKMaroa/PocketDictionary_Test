namespace PocketCards.Models;

/// <summary>검색 필터의 선택지. 카드 데이터에서 한 번 만들어 카드 검색과 덱 빌드가 함께 씁니다.</summary>
public sealed class FilterOptions
{
    public static readonly FilterOptions Empty = new();

    public IReadOnlyList<(string Code, string Name)> Packs { get; private init; } = [];
    public IReadOnlyList<(string Code, string Name)> Keywords { get; private init; } = [];
    public IReadOnlyList<(string Code, string Name)> Retreats { get; private init; } = [];
    public (int? Min, int? Max) Hp { get; private init; }
    public (int? Min, int? Max) Damage { get; private init; }

    private Dictionary<string, string?> _packParents = [];
    private Dictionary<string, string> _keywordGroups = [];

    public string? PackParent(string code) => _packParents.GetValueOrDefault(code);
    public string KeywordGroup(string id) => _keywordGroups.GetValueOrDefault(id, "");

    public static FilterOptions Build(IReadOnlyList<Card> cards, IEnumerable<CardSet> sets, IEnumerable<KeywordDto> keywords)
    {
        var packs = PackTree(sets).ToList();
        var keywordList = keywords.ToList();
        return new FilterOptions
        {
            Packs = packs.Select(p => (p.Code, p.Name)).ToArray(),
            _packParents = packs.ToDictionary(p => p.Code, p => p.Parent),
            Keywords = keywordList.Select(k => (k.Id, k.Name)).ToArray(),
            _keywordGroups = keywordList.ToDictionary(k => k.Id, k => k.Category),
            Retreats = cards.Select(c => c.Info.RetreatCost).OfType<int>().Distinct().Order().Select(n => (n.ToString(), $"{n}개")).ToArray(),
            Hp = cards.Count == 0 ? default : (cards.Min(c => c.Info.Hp), cards.Max(c => c.Info.Hp)),
            Damage = cards.Count == 0 ? default : (cards.Min(c => c.DamageRange?.Min), cards.Max(c => c.DamageRange?.Max)),
        };
    }

    // 시리즈 > 세트 > 팩. 발매 순서대로 두고 프로모는 시리즈마다 맨 뒤에 둡니다.
    // 팩이 하나뿐인 세트는 세트와 같고, 프로모의 팩은 배포 회차(Vol.)라서 나누지 않습니다.
    private static IEnumerable<(string Code, string Name, string? Parent)> PackTree(IEnumerable<CardSet> sets)
    {
        foreach (var series in sets.GroupBy(s => s.Series).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            yield return (series.Key, $"{series.Key}시리즈", null);
            foreach (var set in series.OrderBy(s => s.IsPromo).ThenBy(s => s.ReleaseDate).ThenBy(s => s.Code, StringComparer.Ordinal))
            {
                yield return (set.Code, set.Name, series.Key);
                if (set.IsPromo || set.Packs.Count < 2) continue;
                foreach (var pack in set.Packs) yield return (pack.Id, pack.Name, set.Code);
            }
        }
    }

    /// <summary>주소에는 맨 위에 고른 값만 적으므로, 읽을 때 그 아래를 모두 채웁니다. 목록에 없는 값은 화면에서 해제할 수 없으므로 뺍니다.</summary>
    public HashSet<string> ExpandPacks(IReadOnlySet<string> packs)
    {
        var result = new HashSet<string>();
        foreach (var (code, _) in Packs) // 상위 값이 항상 먼저 나옵니다.
            if (packs.Contains(code) || (PackParent(code) is { } parent && result.Contains(parent))) result.Add(code);
        return result;
    }

    /// <summary>상위 값이 함께 골라진 하위 값은 빼고 맨 위의 값만 남깁니다.</summary>
    public HashSet<string> TopPacks(IReadOnlySet<string> packs) =>
        packs.Where(p => PackParent(p) is not { } parent || !packs.Contains(parent)).ToHashSet();
}
