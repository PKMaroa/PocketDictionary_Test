using PocketCards.Services;

namespace PocketCards.Models;

/// <summary>검색 필터의 선택지. 카드 데이터에서 언어를 정할 때마다 한 번 만들어 카드 검색과 덱 빌드가 함께 씁니다.</summary>
public sealed class FilterOptions
{
    public static readonly FilterOptions Empty = new() { Game = CardGame.Pocket };

    public required CardGame Game { get; init; }
    public IReadOnlyList<(string Code, string Name)> Packs { get; private init; } = [];
    public IReadOnlyList<(string Code, string Name)> Keywords { get; private init; } = [];
    public IReadOnlyList<(string Code, string Name)> Retreats { get; private init; } = [];
    public IReadOnlyList<(string Code, string Name)> Weaknesses { get; private init; } = [];
    public IReadOnlyList<(string Code, string Name)> Regulations { get; private init; } = [];
    public IReadOnlyList<(string Code, string Name)> CostTotals { get; private init; } = [];
    public IReadOnlyList<(string Code, string Name)> Elements { get; private init; } = [];
    public IReadOnlyList<(string Code, string Name)> Types { get; private init; } = [];
    public IReadOnlyList<(string Code, string Name)> Stages { get; private init; } = [];
    public IReadOnlyList<(string Code, string Name)> Rarities { get; private init; } = [];
    public (int? Min, int? Max) Hp { get; private init; }
    public (int? Min, int? Max) Damage { get; private init; }

    private Dictionary<string, string?> _packParents = [];
    private Dictionary<string, string> _keywordGroups = [];

    public string? PackParent(string code) => _packParents.GetValueOrDefault(code);
    public string KeywordGroup(string id) => _keywordGroups.GetValueOrDefault(id, "");
    public string? TypeParent(string code) => Game.TypeParent(code);
    public string? RarityParent(string code) => Game.RarityParent(code);

    public static FilterOptions Build(CardGame game, IReadOnlyList<Card> cards, IEnumerable<CardSet> sets, IEnumerable<KeywordDto> keywords, UiText T)
    {
        var packs = PackTree(game, sets, T).ToList();
        var keywordList = keywords.ToList();
        // 데이터에 있는 값만 선택지로 둡니다. 순서는 타입 목록을 따릅니다.
        var weaknesses = cards.Where(c => c.Info.Type == "pokemon").Select(c => c.Info.Weakness ?? Labels.NoWeakness).ToHashSet();
        var rarities = cards.Select(c => c.Rarity).ToHashSet();
        var regulations = cards.Select(c => c.Regulation).OfType<string>().Distinct().ToList();
        return new FilterOptions
        {
            Game = game,
            Packs = packs.Select(p => (p.Code, p.Name)).ToArray(),
            _packParents = packs.ToDictionary(p => p.Code, p => p.Parent),
            Keywords = keywordList.Select(k => (k.Id, k.Name)).ToArray(),
            _keywordGroups = keywordList.ToDictionary(k => k.Id, k => k.Category),
            Retreats = cards.Select(c => c.Info.RetreatCost).OfType<int>().Distinct().Order().Select(n => (n.ToString(), T["{0}개", n])).ToArray(),
            Weaknesses = [.. T.Options(Labels.Elements).Where(e => weaknesses.Contains(e.Code)), .. weaknesses.Contains(Labels.NoWeakness) ? [(Labels.NoWeakness, T["없음#약점"])] : Array.Empty<(string, string)>()],
            // 새 마크(알파벳 뒤쪽)를 위에 두고, "XY"처럼 알파벳 한 글자가 아닌 마크는 그 아래에 둡니다.
            Regulations = regulations.OrderBy(r => r.Length == 1 && char.IsAsciiLetterUpper(r[0]) ? 0 : 1).ThenByDescending(r => r, StringComparer.Ordinal).Select(r => (r, r)).ToArray(),
            CostTotals = Enumerable.Range(0, EnergyCost.MaxTotal + 1).Select(n => (n.ToString(), n == EnergyCost.MaxTotal ? T["{0}개 이상", n] : T["{0}개", n])).ToArray(),
            Elements = T.Options(game.Elements),
            Types = T.Options(game.Types),
            Stages = T.Options(game.Stages),
            // 데이터에 없는 레어도는 빼되, 묶음은 그 안에 하나라도 있으면 둡니다.
            Rarities = T.Options(game.Rarities.Where(r => rarities.Contains(r.Code) || game.Rarities.Any(c => game.RarityParent(c.Code) == r.Code && rarities.Contains(c.Code))).ToArray()),
            Hp = cards.Count == 0 ? default : (cards.Min(c => c.Info.Hp), cards.Max(c => c.Info.Hp)),
            Damage = cards.Count == 0 ? default : (cards.Min(c => c.DamageRange?.Min), cards.Max(c => c.DamageRange?.Max)),
        };
    }

