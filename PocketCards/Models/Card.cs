namespace PocketCards.Models;

public sealed record CardSet(string Code, string Name, DateOnly ReleaseDate, IReadOnlyList<Pack> Packs)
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
}
