using System.Text.Json;
using System.Text.RegularExpressions;
using PocketCards.Models;

namespace DataBuilder;

/// <summary>
/// 카드에 효과 키워드를 붙입니다. card-keywords.json에 있는 카드는 그 값을 쓰고,
/// 그 뒤에 나온 새 카드는 build_card_keywords.py와 같은 방법으로 keywords.json의 규칙을 적용합니다.
/// </summary>
public sealed class KeywordBuilder
{
    private readonly KeywordRule[] _rules;
    private readonly Dictionary<string, string> _idByName;
    private readonly Dictionary<string, string[]> _known;
    private readonly (KeywordRule Rule, Regex Include, Regex? Exclude)[] _patterns;

    public KeywordBuilder(string folder)
    {
        _rules = Read<KeywordRule[]>("keywords.json");
        _idByName = _rules.ToDictionary(r => r.Name, r => r.Id);
        _known = Read<CardKeywordSource[]>("card-keywords.json").ToDictionary(c => c.CardId, c => c.Keywords);
        _patterns = _rules.Where(r => r.Pattern is not null)
            .Select(r => (r, new Regex(r.Pattern!), r.Exclude is null ? null : new Regex(r.Exclude))).ToArray();

        var ids = _rules.Select(r => r.Id).ToHashSet();
        var unknown = _known.Values.SelectMany(k => k).Where(k => !ids.Contains(k))
            .Concat(_rules.Where(r => r.Parent is not null && !_idByName.ContainsKey(r.Parent)).Select(r => r.Parent!)).Distinct().ToList();
        if (unknown.Count > 0) throw new InvalidDataException($"keywords.json에 없는 키워드가 있습니다: {string.Join(", ", unknown)}");

        T Read<T>(string file) => JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(folder, file)), Json.Read)!;
    }

    public IEnumerable<KeywordDto> Keywords => _rules.Select(r => new KeywordDto(r.Id, r.Category, r.Name));

    public bool IsKnown(CardDto card) => _known.ContainsKey(card.Id);

    public string[] Find(CardDto card) => _known.GetValueOrDefault(card.Id) ?? Classify(card);

    public string[] Classify(CardDto card)
    {
        var texts = Effects(card);

        var found = new HashSet<string>();
        foreach (var (rule, include, exclude) in _patterns)
        {
            if (!texts.Any(t => include.IsMatch(t) && exclude?.IsMatch(t) != true)) continue;
            found.Add(rule.Id);
            if (rule.Parent is not null) found.Add(_idByName[rule.Parent]);
        }
        return _rules.Select(r => r.Id).Where(found.Contains).ToArray();
    }

    /// <summary>영문 효과 글. 이어 붙이면 서로 다른 효과의 문구가 한 규칙에 걸릴 수 있어 따로 돌려줍니다.</summary>
    public static string[] Effects(CardDto card) =>
        (card.Attacks ?? []).Select(a => a.Effect).Append(card.Ability?.Effect).Append(card.TrainerEffect)
            .OfType<string>().Select(Normalize).ToArray();

    public static string Normalize(string text) => text.Replace('’', '\'').Replace('−', '-').Replace("Pokemon", "Pokémon");
}
