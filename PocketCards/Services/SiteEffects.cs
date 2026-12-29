using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace PocketCards.Services;

/// <summary>이펙트 효과(레어도별 빛 효과, 메가진화 연출)를 켜고 끄는 설정. 브라우저에 저장하고, 처음에는 켜져 있습니다.</summary>
public sealed class SiteEffects
{
    private const string StorageKey = "card-effects";

    private readonly IJSRuntime _js;

    public SiteEffects(IJSRuntime js)
    {
        _js = js;
        Source = new(this, isFixed: false);
    }

    public bool On { get; private set; } = true;

    /// <summary>효과가 있는 컴포넌트가 받는 값. 설정을 바꾸면 그 컴포넌트가 다시 그려집니다.</summary>
    public CascadingValueSource<SiteEffects> Source { get; }

    public async Task InitializeAsync() => On = await _js.InvokeAsync<string?>("pocketCards.load", StorageKey) != "off";

    public async Task ChangeAsync(bool on)
    {
        On = on;
        await _js.InvokeVoidAsync("pocketCards.save", StorageKey, on ? "on" : "off");
        await Source.NotifyChangedAsync();
    }
}
