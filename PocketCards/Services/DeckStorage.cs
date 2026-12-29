using Microsoft.JSInterop;

namespace PocketCards.Services;

/// <param name="CardIds">덱에 든 카드("A1-36" 같은 세트-번호). 같은 카드 2장이면 두 번 들어 있습니다.</param>
/// <param name="Energies">덱 에너지 종류("darkness" 등).</param>
/// <param name="CoverIds">대표 카드. 고른 순서대로입니다.</param>
public sealed record SavedDeck(IReadOnlyList<string> CardIds, IReadOnlyList<string> Energies, string Title, IReadOnlyList<string> CoverIds);

/// <summary>
/// 덱을 저장하는 곳. 지금은 브라우저(localStorage)에 저장하고,
/// 나중에 로그인을 붙이면 계정별로 저장하는 구현으로 바꿔 끼웁니다(Program.cs의 등록만 바꾸면 됩니다).
/// </summary>
public interface IDeckStorage
{
    /// <summary>저장된 덱. 저장된 것이 없으면 빈 덱입니다.</summary>
    Task<SavedDeck> LoadAsync();

    Task SaveAsync(SavedDeck deck);
}

/// <summary>브라우저의 localStorage에 저장합니다. 카드 ID, 에너지, 대표 카드는 각각 쉼표로 잇습니다.</summary>
public sealed class LocalDeckStorage(IJSRuntime js) : IDeckStorage
{
    private const string CardsKey = "deck";
    private const string EnergiesKey = "deck-energies";
    private const string TitleKey = "deck-title";
    private const string CoversKey = "deck-covers";

    public async Task<SavedDeck> LoadAsync() =>
        new(await LoadListAsync(CardsKey), await LoadListAsync(EnergiesKey), await LoadTextAsync(TitleKey), await LoadListAsync(CoversKey));

    public async Task SaveAsync(SavedDeck deck)
    {
        await js.InvokeVoidAsync("pocketCards.save", CardsKey, string.Join(',', deck.CardIds));
        await js.InvokeVoidAsync("pocketCards.save", EnergiesKey, string.Join(',', deck.Energies));
        await js.InvokeVoidAsync("pocketCards.save", TitleKey, deck.Title);
        await js.InvokeVoidAsync("pocketCards.save", CoversKey, string.Join(',', deck.CoverIds));
    }

    private async Task<string[]> LoadListAsync(string key) =>
        (await LoadTextAsync(key)).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private async Task<string> LoadTextAsync(string key) => await js.InvokeAsync<string?>("pocketCards.load", key) ?? "";
}
