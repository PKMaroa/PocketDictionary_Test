using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.JSInterop;
using PocketCards.Models;

namespace PocketCards.Services;

/// <summary>
/// 선택한 언어의 카드 이미지 주소를 만듭니다. 구글 드라이브 이미지가 기본이고,
/// 목록에 없는 카드나 드라이브 오류일 때만 GitHub의 영문 이미지를 씁니다.
/// </summary>
public sealed class CardImages(HttpClient http, IJSRuntime js)
{
    public const string DefaultLanguage = "ko_KR";
    private const string StorageKey = "card-language";
    private const string BackupRepo = "flibustier/pokemon-tcg-exchange";

    public static readonly IReadOnlyList<(string Code, string Name)> Languages =
    [
        ("ko_KR", "대한민국 (한국어)"), ("en_US", "미국 (English)"), ("ja_JP", "일본 (日本語)"),
        ("zh_TW", "대만 (繁體中文)"), ("fr_FR", "프랑스 (Français)"), ("de_DE", "독일 (Deutsch)"),
        ("es_ES", "스페인 (Español)"), ("it_IT", "이탈리아 (Italiano)"), ("pt_BR", "브라질 (Português)"),
    ];

    private readonly Dictionary<string, Dictionary<string, string>> _files = [];

    public string Language { get; private set; } = DefaultLanguage;

    /// <summary>드라이브 목록 없이 배포된 경우 false이고, 이때는 언어를 바꿀 수 없습니다.</summary>
    public bool CanChangeLanguage => _files.GetValueOrDefault(Language)?.Count > 0;

    /// <summary>지난번에 고른 언어를 불러옵니다. 처음이면 한국어입니다.</summary>
    public async Task InitializeAsync()
    {
        var saved = await js.InvokeAsync<string?>("pocketCards.load", StorageKey);
        var language = Languages.Any(l => l.Code == saved) ? saved! : DefaultLanguage;
        await LoadFilesAsync(language);
        Language = language;
    }

    /// <summary>언어를 바꾸지 않고 목록만 미리 받습니다.</summary>
    public Task LoadAsync(string language) => LoadFilesAsync(language);

    public async Task ChangeLanguageAsync(string language)
    {
        await LoadFilesAsync(language);
        Language = language;
        await js.InvokeVoidAsync("pocketCards.save", StorageKey, language);
    }

    public IReadOnlyList<string> Urls(Card card, bool large)
    {
        var urls = new List<string>();
        // "-rw"를 붙이면 원본 PNG 대신 더 작은 WebP로 받습니다.
        if (_files.GetValueOrDefault(Language)?.GetValueOrDefault(card.Id) is { } fileId)
            urls.Add($"https://lh3.googleusercontent.com/d/{fileId}=w{(large ? 600 : 320)}-rw");

        // jsDelivr는 이 저장소의 일부 파일에 403을 돌려주므로 GitHub 원본 주소도 둡니다.
        var file = $"public/images/thumbnails/{card.Set.Code}/{card.Number}.webp";
        urls.Add($"https://cdn.jsdelivr.net/gh/{BackupRepo}@main/{file}");
        urls.Add($"https://raw.githubusercontent.com/{BackupRepo}/main/{file}");
        return urls;
    }

    private async Task LoadFilesAsync(string language)
    {
        if (_files.ContainsKey(language)) return;
        try
        {
            _files[language] = (await http.GetFromJsonAsync($"data/images/{language}.json", SiteJsonContext.Default.DictionaryStringString))!;
        }
        catch (Exception ex) when (ex is HttpRequestException { StatusCode: HttpStatusCode.NotFound } or JsonException)
        {
            // 목록을 공개 저장소에 올리지 않은 경우입니다. 개발 서버는 없는 파일에 404 대신 index.html을 돌려줍니다.
            _files[language] = [];
        }
    }
}
