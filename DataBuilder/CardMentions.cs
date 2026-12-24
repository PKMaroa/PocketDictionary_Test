using System.Text.RegularExpressions;
using PocketCards.Models;

namespace DataBuilder;

/// <summary>
/// 효과가 이름으로 지목하는 카드("벤치에 라티오스가 있다면")와 기술("사이코키네시스를 가지고 있을 때만")을 찾아
/// 그 이름을 키워드로 만듭니다. 키워드는 지목하는 카드와, 지목된 카드나 그 기술을 가진 카드 양쪽에 붙습니다.
/// 이름은 카드 목록에서 가져오므로 새 팩이 나와도 규칙을 추가할 필요가 없습니다.
/// 키워드 ID는 카드라면 영문 이름, 기술이라면 "Psychic attack"처럼 뒤에 attack을 붙인 이름입니다.
/// </summary>
public sealed class CardMentions
{
    private const string Category = "특정 카드·기술";
    private readonly Dictionary<string, string[]> _byCard, _mentioned;

    /// <param name="koreanTexts">카드 ID별 한국어 이름과 글.</param>
    public CardMentions(IReadOnlyList<CardDto> cards, IReadOnlyDictionary<string, CardTextDto> koreanTexts)
    {
        // 키워드 ID -> 한국어 이름
        var cardNames = new Dictionary<string, string>();
        var attackNames = new Dictionary<string, string>();
        foreach (var card in cards)
        {
            var text = koreanTexts[card.Id];
            if (card.EnglishName is not null) cardNames.TryAdd(KeywordBuilder.Normalize(card.EnglishName), text.Name);
            for (var i = 0; i < (card.Attacks?.Length ?? 0); i++)
                if (text.Attacks?.ElementAtOrDefault(i)?.Name is { } name) attackNames.TryAdd(AttackId(card.Attacks![i]), name);
        }

        // 자기 자신(this X), 제외 대상(not X, except any X), 카드 이름과 같은 기술(X attack)은 카드를 지목한 것이 아닙니다.
        var cardPattern = new Regex($@"(?<![\w'])(?<!\b(?:this|not|except any) )(?:{AnyOf(cardNames.Keys)})(?!\w| attack\b)");

        // "the X attack"이나 "used X"만 기술로 봅니다. 자기 기술을 가리키는 문구(this Pokémon's X attack)는 통째로 읽고 버립니다.
        var attackPattern = new Regex($@"(?<self>this Pokémon's )?(?<![\w'-])(?:(?<id>{AnyOf(attackNames.Keys)})\b|used (?<used>{AnyOf(attackNames.Keys.Select(WithoutSuffix))})\b)");

        _mentioned = cards.ToDictionary(c => c.Id, c => KeywordBuilder.Effects(c).SelectMany(t =>
            cardPattern.Matches(t).Select(m => m.Value)
                .Concat(attackPattern.Matches(t).Where(m => !m.Groups["self"].Success)
                    .Select(m => m.Groups["id"].Success ? m.Groups["id"].Value : m.Groups["used"].Value + AttackSuffix))).Distinct().ToArray());

        var targets = _mentioned.Values.SelectMany(n => n).ToHashSet();
        _byCard = cards.ToDictionary(c => c.Id, c => _mentioned[c.Id].Concat(OwnNames(c).Where(targets.Contains)).Distinct().ToArray());
        Keywords = targets.Select(n => new KeywordDto(n, Category, cardNames.GetValueOrDefault(n) ?? attackNames[n]))
            .OrderBy(k => k.Name, StringComparer.Ordinal).ToList();
    }

    public IReadOnlyList<KeywordDto> Keywords { get; }

    public string[] Find(CardDto card) => _byCard[card.Id];

    /// <summary>이 카드의 효과가 지목하는 이름만. 없으면 null입니다.</summary>
    public string[]? MentionedBy(CardDto card) => _mentioned[card.Id] is { Length: > 0 } names ? names : null;

    private const string AttackSuffix = " attack";

    private static string AttackId(AttackDto attack) => KeywordBuilder.Normalize(attack.Name) + AttackSuffix;

    private static string WithoutSuffix(string attackId) => attackId[..^AttackSuffix.Length];

    private static IEnumerable<string> OwnNames(CardDto card)
    {
        var attacks = (card.Attacks ?? []).Select(AttackId);
        return card.EnglishName is null ? attacks : attacks.Prepend(KeywordBuilder.Normalize(card.EnglishName));
    }

    // "Pikachu ex"가 "Pikachu"로 잡히지 않도록 긴 이름부터 찾습니다.
    private static string AnyOf(IEnumerable<string> names) =>
        string.Join('|', names.OrderByDescending(n => n.Length).Select(Regex.Escape));
}
