using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using PocketCards.Models;

namespace PocketCards.Services;

/// <summary>사이트의 언어. 화면 글, 카드 이미지, 카드 글, 세트·키워드 이름을 한꺼번에 바꿉니다.</summary>
public sealed class SiteLanguage(HttpClient http, IJSRuntime js, UiText text, CardImages images, CardTexts texts, CardCatalogs catalogs, ILogger<SiteLanguage> logger)
{
    private const string StorageKey = "card-language";

    private static readonly string? Version = typeof(SiteLanguage).Assembly.GetName().Version?.ToString();

    private readonly Dictionary<string, IReadOnlyDictionary<string, string>> _loaded = new() { [UiText.Korean] = new Dictionary<string, string>() };

    /// <summary>모든 컴포넌트가 받는 T. 언어가 바뀌면 T를 쓰는 화면이 모두 다시 그려집니다.</summary>
    public CascadingValueSource<UiText> Source { get; } = new(text, isFixed: false);

    /// <summary>지난번에 고른 언어의 화면 글을 준비합니다. 처음이거나 받지 못하면 한국어입니다.</summary>
    public async Task InitializeAsync()
    {
        var saved = await js.InvokeAsync<string?>("pocketCards.load", StorageKey);
        if (saved is null || Labels.Languages.All(l => l.Code != saved)) return;
        try { text.Use(saved, await UiTextsAsync(saved)); }
        catch (Exception ex)
        {
            logger.LogError(ex, "화면 번역을 불러오지 못해 한국어로 표시합니다.");
            await js.InvokeVoidAsync("pocketCards.setLanguage", text.Language);
        }
    }

    /// <summary>
    /// 카드를 쓰는 페이지가 처음 열릴 때 카드 목록과 지금 언어의 카드 자료를 불러옵니다. 지정하지 않으면 Pocket 카드입니다.
    /// TCG는 한국판 카드만 있어 언어별 카드 그림과 글을 받지 않습니다.
    /// </summary>
    public async Task LoadCardsAsync(CardCatalog? catalog = null)
    {
        catalog ??= catalogs.Pocket;
        string language;
        do
        {
            language = text.Language;
            await (catalog.Game.UsesLanguageData
                ? Task.WhenAll(catalog.LoadAsync(), images.LoadAsync(language), texts.LoadAsync(language))
                : catalog.LoadAsync());
        } while (language != text.Language); // 받는 동안 언어를 바꿨으면 그 언어로 다시 받습니다.
        if (catalog.Game.UsesLanguageData) UseLanguageData(language);
        catalog.Localize();
    }

    /// <summary>모두 받은 뒤에 바꾸므로, 실패하면 예외가 나고 언어는 그대로입니다.</summary>
    public async Task ChangeAsync(string language)
    {
        var pocketLoaded = catalogs.Pocket.Cards.Count > 0;
        var ui = UiTextsAsync(language);
        await (pocketLoaded ? Task.WhenAll(ui, images.LoadAsync(language), texts.LoadAsync(language)) : ui);
        text.Use(language, await ui);
        if (catalogs.Pocket.Cards.Count > 0)
        {
            // 화면 글만 받는 사이에 카드 목록이 도착했을 수 있습니다. 이미 받은 언어면 바로 끝납니다.
            await Task.WhenAll(images.LoadAsync(language), texts.LoadAsync(language));
            UseLanguageData(language);
        }
        foreach (var catalog in catalogs.All.Where(c => c.Cards.Count > 0)) catalog.Localize();
        await js.InvokeVoidAsync("pocketCards.save", StorageKey, language);
        await js.InvokeVoidAsync("pocketCards.setLanguage", language);
        await Source.NotifyChangedAsync();
    }

    private void UseLanguageData(string language)
    {
        images.Use(language);
        texts.Use(language);
    }

    private async Task<IReadOnlyDictionary<string, string>> UiTextsAsync(string language)
    {
        if (!_loaded.TryGetValue(language, out var texts))
            texts = _loaded[language] = (await http.GetFromJsonAsync($"i18n/{language}.json?v={Version}", SiteJsonContext.Default.DictionaryStringString))!;
        return texts;
    }
}
