using System.Net.Http.Json;
using PocketCards.Models;

namespace PocketCards.Services;

/// <summary>선택한 언어의 카드 이름, 기술, 효과. 그 언어의 글이 없으면 다른 언어로 대신하지 않고 null을 돌려줍니다.</summary>
public sealed class CardTexts(HttpClient http)
{
    private readonly Dictionary<string, Dictionary<string, CardTextDto>> _texts = [];
    private Dictionary<string, CardTextDto> _current = [];

    public async Task ChangeLanguageAsync(string language)
    {
        if (!_texts.TryGetValue(language, out var texts))
            texts = _texts[language] = (await http.GetFromJsonAsync($"data/texts/{language}.json", SiteJsonContext.Default.DictionaryStringCardTextDto))!;
        _current = texts;
    }

    public CardTextDto? Find(Card card) => _current.GetValueOrDefault(card.Info.Id);

    public string Name(Card card) => Find(card)?.Name ?? card.Name;
}
