namespace PocketCards.Models;

/// <summary>데이터 코드값과 한국어 이름. 화면에는 UiText로 번역해 보여 줍니다. 모르는 코드는 그대로 표시합니다.</summary>
public static class Labels
{
    /// <summary>모든 타입. 페어리는 TCG에만 있습니다. 게임마다 쓰는 타입은 CardGame.Elements입니다.</summary>
    public static readonly IReadOnlyList<(string Code, string Name)> Elements =
    [
        ("grass", "풀"), ("fire", "불꽃"), ("water", "물"), ("lightning", "번개"), ("psychic", "초"),
        ("fighting", "격투"), ("darkness", "악"), ("metal", "강철"), ("fairy", "페어리"), ("dragon", "드래곤"), ("colorless", "무색"),
    ];

    public static bool IsElement(string code) => Elements.Any(e => e.Code == code);

    /// <summary>약점·저항력 필터에서 약점이 없는 카드를 고르는 값.</summary>
    public const string NoWeakness = "none";

    // 아래는 Pocket의 선택지입니다(CardGame.Pocket). TCG의 선택지는 CardGame.Tcg에 있습니다.
    // 묶음(pokemons, trainers)은 필터의 트리에서만 씁니다. "pokemon"은 예전 주소와 맞추려고 일반 포켓몬으로 그대로 둡니다.
    public static readonly (string Code, string Name, string? Parent)[] TypeTree =
    [
        ("pokemons", "포켓몬", null),
        ("pokemon", "포켓몬(일반)", "pokemons"), ("ex", "포켓몬 ex", "pokemons"), ("mega", "메가진화 포켓몬 ex", "pokemons"),
        ("trainers", "트레이너스", null),
        ("supporter", "서포트", "trainers"), ("item", "아이템", "trainers"),
        ("tool", "포켓몬의 도구", "trainers"), ("stadium", "스타디움", "trainers"), ("fossil", "화석", "trainers"),
    ];

    /// <summary>종류 필터의 선택지. 묶음 바로 뒤에 그 안의 종류가 옵니다.</summary>
    public static readonly IReadOnlyList<(string Code, string Name)> Types = TypeTree.Select(t => (t.Code, t.Name)).ToArray();

    /// <summary>종류가 들어 있는 묶음. 묶음이면 null입니다.</summary>
    public static string? TypeParent(string code) => TypeTree.FirstOrDefault(t => t.Code == code).Parent;

    public static readonly IReadOnlyList<(string Code, string Name)> Stages =
        [("basic", "기본"), ("1", "1진화"), ("2", "2진화")];

    public static readonly IReadOnlyList<(string Code, string Name)> Abilities = [("yes", "있음"), ("no", "없음")];

    // 묶음(normal, special, shiny)은 필터의 트리에서만 쓰고, 카드에는 그 아래 값만 들어 있습니다.
    public static readonly (string Code, string Name, string? Parent)[] RarityTree =
    [
        ("normal", "일반 일러스트", null),
        ("C", "◇", "normal"), ("U", "◇◇", "normal"), ("R", "◇◇◇", "normal"), ("RR", "◇◇◇◇", "normal"),
        ("special", "특별 일러스트", null),
        ("AR", "☆ 아트 레어", "special"), ("SR", "☆☆ 슈퍼 레어", "special"), ("SAR", "☆☆ 스페셜 아트", "special"),
        ("IM", "☆☆☆ 이머시브", "special"), ("UR", "♛ 크라운", "special"),
        ("shiny", "색이 다른 포켓몬", null),
        ("S", "✸ 색이 다른", "shiny"), ("SSR", "✸✸ 색이 다른", "shiny"),
        ("AN", "특별 카드", null),
    ];

    /// <summary>레어도 필터의 선택지. 묶음 바로 뒤에 그 안의 레어도가 옵니다.</summary>
    public static readonly IReadOnlyList<(string Code, string Name)> Rarities = RarityTree.Select(r => (r.Code, r.Name)).ToArray();

    /// <summary>레어도가 들어 있는 묶음. 묶음이면 null입니다.</summary>
    public static string? RarityParent(string code) => RarityTree.FirstOrDefault(r => r.Code == code).Parent;

    /// <summary>카드 정렬. 빈 값은 최신순입니다. "hp"는 예전 주소와 맞추려고 그대로 둡니다. 공격력은 카드에서 가장 센 기술의 데미지입니다.</summary>
    public static readonly IReadOnlyList<(string Code, string Name)> Sorts =
        [("", "최신순"), ("old", "오래된순"), ("name", "이름순"), ("hp", "HP 높은순"), ("hplow", "HP 낮은순"), ("dmg", "공격력 높은순"), ("dmglow", "공격력 낮은순")];

    /// <summary>고를 수 있는 언어. 나라 이름은 화면 언어로 번역하고, 언어 이름은 그 언어로 적어 누구나 자기 언어를 찾을 수 있게 합니다.</summary>
    public static readonly IReadOnlyList<(string Code, string Country, string Name)> Languages =
    [
        ("ko_KR", "대한민국", "한국어"), ("en_US", "미국", "English"), ("ja_JP", "일본", "日本語"),
        ("zh_TW", "대만", "繁體中文"), ("fr_FR", "프랑스", "Français"), ("de_DE", "독일", "Deutsch"),
        ("es_ES", "스페인", "Español"), ("it_IT", "이탈리아", "Italiano"), ("pt_BR", "브라질", "Português"),
    ];

    /// <summary>카드 목록에서 빛 효과가 있는 레어도인지. Pocket은 ◇~◇◇◇, TCG는 C·U·R 같은 기본 레어도와 레어도가 없는 카드만 없습니다.</summary>
    public static bool HasGlow(string rarity) => rarity is "RR" or "AR" or "SR" or "SAR" or "IM" or "UR" or "S" or "SSR" or "AN"
        or "RRR" or "HR" or "MUR" or "MA" or "BWR" or "CHR" or "CSR" or "ACE" or "PR" or "K" or "A" or "(빛)";

    /// <summary>빛 효과의 CSS 이름(app.css의 fx-*). TCG에만 있는 레어도는 가장 비슷한 Pocket 레어도의 효과를 씁니다.</summary>
    public static string GlowClass(string rarity) => "fx-" + (rarity switch
    {
        "RRR" or "CHR" or "PR" or "K" or "A" or "(빛)" => "rr",
        "CSR" => "ar",
        "HR" or "MA" or "BWR" => "sar",
        "MUR" => "ur",
        "ACE" => "sr",
        _ => rarity,
    }).ToLowerInvariant();

    /// <summary>"☆☆ 슈퍼 레어"에서 기호만 돌려줍니다.</summary>
    public static string RaritySymbol(string rarity) => rarity == "AN" ? "" : Find(Rarities, rarity).Split(' ')[0];

    public static string Find(IReadOnlyList<(string Code, string Name)> list, string? code)
    {
        foreach (var (c, name) in list)
            if (c == code) return name;
        return code ?? "";
    }
}