    // 시리즈 > 세트 > 팩. 프로모는 시리즈마다 맨 뒤에 둡니다.
    // 팩이 하나뿐인 세트는 세트와 같고, 프로모의 팩은 배포 회차(Vol.)라서 나누지 않습니다.
    // Pocket은 오래된 시리즈·세트부터, TCG는 시리즈와 세트가 많아 새것부터 둡니다.
    private static IEnumerable<(string Code, string Name, string? Parent)> PackTree(CardGame game, IEnumerable<CardSet> sets, UiText T)
    {
        var groups = sets.GroupBy(s => s.Series);
        var ordered = game.NewestFirst
            ? groups.OrderByDescending(g => g.Where(s => !s.IsPromo).Select(s => s.ReleaseDate).DefaultIfEmpty(DateOnly.MinValue).Max())
            : groups.OrderBy(g => g.Key, StringComparer.Ordinal);
        foreach (var series in ordered)
        {
            yield return (series.Key, T[game.SeriesNames.GetValueOrDefault(series.Key, game.SeriesName), series.Key], null);
            var inSeries = series.OrderBy(s => s.IsPromo);
            foreach (var set in game.NewestFirst
                ? inSeries.ThenByDescending(s => s.ReleaseDate).ThenBy(s => s.Code, StringComparer.Ordinal)
                : inSeries.ThenBy(s => s.ReleaseDate).ThenBy(s => s.Code, StringComparer.Ordinal))
            {
                // TCG는 카드에 세트 코드가 적혀 있어 이름 앞에 코드를 붙입니다.
                yield return (set.Code, game.UsesLanguageData || set.IsPromo ? set.Name : $"{set.Code} {set.Name}", series.Key);
                if (set.IsPromo || set.Packs.Count < 2) continue;
                foreach (var pack in set.Packs) yield return (pack.Id, pack.Name, set.Code);
            }
        }
    }

    public HashSet<string> ExpandPacks(IReadOnlySet<string> packs) => Expand(Packs, PackParent, packs);
    public HashSet<string> TopPacks(IReadOnlySet<string> packs) => Top(PackParent, packs);
    public HashSet<string> ExpandRarities(IReadOnlySet<string> rarities) => Expand(Rarities, RarityParent, rarities);
    public HashSet<string> ExpandTypes(IReadOnlySet<string> types) => Expand(Types, TypeParent, types);
    public HashSet<string> TopTypes(IReadOnlySet<string> types) => Top(TypeParent, types);
    public HashSet<string> TopRarities(IReadOnlySet<string> rarities) => Top(RarityParent, rarities);

    /// <summary>주소에는 맨 위에 고른 값만 적으므로, 읽을 때 그 아래를 모두 채웁니다. 목록에 없는 값은 화면에서 해제할 수 없으므로 뺍니다.</summary>
    private static HashSet<string> Expand(IReadOnlyList<(string Code, string Name)> options, Func<string, string?> parentOf, IReadOnlySet<string> selected)
    {
        var result = new HashSet<string>();
        foreach (var (code, _) in options) // 상위 값이 항상 먼저 나옵니다.
            if (selected.Contains(code) || (parentOf(code) is { } parent && result.Contains(parent))) result.Add(code);
        // 하위 값을 모두 적은 주소면 상위 값도 고른 것입니다. 아래쪽부터 봐야 하므로 거꾸로 훑습니다.
        var children = options.Select(o => (o.Code, Parent: parentOf(o.Code))).Where(o => o.Parent is not null).ToLookup(o => o.Parent!, o => o.Code);
        foreach (var (code, _) in options.Reverse())
            if (children[code].Any() && children[code].All(result.Contains)) result.Add(code);
        return result;
    }

    /// <summary>상위 값이 함께 골라진 하위 값은 빼고 맨 위의 값만 남깁니다.</summary>
    private static HashSet<string> Top(Func<string, string?> parentOf, IReadOnlySet<string> selected) =>
        selected.Where(v => parentOf(v) is not { } parent || !selected.Contains(parent)).ToHashSet();
}
