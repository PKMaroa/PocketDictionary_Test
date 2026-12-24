namespace PocketCards.Models;

/// <summary>데이터 코드값과 화면에 보이는 한국어 이름. 모르는 코드는 그대로 표시합니다.</summary>
public static class Labels
{
    public static readonly IReadOnlyList<(string Code, string Name)> Elements =
    [
        ("grass", "풀"), ("fire", "불꽃"), ("water", "물"), ("lightning", "번개"), ("psychic", "초"),
        ("fighting", "격투"), ("darkness", "악"), ("metal", "강철"), ("dragon", "드래곤"), ("colorless", "무색"),
    ];

    public static readonly IReadOnlyList<(string Code, string Name)> Types =
    [
        ("pokemon", "포켓몬(일반)"), ("ex", "포켓몬 ex"),
        ("supporter", "서포트"), ("item", "아이템"),
        ("tool", "포켓몬의 도구"), ("stadium", "스타디움"), ("fossil", "화석"),
    ];

    public static readonly IReadOnlyList<(string Code, string Name)> Stages =
        [("basic", "기본"), ("1", "1진화"), ("2", "2진화")];

    public static readonly IReadOnlyList<(string Code, string Name)> Abilities = [("yes", "있음"), ("no", "없음")];

    public static readonly IReadOnlyList<(string Code, string Name)> Rarities =
    [
        ("C", "◇"), ("U", "◇◇"), ("R", "◇◇◇"), ("RR", "◇◇◇◇"),
        ("AR", "☆ 아트 레어"), ("SR", "☆☆ 슈퍼 레어"), ("SAR", "☆☆ 스페셜 아트"), ("IM", "☆☆☆ 이머시브"),
        ("S", "✸ 색이 다른"), ("SSR", "✸✸ 색이 다른"), ("UR", "♛ 크라운"), ("AN", "특별 카드"),
    ];

    /// <summary>"☆☆ 슈퍼 레어"에서 기호만 돌려줍니다.</summary>
    public static string RaritySymbol(string rarity) => rarity == "AN" ? "" : Find(Rarities, rarity).Split(' ')[0];

    public static string Find(IReadOnlyList<(string Code, string Name)> list, string? code)
    {
        foreach (var (c, name) in list)
            if (c == code) return name;
        return code ?? "";
    }
}
