using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using PocketCards.Models;

namespace DataBuilder;

/// <summary>flibustier/pokemon-tcg-pocket-database의 cards.ko.json</summary>
public sealed record NameSource(string Set, int Number, string Name, string Rarity, string? Image, string[]? Packs);

/// <summary>Vociferix/ptcgp-data의 data/cards/*.json</summary>
public sealed record DetailSource(
    string Name,
    [property: JsonPropertyName("card_type")] string CardType,
    string[]? Element, string? Stage, int? Hp,
    [property: JsonPropertyName("retreat_cost")] int? RetreatCost,
    string? Weakness,
    [property: JsonPropertyName("evolves_from")] string? EvolvesFrom,
    EffectDto? Ability, AttackSource[]? Attacks,
    [property: JsonPropertyName("trainer_kind")] string? TrainerKind,
    [property: JsonPropertyName("trainer_effect")] string? TrainerEffect,
    VersionSource[] Versions);

public sealed record AttackSource(
    string Name, string[]? Cost, int? Damage,
    [property: JsonPropertyName("damage_suffix")] string? DamageSuffix,
    string? Effect);

public sealed record VersionSource(string Set, int Number);

/// <summary>PocketCards/json/image-map.json</summary>
public sealed record ImageMapSource(Dictionary<string, DriveFolderSource> DriveFolders, ImageSource[] Images);

public sealed record DriveFolderSource(Dictionary<string, string> Languages);

public sealed record ImageSource(string Set, int Number, string ImageKey, string DriveFile, string DriveFileId);

public static class Json
{
    public static readonly JsonSerializerOptions Read = new(JsonSerializerDefaults.Web);

    public static readonly JsonSerializerOptions Write = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, // 한글을 그대로 저장
    };
}

/// <summary>PocketCards/json/card-texts.{언어}.json: TCGdex에 없는 카드의 글</summary>
public sealed record SupplementSource(LocalTextDto? Ability, LocalTextDto[]? Attacks, string? TrainerEffect);

/// <summary>PocketCards/json/keywords.json. Pattern과 Exclude는 영어 효과 문구에 적용하는 정규식입니다.</summary>
public sealed record KeywordRule(string Id, string Category, string Name, string? Pattern, string? Exclude, string? Parent);

/// <summary>PocketCards/json/card-keywords.json</summary>
public sealed record CardKeywordSource(string CardId, string[] Keywords);
