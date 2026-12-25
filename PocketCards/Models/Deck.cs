namespace PocketCards.Models;

/// <summary>덱에 카드를 넣을 수 있는지 판단한 결과.</summary>
public enum DeckAddResult
{
    Ok,
    /// <summary>덱이 이미 <see cref="Deck.MaxCards"/>장입니다.</summary>
    Full,
    /// <summary>이름이 같은 카드가 이미 <see cref="Deck.MaxCopies"/>장 있습니다.</summary>
    TooManyCopies,
}

/// <summary>
/// 덱 하나. 카드는 세트에 수록된 한 장(<see cref="Card"/>) 단위로 넣으므로 고른 일러스트가 그대로 남습니다.
/// 규칙: 최대 20장, 이름이 같은 카드는 일러스트나 팩이 달라도 합쳐서 2장까지.
/// "피카츄"와 "피카츄 ex"처럼 이름이 다르면 다른 카드입니다.
/// </summary>
public sealed class Deck
{
    public const int MaxCards = 20;
    public const int MaxCopies = 2;

    private readonly List<Card> _cards = [];

    public IReadOnlyList<Card> Cards => _cards;

    public int Count => _cards.Count;

    public bool IsFull => _cards.Count >= MaxCards;

    /// <summary>게임에서 덱으로 쓰려면 기본 포켓몬이 1장 이상 있어야 합니다.</summary>
    public bool HasBasicPokemon => _cards.Any(c => c.Info.Type == "pokemon" && c.Info.Stage == "basic");

    /// <summary>같은 카드로 치는 기준. 한국어 카드 이름이 같으면 같은 카드입니다.</summary>
    public static string NameKey(Card card) => card.Name;

    /// <summary>덱에 들어 있는, 이 카드와 이름이 같은 카드 수.</summary>
    public int CopiesOf(Card card) => _cards.Count(c => NameKey(c) == NameKey(card));

    public DeckAddResult CanAdd(Card card) =>
        IsFull ? DeckAddResult.Full
        : CopiesOf(card) >= MaxCopies ? DeckAddResult.TooManyCopies
        : DeckAddResult.Ok;

    public DeckAddResult Add(Card card)
    {
        var result = CanAdd(card);
        if (result == DeckAddResult.Ok) _cards.Add(card);
        return result;
    }

    public bool Remove(Card card) => _cards.Remove(card);

    public void Clear() => _cards.Clear();

    /// <summary>보여 줄 순서: 포켓몬, 포켓몬 ex, 트레이너스 순으로, 그 안에서는 이름순. 같은 카드는 붙어 있습니다.</summary>
    public IEnumerable<Card> Sorted(Func<Card, string> localName) => _cards
        .OrderBy(c => KindOrder(c.Kind))
        .ThenBy(localName, StringComparer.Ordinal)
        .ThenBy(c => c.Id, StringComparer.Ordinal);

    private static int KindOrder(string? kind)
    {
        for (var i = 0; i < Labels.Types.Count; i++)
            if (Labels.Types[i].Code == kind) return i;
        return Labels.Types.Count;
    }
}
