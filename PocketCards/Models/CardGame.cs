namespace PocketCards.Models;

/// <summary>
/// 카드 사전이 다루는 게임. 포켓몬 카드 게임 Pocket과 포켓몬 카드 게임(TCG)은 같은 화면과 필터를 쓰고,
/// 데이터 위치, 종류·진화 단계·레어도 같은 선택지, 몇몇 필터의 사용 여부만 다릅니다.
/// 이름은 한국어이고 화면에는 UiText로 번역해 보여 줍니다.
/// </summary>
public sealed class CardGame
{
    /// <summary>주소에 쓰는 짧은 이름("pocket", "tcg").</summary>
    public required string Key { get; init; }

    /// <summary>카드 사전 페이지의 주소. 덱 빌드는 그 뒤에 "deck"을 붙입니다. Pocket은 예전 주소를 그대로 씁니다.</summary>
    public required string Path { get; init; }

    /// <summary>DataBuilder가 만든 JSON이 있는 곳.</summary>
    public required string DataPath { get; init; }

    /// <summary>탭 제목에 쓰는 이름.</summary>
    public required string Title { get; init; }

    /// <summary>타입·약점 필터의 선택지.</summary>
    public required IReadOnlyList<(string Code, string Name)> Elements { get; init; }

    /// <summary>기술 에너지 필터의 에너지 종류.</summary>
    public required IReadOnlyList<(string Code, string Name)> EnergyElements { get; init; }

    private readonly (string Code, string Name, string? Parent)[] _typeTree = [];
    private readonly (string Code, string Name, string? Parent)[] _rarityTree = [];

    /// <summary>종류 필터의 선택지. 묶음 바로 뒤에 그 안의 종류가 옵니다.</summary>
    public IReadOnlyList<(string Code, string Name)> Types { get; private init; } = [];

    /// <summary>레어도 필터의 선택지. 묶음 바로 뒤에 그 안의 레어도가 옵니다.</summary>
    public IReadOnlyList<(string Code, string Name)> Rarities { get; private init; } = [];

    public required (string Code, string Name, string? Parent)[] TypeTree
    {
        get => _typeTree;
        init { _typeTree = value; Types = value.Select(t => (t.Code, t.Name)).ToArray(); }
    }

    public required (string Code, string Name, string? Parent)[] RarityTree
    {
        get => _rarityTree;
        init { _rarityTree = value; Rarities = value.Select(r => (r.Code, r.Name)).ToArray(); }
    }

    public required IReadOnlyList<(string Code, string Name)> Stages { get; init; }

    /// <summary>카드 목록에 적는 레어도. Pocket은 ◇, ☆ 같은 기호이고 TCG는 카드에 적힌 글자("SAR")입니다.</summary>
    public required Func<string, string> RaritySymbol { get; init; }

    /// <summary>언어마다 카드 그림과 글이 따로 있는지. TCG는 한국판 카드만 있습니다.</summary>
    public bool UsesLanguageData { get; init; }

    /// <summary>"하이클래스팩 중복 카드 제외"를 쓸 수 있는지.</summary>
    public bool HasReprints { get; init; }

    /// <summary>레귤레이션 필터를 쓸 수 있는지.</summary>
    public bool HasRegulations { get; init; }

    /// <summary>세트의 출시일을 날짜까지 아는지. TCG는 공식 사이트에 날짜가 없어 연도만 보여 줍니다.</summary>
    public bool ExactReleaseDates { get; init; }

    /// <summary>sets.json의 묶음 이름이 시리즈인지. Pocket은 "A"처럼 한 글자만 시리즈입니다.</summary>
    public required Func<string, bool> IsSeries { get; init; }

    /// <summary>팩 필터에 보여 줄 시리즈 이름(한국어). {0}에는 시리즈 코드가 들어갑니다.</summary>
    public required string SeriesName { get; init; }

    /// <summary>시리즈 코드별 이름. 없으면 <see cref="SeriesName"/>에 코드를 넣습니다.</summary>
    public IReadOnlyDictionary<string, string> SeriesNames { get; init; } = new Dictionary<string, string>();

    /// <summary>팩 필터에서 새 시리즈와 세트를 위에 둘지. Pocket은 시리즈가 적어 오래된 것부터 둡니다.</summary>
    public bool NewestFirst { get; init; }

    public string? TypeParent(string code) => _typeTree.FirstOrDefault(t => t.Code == code).Parent;
    public string? RarityParent(string code) => _rarityTree.FirstOrDefault(r => r.Code == code).Parent;

