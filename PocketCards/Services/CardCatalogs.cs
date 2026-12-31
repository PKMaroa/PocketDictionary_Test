using PocketCards.Models;

namespace PocketCards.Services;

/// <summary>게임별 카드 목록. 각 목록은 그 게임의 페이지를 처음 열 때 받습니다.</summary>
public sealed class CardCatalogs(HttpClient http, CardTexts texts, UiText text)
{
    public CardCatalog Pocket { get; } = new(http, texts, text, CardGame.Pocket);
    public CardCatalog Tcg { get; } = new(http, texts, text, CardGame.Tcg);

    public IEnumerable<CardCatalog> All => [Pocket, Tcg];

    public CardCatalog For(CardGame game) => game == CardGame.Tcg ? Tcg : Pocket;
}
