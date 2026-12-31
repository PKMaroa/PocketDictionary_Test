namespace PocketCards.Models;

/// <param name="names">"ko", "en"처럼 언어별 세트 이름.</param>
public sealed class CardSet(string code, IReadOnlyDictionary<string, string> names, string series, DateOnly releaseDate, IReadOnlyList<Pack> packs)
{
    public string Code { get; } = code;
    public IReadOnlyDictionary<string, string> Names => names;
    /// <summary>"A", "B", "C" 같은 시리즈. 프로모도 자기 시리즈에 들어갑니다.</summary>
    public string Series => series;
    public DateOnly ReleaseDate => releaseDate;
    public IReadOnlyList<Pack> Packs => packs;

    /// <summary>지금 언어의 이름. CardCatalog.Localize가 채웁니다.</summary>
    public string Name { get; set; } = code;

    public const string PromoPrefix = "PROMO-";
    public bool IsPromo => Code.StartsWith(PromoPrefix, StringComparison.Ordinal);
}

public sealed class Pack(string id)
{
    public string Id { get; } = id;

    /// <summary>지금 언어의 이름. CardCatalog.Localize가 채웁니다.</summary>
    public string Name { get; set; } = id;
}

/// <summary>세트에 수록된 카드 한 장. HP나 기술처럼 일러스트와 무관한 정보는 <see cref="Info"/>에 있습니다.</summary>
public sealed class Card
{
    public required CardGame Game { get; init; }
    public required string Id { get; init; }
    public required CardSet Set { get; init; }
    public required int Number { get; init; }
    public required string Rarity { get; init; }
    public required IReadOnlyList<string> PackIds { get; init; }
    public required CardDto Info { get; init; }

    /// <summary>하이클래스팩에 다시 실린, 예전 세트와 일러스트가 같은 카드인지 여부.</summary>
    public required bool IsReprint { get; init; }

    /// <summary>공백을 없애고 소문자로 바꾼 검색용 문자열.</summary>
    public required string SearchKey { get; init; }

    /// <summary>TCG 카드 이미지의 경로(<see cref="PrintDto.Image"/>). Pocket은 null입니다.</summary>
    public string? Image { get; init; }

    /// <summary>TCG 레귤레이션 마크. Pocket과 마크가 없는 카드는 null입니다.</summary>
    public string? Regulation { get; init; }

    public string Name => Info.Name;
    public bool HasDetails => Info.Type is not null;
    public bool IsEx => Name.EndsWith(" ex", StringComparison.Ordinal);

    /// <summary>
    /// 메가진화 포켓몬인지. 메가진화 포켓몬 ex("메가리자몽X ex"), TCG의 M진화 포켓몬 EX("M리자몽 EX"), 메가진화하는 태그 팀 GX("메가깜까미&마기라스 GX")입니다.
    /// 이름이 "메가"로 시작하는 메가니움, 메가자리는 메가진화가 아닙니다("메가메가니움 ex"는 메가진화입니다).
    /// </summary>
    public bool IsMega =>
        (Info.Type == "pokemon" && Name.StartsWith("메가", StringComparison.Ordinal)
            && !Name.StartsWith("메가니움", StringComparison.Ordinal) && !Name.StartsWith("메가자리", StringComparison.Ordinal))
        || (Name.StartsWith('M') && Name.EndsWith(" EX", StringComparison.Ordinal));

    /// <summary>포켓몬 VMAX(다이맥스)인지. TCG 카드에만 있습니다.</summary>
    public bool IsVmax => Name.EndsWith(" VMAX", StringComparison.Ordinal);

    /// <summary>테라스탈 포켓몬인지. TCG 데이터에는 테라스탈 규칙이 에너지가 없는 "테라스탈" 기술로 들어 있습니다.</summary>
    public bool IsTera => Info.Attacks is { } attacks && attacks.Any(a => a.Name == "테라스탈" && a.Cost.Length == 0);

    /// <summary>포켓몬 GX인지. TCG 카드에만 있고, "이븐곰 GX"처럼 이름이 GX로 끝납니다(띄어 쓰지 않은 카드도 있습니다).</summary>
    public bool IsGx => Info.Type == "pokemon" && Name.EndsWith("GX", StringComparison.Ordinal);

    /// <summary>테라파고스는 모든 타입의 힘을 지닌 스텔라 테라스탈입니다.</summary>
    public bool IsStellar => IsTera && Name.StartsWith("테라파고스", StringComparison.Ordinal);

    /// <summary>종류 코드(CardGame.Types). 포켓몬 ex는 일반 포켓몬과, 메가진화 포켓몬 ex는 포켓몬 ex와 나눕니다. TCG는 데이터에 적힌 값을 씁니다.</summary>
    public string? Kind => Info.Kind ?? (IsMega ? "mega" : IsEx ? "ex" : Info.Type);

    /// <summary>기술 데미지 중 가장 작은 값과 가장 큰 값. 기술이 없으면 null입니다.</summary>
    public (int Min, int Max)? DamageRange => _damageRange ??= Info.Attacks is { Length: > 0 } attacks
        ? (attacks.Min(Damage), attacks.Max(Damage))
        : null;

    private (int Min, int Max)? _damageRange;

    /// <summary>
    /// 카드에 적힌 데미지 숫자. "50+", "30x", "100-"처럼 효과로 바뀌는 데미지도 적힌 숫자로 보고, 데미지가 없으면 0입니다.
    /// </summary>
    public static int Damage(AttackDto attack)
    {
        var digits = attack.Damage is null ? "" : string.Concat(attack.Damage.TakeWhile(char.IsAsciiDigit));
        return int.TryParse(digits, out var damage) ? damage : 0;
    }
}
