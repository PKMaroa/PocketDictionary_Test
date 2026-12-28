namespace PocketCards.Models;

/// <summary>
/// 기술 에너지 조건 하나를 "fire2.colorless1"처럼 정해진 순서의 문자열로 나타냅니다.
/// 종류와 개수가 같으면 문자열도 같아 중복을 가려낼 수 있고, 주소에도 그대로 적습니다.
/// </summary>
public static class EnergyCost
{
    /// <summary>기술 에너지(개수) 필터의 선택지. 마지막 값은 그 개수 이상을 모두 뜻합니다.</summary>
    public static readonly IReadOnlyList<(string Code, string Name)> Totals = [("0", "0개"), ("1", "1개"), ("2", "2개"), ("3", "3개"), ("4", "4개"), ("5", "5개 이상")];

    /// <summary>기술에 필요한 에너지를 종류와 상관없이 모두 더한 개수의 <see cref="Totals"/> 코드.</summary>
    public static string Total(AttackDto attack) => Math.Min(attack.Cost.Length, Totals.Count - 1).ToString();

    public const int MaxCount = 5;

    /// <summary>기술에 쓰이는 에너지 종류. 드래곤 에너지는 없습니다.</summary>
    public static readonly IReadOnlyList<(string Code, string Name)> Elements = Labels.Elements.Where(e => e.Code != "dragon").ToArray();

    public static string Format(IEnumerable<(string Element, int Count)> parts)
    {
        var counts = parts.ToDictionary(p => p.Element, p => p.Count);
        return string.Join('.', Elements.Where(e => counts.ContainsKey(e.Code)).Select(e => $"{e.Code}{counts[e.Code]}"));
    }

    /// <summary>적은 에너지가 모두 그 개수 이상 들어가는 기술이면 true. 적지 않은 에너지가 더 들어가도 됩니다.</summary>
    public static bool Matches(AttackDto attack, IReadOnlyList<(string Element, int Count)> parts) =>
        parts.All(p => attack.Cost.Count(e => e == p.Element) >= p.Count);

    /// <summary>주소에 적힌 값처럼 믿을 수 없는 글도 읽습니다. 잘못된 부분이 있으면 빈 목록입니다.</summary>
    public static IReadOnlyList<(string Element, int Count)> Parse(string text)
    {
        var parts = text.Split('.').Select(p => (Element: p.Length == 0 ? "" : p[..^1], Count: p.Length == 0 ? 0 : p[^1] - '0')).ToList();
        var valid = parts.All(p => p.Count is >= 1 and <= MaxCount && Elements.Any(e => e.Code == p.Element))
            && parts.DistinctBy(p => p.Element).Count() == parts.Count;
        return valid ? parts : [];
    }
}
