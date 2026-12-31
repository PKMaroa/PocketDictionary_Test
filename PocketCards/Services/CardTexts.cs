using System.Net.Http.Json;
using PocketCards.Models;

namespace PocketCards.Services;

/// <summary>선택한 언어의 카드 이름, 기술, 효과. 그 언어의 글이 없으면 다른 언어로 대신하지 않고 null을 돌려줍니다.</summary>
public sealed class CardTexts(HttpClient http)
{
    private readonly Dictionary<string, Dictionary<string, CardTextDto>> _texts = [];
    private Dictionary<string, CardTextDto> _current = [];

    public async Task LoadAsync(string language)
    {
        if (!_texts.ContainsKey(language))
            _texts[language] = (await http.GetFromJsonAsync($"data/texts/{language}.json", SiteJsonContext.Default.DictionaryStringCardTextDto))!;
    }

    /// <summary><see cref="LoadAsync"/>로 받아 둔 언어로 바꿉니다.</summary>
    public void Use(string language) => _current = _texts[language];

    /// <summary>TCG 카드는 한국판만 있어 언어별 글이 없으므로 null입니다. 이름은 한국어 이름을 씁니다.</summary>
    public CardTextDto? Find(Card card) => card.Game.UsesLanguageData ? _current.GetValueOrDefault(card.Info.Id) : null;

    public string Name(Card card) => Find(card)?.Name ?? card.Name;
}
