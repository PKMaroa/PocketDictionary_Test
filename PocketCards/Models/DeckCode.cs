namespace PocketCards.Models;

/// <summary>
/// 게임의 덱 2차원 코드(QR)에 담기는 문자열. 아래 바이너리를 Base64로 바꾼 것입니다. 숫자는 빅엔디언입니다.
/// <code>
/// u8   트레이너스 장수
/// u24  트레이너스 카드 ID + 10,000,000   (장수만큼, 같은 카드 2장이면 두 번)
/// u8   포켓몬 장수
/// u24  포켓몬 카드 ID                    (장수만큼)
/// u8   에너지 종류 수
/// u8   에너지 코드                       (종류 수만큼)
/// </code>
/// 카드 ID는 "PK_022330"의 숫자 부분(22330)입니다. 일러스트와 레어도, 덱 이름은 들어가지 않습니다.
/// </summary>
public static class DeckCode
{
    public const int TrainerOffset = 10_000_000;
    public const int MaxEnergyTypes = 3;

    /// <summary>
    /// 에너지 코드. 물(3), 초(5), 악(7)은 실제 게임 코드로 확인했고, 나머지는 같은 순서로 정한 것입니다.
    /// </summary>
    public static readonly IReadOnlyList<(string Element, byte Code)> EnergyCodes =
    [
        ("grass", 1), ("fire", 2), ("water", 3), ("lightning", 4),
        ("psychic", 5), ("fighting", 6), ("darkness", 7), ("metal", 8),
    ];

    public static bool IsTrainer(CardDto info) => info.Id.StartsWith("TR_", StringComparison.Ordinal);

    /// <summary>"PK_022330" → 22330</summary>
    public static int GameId(CardDto info) => int.Parse(info.Id.AsSpan(3));

    /// <summary>덱을 게임 코드 문자열로 만듭니다. 카드는 넘겨준 순서대로, 트레이너스와 포켓몬으로 나눠 담습니다.</summary>
    public static string Encode(IEnumerable<CardDto> cards, IEnumerable<string> energies)
    {
        var list = cards.ToList();
        var trainers = list.Where(IsTrainer).ToList();
        var pokemon = list.Where(c => !IsTrainer(c)).ToList();
        var energyCodes = EnergyCodes.Where(e => energies.Contains(e.Element)).Select(e => e.Code).ToList();

        var bytes = new List<byte> { checked((byte)trainers.Count) };
        foreach (var card in trainers) AddU24(GameId(card) + TrainerOffset);
        bytes.Add(checked((byte)pokemon.Count));
        foreach (var card in pokemon) AddU24(GameId(card));
        bytes.Add(checked((byte)energyCodes.Count));
        bytes.AddRange(energyCodes);
        return Convert.ToBase64String(bytes.ToArray());

        void AddU24(int value)
        {
            if (value is < 0 or > 0xFFFFFF) throw new ArgumentOutOfRangeException(nameof(cards), $"3바이트에 담을 수 없는 카드 ID입니다: {value}");
            bytes.Add((byte)(value >> 16));
            bytes.Add((byte)(value >> 8));
            bytes.Add((byte)value);
        }
    }

    /// <param name="CardIds">"PK_022330" 같은 카드 ID. 같은 카드 2장이면 두 번 들어 있습니다.</param>
    /// <param name="UnknownEnergies"><see cref="EnergyCodes"/>에 없는 에너지 코드.</param>
    public sealed record Content(List<string> CardIds, List<string> Energies, List<byte> UnknownEnergies);

    /// <summary>게임 코드 문자열을 읽습니다. 형식이 틀리면 FormatException입니다.</summary>
    public static Content Decode(string text)
    {
        var bytes = Convert.FromBase64String(text.Trim());
        var position = 0;
        var cardIds = new List<string>();

        var trainerCount = ReadU8();
        for (var i = 0; i < trainerCount; i++) cardIds.Add($"TR_{ReadU24() - TrainerOffset:D6}");
        var pokemonCount = ReadU8();
        for (var i = 0; i < pokemonCount; i++) cardIds.Add($"PK_{ReadU24():D6}");
        var energyCount = ReadU8();
        var energies = new List<string>();
        var unknown = new List<byte>();
        for (var i = 0; i < energyCount; i++)
        {
            var code = ReadU8();
            if (EnergyCodes.FirstOrDefault(e => e.Code == code).Element is { } element) energies.Add(element);
            else unknown.Add(code);
        }
        if (position != bytes.Length) throw new FormatException("덱 코드 뒤에 남는 데이터가 있습니다.");
        return new Content(cardIds, energies, unknown);

        byte ReadU8() => position < bytes.Length ? bytes[position++] : throw new FormatException("덱 코드가 중간에 끝났습니다.");
        int ReadU24() => (ReadU8() << 16) | (ReadU8() << 8) | ReadU8();
    }
}
