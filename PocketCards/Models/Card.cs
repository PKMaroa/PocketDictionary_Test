namespace PocketCards.Models;

/// <param name="Series">"A", "B", "C" 같은 시리즈. 프로모도 자기 시리즈에 들어갑니다.</param>
public sealed record CardSet(string Code, string Name, string Series, DateOnly ReleaseDate, IReadOnlyList<Pack> Packs)
{
    public const string PromoPrefix = "PROMO-";
    public bool IsPromo => Code.StartsWith(PromoPrefix, StringComparison.Ordinal);
}

public sealed record Pack(string Id, string Name);

/// <summary>세트에 수록된 카드 한 장. HP나 기술처럼 일러스트와 무관한 정보는 <see cref="Info"/>에 있습니다.</summary>
public sealed class Card
{
    public required string Id { get; init; }
    public required CardSet Set { get; init; }
    public required int Number { get; init; }
    public required string Rarity { get; init; }
    public required IReadOnlyList<string> PackIds { get; init; }
    public required CardDto Info { get; init; }

    /// <summary>공백을 없애고 소문자로 바꾼 검색용 문자열.</summary>
    public required string SearchKey { get; init; }

    public string Name => Info.Name;
    public bool HasDetails => Info.Type is not null;
    public bool IsEx => Name.EndsWith(" ex", StringComparison.Ordinal);

    /// <summary>종류 코드(Labels.Types). 포켓몬 ex는 일반 포켓몬과 나눕니다.</summary>
    public string? Kind => IsEx ? "ex" : Info.Type;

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
