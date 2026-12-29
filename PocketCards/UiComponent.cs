using Microsoft.AspNetCore.Components;
using PocketCards.Services;

namespace PocketCards;

/// <summary>모든 화면의 바탕(_Imports.razor). T로 화면 글을 번역하고, 언어가 바뀌면 다시 그려집니다.</summary>
public abstract class UiComponent : ComponentBase
{
    [CascadingParameter] public required UiText T { get; set; }
}
