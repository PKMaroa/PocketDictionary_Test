using System.Globalization;

namespace PocketCards.Services;

/// <summary>
/// 화면 글의 번역. 한국어 원문을 그대로 키로 씁니다(예: T["필터 초기화"]). 번역은 wwwroot/i18n/{언어}.json에 있고, 없으면 한국어로 보여 줍니다.
/// 같은 원문을 다르게 번역해야 하면 "없음#약점"처럼 #와 구분을 붙입니다. 구분은 화면에 나오지 않습니다.
/// </summary>
public sealed class UiText
{
    public const string Korean = "ko_KR";

    private IReadOnlyDictionary<string, string> _texts = new Dictionary<string, string>();

    /// <summary>"ko_KR" 같은 언어 코드.</summary>
    public string Language { get; private set; } = Korean;

    public bool IsKorean => Language == Korean;

    public string this[string korean] => _texts.GetValueOrDefault(korean) ?? korean.Split('#')[0];

    /// <summary>{0}, {1} 자리에 값을 넣습니다. 번역에 "||"가 있으면 첫 값이 1일 때는 앞쪽, 아니면 뒤쪽 글을 씁니다("{0} card||{0} cards").</summary>
    public string this[string korean, params object[] values]
    {
        get
        {
            var forms = this[korean].Split("||");
            return string.Format(CultureInfo.InvariantCulture, values[0] is 1 ? forms[0] : forms[^1], values);
        }
    }

    public bool Has(string korean) => _texts.ContainsKey(korean);

    /// <summary>한국어 이름으로 된 선택지를 지금 언어로 바꿉니다.</summary>
    public IReadOnlyList<(string Code, string Name)> Options(IReadOnlyList<(string Code, string Name)> options) =>
        options.Select(o => (o.Code, this[o.Name])).ToArray();

    public void Use(string language, IReadOnlyDictionary<string, string> texts) => (Language, _texts) = (language, texts);
}
