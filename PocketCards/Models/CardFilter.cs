using System.Globalization;
using System.Text.RegularExpressions;

namespace PocketCards.Models;

/// <summary>항목마다 고른 값이 없으면 거르지 않고, 있으면 그중 하나라도 맞는 카드만 남깁니다.</summary>
public sealed class CardFilter
{
    private static readonly IReadOnlySet<string> None = new HashSet<string>();

    public string Query { get; set; } = "";
    /// <summary>카드 이름의 글자 수(<see cref="CountLetters"/>). 0이면 거르지 않습니다.</summary>
    public int NameLength { get; set; }
    /// <summary>시리즈("A"), 세트 코드("A1"), 그 안의 팩 ID("Charizard").</summary>
    public IReadOnlySet<string> Packs { get; set; } = None;
    public IReadOnlySet<string> Types { get; set; } = None;
    public IReadOnlySet<string> Elements { get; set; } = None;
    public IReadOnlySet<string> Stages { get; set; } = None;
    public IReadOnlySet<string> Rarities { get; set; } = None;
    public IReadOnlySet<string> Keywords { get; set; } = None;
    /// <summary>후퇴에 필요한 에너지 수.</summary>
    public IReadOnlySet<string> Retreats { get; set; } = None;
    /// <summary>약점 타입. 약점이 없는 포켓몬은 <see cref="Labels.NoWeakness"/>입니다.</summary>
    public IReadOnlySet<string> Weaknesses { get; set; } = None;
    /// <summary>TCG 레귤레이션 마크.</summary>
    public IReadOnlySet<string> Regulations { get; set; } = None;
    /// <summary>특성이 있으면 "yes", 없으면 "no".</summary>
    public IReadOnlySet<string> Abilities { get; set; } = None;
    /// <summary>기술 에너지 조건(<see cref="EnergyCost"/> 형식). 하나라도 맞는 기술이 있으면 됩니다.</summary>
    public IReadOnlyList<string> Costs { get; set; } = [];
    /// <summary>기술에 필요한 에너지의 전체 개수(<see cref="EnergyCost.Total"/>). Costs도 골랐으면 한 기술이 둘 다 맞아야 합니다.</summary>
    public IReadOnlySet<string> CostTotals { get; set; } = None;
    public int? HpMin { get; set; }
    public int? HpMax { get; set; }
    /// <summary>카드의 가장 작은 기술 데미지가 이 값 이상이어야 합니다.</summary>
    public int? DamageMin { get; set; }
    /// <summary>카드의 가장 큰 기술 데미지가 이 값 이하여야 합니다.</summary>
    public int? DamageMax { get; set; }
    /// <summary>하이클래스팩에 다시 실린, 일러스트가 같은 카드를 뺍니다(<see cref="Card.IsReprint"/>).</summary>
    public bool HideReprints { get; set; }
    public string Sort { get; set; } = "";

    /// <summary>상세 정보(HP, 기술)가 있어야 하는 정렬인지 여부.</summary>
    private bool SortsByDetails => Sort is "hp" or "hplow" or "dmg" or "dmglow";

    /// <summary>값을 고른 항목 수.</summary>
    public int ActiveCount => new[] { Packs, Types, Elements, Stages, Rarities, Keywords, Retreats, Weaknesses, Regulations, Abilities, CostTotals }.Count(s => s.Count > 0)
        + (HasHp ? 1 : 0) + (HasDamage ? 1 : 0) + (Costs.Count > 0 ? 1 : 0) + (HideReprints ? 1 : 0) + (NameLength > 0 ? 1 : 0);

    private bool HasHp => HpMin is not null || HpMax is not null;
    private bool HasDamage => DamageMin is not null || DamageMax is not null;

    public bool IsEmpty => string.IsNullOrWhiteSpace(Query) && ActiveCount == 0;

    /// <summary>상세 정보가 있어야만 판단할 수 있는 조건을 쓰고 있는지 여부.</summary>
    private bool NeedsDetails => Types.Count + Elements.Count + Stages.Count + Keywords.Count + Retreats.Count + Weaknesses.Count + Abilities.Count + Costs.Count + CostTotals.Count > 0 || HasHp || HasDamage || SortsByDetails;

    public static string Normalize(string text)
    {
        var buffer = new System.Text.StringBuilder(text.Length);
        foreach (var c in text)
            if (!char.IsWhiteSpace(c)) buffer.Append(char.ToLowerInvariant(c));
        return buffer.ToString();
    }

    // TCG 카드 이름 뒤에 붙는 영문 표기(포켓몬 EX, GX, V, VMAX, VSTAR, V-UNION, BREAK, LV.X). "두트리오V"처럼 붙여 쓴 카드도 있습니다.
    // 대문자만 찾으므로 폴리곤Z, 폴리곤2, 메가리자몽X처럼 이름에 들어 있는 글자는 그대로 셉니다.
    private static readonly Regex NameMark = new(@"[ -]?(?:EX|GX|VMAX|VSTAR|V-UNION|V|BREAK|LV\.X)$", RegexOptions.CultureInvariant);

