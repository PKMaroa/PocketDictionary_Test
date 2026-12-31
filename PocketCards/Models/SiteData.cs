using System.Text.Json.Serialization;

namespace PocketCards.Models;

// DataBuilder가 만들고 사이트가 읽는 wwwroot/data의 JSON 형식입니다.

/// <summary>cards.json: 게임 규칙상 같은 카드 하나. Id는 "PK_000010"처럼 구분 + 카드 ID입니다.</summary>
public sealed record CardDto(
    string Id, string Name,
    // 아래는 ptcgp-data에 아직 없는 새 카드라면 모두 null입니다.
    string? EnglishName = null, string? Type = null, string[]? Elements = null, string? Stage = null,
    int? Hp = null, int? RetreatCost = null, string? Weakness = null, string? EvolvesFrom = null,
    EffectDto? Ability = null, AttackDto[]? Attacks = null, string? TrainerEffect = null,
    string[]? Keywords = null,
    // 효과가 이름으로 지목하는 카드("Charizard")와 기술("Psychic attack"). TCG는 「」로 지목한 한국어 카드 이름입니다.
    string[]? Mentions = null,
    // 아래는 TCG(data/tcg)에만 있습니다.
    // Kind: 종류 코드(CardGame.Types). 포켓몬 V·GX나 기본/특수 에너지처럼 Type만으로 나눌 수 없는 것을 적습니다.
    string? Kind = null, string? Resistance = null);

/// <summary>keywords.json: 카드 효과를 나눈 키워드. CardDto.Keywords에 Id가 들어갑니다.</summary>
public sealed record KeywordDto(string Id, string Category, string Name);

public sealed record EffectDto(string Name, string Effect);

public sealed record AttackDto(string Name, string[] Cost, string? Damage, string? Effect);

/// <summary>texts/{언어}.json: 카드 ID별로 그 언어의 이름과 글. 글을 구하지 못한 부분은 null입니다.</summary>
public sealed record CardTextDto(string Name, LocalTextDto? Ability = null, LocalTextDto[]? Attacks = null, string? TrainerEffect = null);

public sealed record LocalTextDto(string? Name, string? Effect);

/// <summary>prints.json: 세트에 수록된 카드 한 장. 같은 카드가 일러스트나 재수록에 따라 여러 번 나옵니다.</summary>
/// <param name="Reprint">하이클래스팩에 다시 실린, 예전 세트와 일러스트가 같은 카드면 true. 아니면 적지 않습니다.</param>
/// <param name="Key">주소에 쓰는 카드 ID. 없으면 "세트-번호"입니다. TCG는 번호가 겹치는 세트가 있어 공식 사이트의 카드 번호("BS2025014001")를 씁니다.</param>
/// <param name="Image">TCG 카드 이미지의 경로("MEGA/M2/M2_001"). CardImages가 공식 사이트 주소로 바꿉니다.</param>
/// <param name="Regulation">TCG 레귤레이션 마크("H").</param>
public sealed record PrintDto(string Set, int Number, string CardId, string Rarity, string[]? Packs, bool? Reprint = null,
    string? Key = null, string? Image = null, string? Regulation = null);

/// <summary>sets.json (pokemon-tcg-pocket-database 원본 형식)</summary>
public sealed record SetDto(string Code, string ReleaseDate, Dictionary<string, string> Name, string[]? Packs);

/// <summary>updates.json: 버전 하나의 업데이트 내역. 직접 적는 파일이며, 사이트와 산출물(DocGen)이 함께 씁니다.</summary>
public sealed record UpdateDto(string Version, string Date, UpdateSectionDto[] Sections);

public sealed record UpdateSectionDto(string Title, string[] Items);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(List<CardDto>))]
[JsonSerializable(typeof(List<PrintDto>))]
[JsonSerializable(typeof(List<UpdateDto>))]
[JsonSerializable(typeof(List<KeywordDto>))]
[JsonSerializable(typeof(Dictionary<string, CardTextDto>))]
[JsonSerializable(typeof(Dictionary<string, List<SetDto>>))]
[JsonSerializable(typeof(Dictionary<string, string>))] // images/ko_KR.json 등: "A1-1" -> 구글 드라이브 파일 ID, i18n/en_US.json 등: 한국어 글 -> 번역
public sealed partial class SiteJsonContext : JsonSerializerContext;
