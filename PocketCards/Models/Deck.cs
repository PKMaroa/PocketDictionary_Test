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
    public const int MaxCovers = 3;
    public const int MaxTitleLength = 30;

    private readonly List<Card> _cards = [];
    private readonly List<Card> _covers = [];

    /// <summary>덱 일람과 2차원 코드 그림에 적는 제목. 비어 있어도 됩니다.</summary>
    public string Title { get; set; } = "";

    /// <summary>그림 위쪽에 보여 줄 대표 카드. 덱에 든 카드에서 고른 순서대로입니다.</summary>
    public IReadOnlyList<Card> Covers => _covers;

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

    /// <summary>1장을 뺍니다. 덱에 더 남아 있지 않으면 대표 카드에서도 빠집니다.</summary>
    public bool Remove(Card card)
    {
        if (!_cards.Remove(card)) return false;
        if (!_cards.Contains(card)) _covers.Remove(card);
        return true;
    }

    /// <summary>카드와 대표 카드를 모두 뺍니다. 제목은 남습니다.</summary>
    public void Clear()
    {
        _cards.Clear();
        _covers.Clear();
    }

    /// <summary>대표 카드로 고르거나 고른 것을 뺍니다. 덱에 없는 카드이거나 이미 <see cref="MaxCovers"/>장이면 그대로입니다.</summary>
    public void ToggleCover(Card card)
    {
        if (!_covers.Remove(card) && _covers.Count < MaxCovers && _cards.Contains(card)) _covers.Add(card);
    }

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