    /// <summary>
    /// 띄어쓰기와 이름 뒤의 영문 표기를 뺀 이름의 글자 수. 포켓몬 ex의 ex는 언어에 따라 "이름 ex", "이름-ex", "이름ex"로 적혀 있고,
    /// 이름이 ex로 끝나는 다른 말과 헷갈리지 않도록 ex 카드일 때만 뺍니다.
    /// </summary>
    public static int CountLetters(string name, bool isEx)
    {
        var bare = isEx ? Regex.Replace(name, "[ -]?ex$", "") : NameMark.Replace(name, "");
        return new StringInfo(string.Concat(bare.Where(c => !char.IsWhiteSpace(c)))).LengthInTextElements;
    }

    /// <param name="cards">기본 정렬(최신순) 순서로 늘어놓은 카드(CardCatalog.Cards). 기본 정렬이면 이 순서를 그대로 씁니다.</param>
    /// <param name="localName">선택한 언어의 카드 이름. 이 이름으로도 검색되고, 글자 수도 이 이름으로 셉니다.</param>
    public List<Card> Apply(IEnumerable<Card> cards, Func<Card, string> localName, out int missingDetails)
    {
        // 띄어쓰기로 나눈 단어가 모두 들어간 카드를 찾습니다.
        var words = Query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(w => w.ToLowerInvariant()).ToArray();

        var costs = Costs.Select(EnergyCost.Parse).ToArray();

        var basic = cards.Where(c =>
            // TCG는 카드 이름이 한국어 하나뿐이고 SearchKey에 이미 들어 있어, 언어별 이름은 Pocket에서만 봅니다.
            words.All(w => c.SearchKey.Contains(w, StringComparison.Ordinal)
                || (c.Game.UsesLanguageData && localName(c).Contains(w, StringComparison.OrdinalIgnoreCase)))
            && (NameLength == 0 || CountLetters(localName(c), c.IsEx) == NameLength)
            && (Packs.Count == 0 || Packs.Contains(c.Set.Series) || Packs.Contains(c.Set.Code) || c.PackIds.Any(Packs.Contains))
            && (Rarities.Count == 0 || Rarities.Contains(c.Rarity))
            && (Regulations.Count == 0 || (c.Regulation is { } regulation && Regulations.Contains(regulation)))
            && !(HideReprints && c.IsReprint)).ToList();

        missingDetails = NeedsDetails ? basic.Count(c => !c.HasDetails) : 0;

        var result = basic.Where(c =>
            (Types.Count == 0 || (c.Kind is { } kind && Types.Contains(kind)))
            && (Elements.Count == 0 || c.Info.Elements?.Any(Elements.Contains) == true)
            && (Stages.Count == 0 || (c.Info.Stage is { } stage && Stages.Contains(stage)))
            && (Keywords.Count == 0 || c.Info.Keywords?.Any(Keywords.Contains) == true)
            // HP, 후퇴, 특성, 기술은 포켓몬에게만 있으므로 이 조건을 쓰면 트레이너스는 빠집니다.
            && (!HasHp || (c.Info.Hp is { } hp && hp >= (HpMin ?? 0) && hp <= (HpMax ?? int.MaxValue)))
            && (!HasDamage || (c.DamageRange is { } damage && damage.Min >= (DamageMin ?? 0) && damage.Max <= (DamageMax ?? int.MaxValue)))
            && (Retreats.Count == 0 || (c.Info.Type == "pokemon" && Retreats.Contains((c.Info.RetreatCost ?? 0).ToString())))
            && (Weaknesses.Count == 0 || (c.Info.Type == "pokemon" && Weaknesses.Contains(c.Info.Weakness ?? Labels.NoWeakness)))
            && (Abilities.Count == 0 || (c.Info.Type == "pokemon" && Abilities.Contains(c.Info.Ability is null ? "no" : "yes")))
            && (Costs.Count + CostTotals.Count == 0 || c.Info.Attacks?.Any(a =>
                (Costs.Count == 0 || costs.Any(p => EnergyCost.Matches(a, p)))
                && (CostTotals.Count == 0 || CostTotals.Contains(EnergyCost.Total(a)))) == true)
            && (!SortsByDetails || c.HasDetails));

        // HP나 기술이 없는 카드(트레이너스 등)는 높은순이든 낮은순이든 맨 뒤에 둡니다. 기본 정렬(최신순)은 받은 순서 그대로입니다.
        return (Sort switch
        {
            "old" => result.OrderBy(c => c.Set.ReleaseDate).ThenBy(c => c.Set.Code, StringComparer.Ordinal).ThenBy(c => c.Number),
            "name" => result.OrderBy(localName, StringComparer.Ordinal).ThenByDescending(c => c.Set.ReleaseDate).ThenBy(c => c.Number),
            "hp" => result.OrderBy(c => c.Info.Hp is null).ThenByDescending(c => c.Info.Hp).ThenByDescending(c => c.Set.ReleaseDate).ThenBy(c => c.Number),
            "hplow" => result.OrderBy(c => c.Info.Hp is null).ThenBy(c => c.Info.Hp).ThenByDescending(c => c.Set.ReleaseDate).ThenBy(c => c.Number),
            "dmg" => result.OrderBy(c => c.DamageRange is null).ThenByDescending(c => c.DamageRange?.Max).ThenByDescending(c => c.Set.ReleaseDate).ThenBy(c => c.Number),
            "dmglow" => result.OrderBy(c => c.DamageRange is null).ThenBy(c => c.DamageRange?.Max).ThenByDescending(c => c.Set.ReleaseDate).ThenBy(c => c.Number),
            _ => result,
        }).ToList();
    }
}