    public string PagePath(string page = "") => string.Join('/', new[] { Path, page }.Where(p => p.Length > 0));

    public static readonly CardGame Pocket = new()
    {
        Key = "pocket",
        Path = "",
        DataPath = "data/",
        Title = "포켓 카드 사전",
        Elements = Labels.Elements.Where(e => e.Code != "fairy").ToArray(),
        EnergyElements = Labels.Elements.Where(e => e.Code is not ("dragon" or "fairy")).ToArray(),
        TypeTree = Labels.TypeTree,
        RarityTree = Labels.RarityTree,
        Stages = Labels.Stages,
        RaritySymbol = Labels.RaritySymbol,
        UsesLanguageData = true,
        HasReprints = true,
        ExactReleaseDates = true,
        IsSeries = key => key.Length == 1,
        SeriesName = "{0}시리즈",
    };

    public static readonly CardGame Tcg = new()
    {
        Key = "tcg",
        Path = "tcg",
        DataPath = "data/tcg/",
        Title = "TCG 카드 사전",
        Elements = Labels.Elements,
        EnergyElements = Labels.Elements.Where(e => e.Code != "dragon").ToArray(),
        TypeTree =
        [
            ("pokemons", "포켓몬", null),
            ("pokemon", "포켓몬(일반)", "pokemons"), ("ex", "포켓몬 ex", "pokemons"), ("v", "포켓몬 V·VMAX·VSTAR", "pokemons"),
            ("gx", "포켓몬 GX", "pokemons"), ("oldex", "포켓몬 EX", "pokemons"), ("radiant", "찬란한 포켓몬", "pokemons"), ("prism", "프리즘스타", "pokemons"),
            ("trainers", "트레이너스", null),
            ("supporter", "서포트", "trainers"), ("item", "아이템", "trainers"), ("tool", "포켓몬의 도구", "trainers"), ("stadium", "스타디움", "trainers"),
            ("energies", "에너지", null),
            ("basicenergy", "기본 에너지", "energies"), ("specialenergy", "특수 에너지", "energies"),
        ],
        RarityTree =
        [
            ("basic", "C·U·R", null),
            ("C", "C 커먼", "basic"), ("U", "U 언커먼", "basic"), ("R", "R 레어", "basic"), ("H", "H", "basic"), ("TR", "TR", "basic"),
            ("double", "RR·RRR", null),
            ("RR", "RR 더블 레어", "double"), ("RRR", "RRR 트리플 레어", "double"),
            ("art", "일러스트 레어", null),
            ("AR", "AR 아트 레어", "art"), ("SAR", "SAR 스페셜 아트 레어", "art"), ("CHR", "CHR 캐릭터 레어", "art"), ("CSR", "CSR 캐릭터 슈퍼 레어", "art"),
            ("high", "고레어", null),
            ("SR", "SR 슈퍼 레어", "high"), ("HR", "HR 하이퍼 레어", "high"), ("UR", "UR 울트라 레어", "high"), ("MUR", "MUR 메가 울트라 레어", "high"),
            ("MA", "MA 메가 어택 레어", "high"), ("BWR", "BWR 블랙 화이트 레어", "high"), ("S", "S 색이 다른 레어", "high"), ("SSR", "SSR 색이 다른 슈퍼 레어", "high"),
            ("special", "특수 레어", null),
            ("ACE", "ACE SPEC", "special"), ("PR", "PR 프리즘스타", "special"), ("K", "K 찬란한", "special"), ("A", "A 어메이징 레어", "special"),
            ("(빛)", "빛나는 포켓몬", "special"), ("P", "P 프로모", "special"),
            ("none", "레어도 없음", null),
        ],
        Stages =
        [
            ("basic", "기본"), ("1", "1진화"), ("2", "2진화"), ("vevolve", "V진화"), ("mega", "M진화"), ("break", "BREAK진화"),
            ("levelup", "레벨업"), ("restored", "복원"), ("vunion", "V-UNION"),
        ],
        RaritySymbol = rarity => rarity == "none" ? "" : rarity,
        HasRegulations = true,
        IsSeries = _ => true,
        SeriesName = "{0}",
        SeriesNames = new Dictionary<string, string>
        {
            ["MEGA"] = "MEGA", ["SV"] = "스칼렛&바이올렛", ["S"] = "소드&실드", ["SM"] = "썬&문", ["XY"] = "XY", ["BW"] = "BW", ["DP"] = "DP",
        },
        NewestFirst = true,
    };
}
