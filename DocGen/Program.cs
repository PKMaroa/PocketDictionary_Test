using System.Text.Json;
using ClosedXML.Excel;
using PocketCards.Models;

// 포켓 카드 사전 개발 산출물(엑셀 6종과 버전별 업데이트 내역) 생성기.
// 실행: dotnet run --project DocGen            (저장소의 산출물 폴더에 덮어씀)
//       dotnet run --project DocGen -- <폴더>  (다른 폴더에 만들기)
// 문서 내용은 이 파일에 직접 적혀 있습니다. 코드가 바뀌면 해당 표와 Today, Doc의 문서 버전·기준 코드, 개정 이력을 함께 고치세요.
// 버전별 업데이트 내역은 여기가 아니라 PocketCards/wwwroot/updates.json에 적습니다(사이트의 "업데이트 내역" 화면과 공용).
var outDir = args.Length > 0 ? args[0] : Path.Combine(FindRoot(), "산출물");
Directory.CreateDirectory(outDir);

const string Today = "2026-12-28";

static string FindRoot()
{
    for (var dir = new DirectoryInfo(Environment.CurrentDirectory); dir is not null; dir = dir.Parent)
        if (File.Exists(Path.Combine(dir.FullName, "PocketCards.sln"))) return dir.FullName;
    throw new InvalidOperationException("PocketCards.sln이 있는 폴더 안에서 실행해 주세요.");
}

// ───────────────────────── 1. 요구사항 정의서 ─────────────────────────
{
    var d = new Doc("요구사항 정의서", "REQ");
    d.Table("요구사항 목록", "요구사항 목록",
        ["요구사항 ID", "구분", "요구사항명", "상세 내용", "우선순위", "상태", "관련 화면", "관련 프로그램"],
        [11, 10, 24, 70, 9, 16, 14, 26],
        [
            ["REQ-001", "카드 검색", "카드 이름 검색", "한국어·영어 이름, 선택한 국가(언어)의 이름, 수록 번호(예: A1-1)의 일부로 검색한다. 띄어 쓴 단어는 모두 포함된 카드만 찾는다(AND).", "상", "완료(배포)", "SCR-001", "PG-SCR-001, CMP-011, MDL-002"],
            ["REQ-002", "카드 검색", "다중 필터", "키워드, 타입, 팩(시리즈>세트>팩 트리), 레어도, 종류, 진화 단계, HP 범위, 기술 데미지 범위, 후퇴 에너지, 특성, 기술 에너지(개수), 기술 에너지 필터를 제공한다. 같은 필터 안은 OR, 다른 필터끼리는 AND.", "상", "완료(배포)", "SCR-001", "CMP-011, MDL-002, MDL-009"],
            ["REQ-003", "카드 검색", "기술 데미지 필터 규칙", "데미지가 없는 기술은 0으로 본다. 기술이 여러 개인 카드는 최소값을 가장 약한 기술과, 최대값을 가장 강한 기술과 비교한다. 50+, 30× 같은 데미지는 앞의 숫자로 본다.", "상", "완료(배포)", "SCR-001", "MDL-001, MDL-002"],
            ["REQ-004", "카드 검색", "정렬", "최신순(기본), 오래된순, 이름순, HP 높은순·낮은순, 공격력 높은순·낮은순. 공격력은 카드에서 가장 센 기술의 데미지. HP·기술이 없는 카드는 항상 맨 뒤.", "중", "완료(배포)", "SCR-001, SCR-004", "MDL-002"],
            ["REQ-005", "카드 검색", "카드 상세 창", "카드를 누르면 상세 창에 기술, 특성, 키워드, 다른 일러스트, 이름이 같은 카드, 관련 카드(진화·효과 지목)를 보여 준다. ← → 키로 앞뒤 카드 이동.", "상", "완료(배포)", "SCR-002", "CMP-001, CMP-002, SVC-001"],
            ["REQ-006", "공통", "카드 국가(언어) 변경", "9개 국가(한국어, 영어, 일본어, 대만, 프랑스, 독일, 스페인, 이탈리아, 브라질)의 카드 이미지와 글로 바꿔 본다. 고른 국가는 브라우저에 저장한다.", "중", "완료(배포)", "공통 상단 바", "CMP-010, SVC-002, SVC-003"],
            ["REQ-007", "카드 검색", "검색 조건 주소 공유", "검색 조건과 열어 둔 카드를 주소(쿼리 문자열)에 담아 공유·새로고침·뒤로 가기가 되게 한다.", "중", "완료(배포)", "SCR-001", "PG-SCR-001, MDL-009"],
            ["REQ-008", "공통", "대체 카드 이미지", "카드 이미지를 불러오지 못하면 회색 대체 카드 그림과 카드 이름, 안내 문구를 보여 준다.", "중", "완료(배포)", "SCR-001, SCR-004", "CMP-009"],
            ["REQ-009", "카드 검색", "사용 방법 팝업(카드 검색)", "필터 사용법, 정렬, 상세 창, 공유 방법을 설명하는 팝업을 제공한다.", "하", "완료(배포)", "SCR-003", "CMP-013, CMP-015, CMP-016, CMP-014"],
            ["REQ-010", "공통", "상단 메뉴", "상단 바에서 '카드 검색', '덱 빌드', '업데이트 내역' 화면을 오갈 수 있다. 휴대폰에서는 메뉴가 둘째 줄에 놓인다.", "상", "완료(배포)", "공통 상단 바", "PG-LAY-001"],
            ["REQ-011", "덱 빌드", "덱 구성", "카드를 찾아 눌러 덱에 넣고, 덱의 카드를 눌러 뺀다. 덱은 최대 20장. 모두 빼기 제공.", "상", "완료(배포)", "SCR-004", "PG-SCR-002, MDL-005"],
            ["REQ-012", "덱 빌드", "같은 이름 카드 2장 제한", "이름이 같은 카드는 일러스트·팩·시리즈가 달라도 합쳐서 2장까지. 피카츄와 피카츄 ex처럼 이름이 다르면 다른 카드.", "상", "완료(배포)", "SCR-004", "MDL-005"],
            ["REQ-013", "덱 빌드", "덱 저장", "덱의 카드와 에너지를 브라우저(localStorage)에 자동 저장하고 다시 들어오면 불러온다. 목록에 없는 카드나 규칙에 어긋나는 카드는 불러올 때 뺀다.", "중", "완료(배포)", "SCR-004", "SVC-004, PG-SCR-002"],
            ["REQ-014", "덱 빌드", "덱 에너지 선택", "덱 에너지를 1~3종류 고른다(풀, 불꽃, 물, 번개, 초, 격투, 악, 강철).", "상", "완료(배포)", "SCR-004", "PG-SCR-002, MDL-006"],
            ["REQ-015", "덱 빌드", "덱 에너지 자동 추가", "포켓몬 카드를 넣을 때 그 타입의 에너지가 덱 에너지에 없으면 자동으로 추가한다. 무색·드래곤은 제외, 이미 3종류면 추가하지 않고 알린다. 카드를 빼도 에너지는 빼지 않는다.", "중", "완료(배포)", "SCR-004", "PG-SCR-002"],
            ["REQ-016", "덱 빌드", "덱 빌드 카드 찾기 필터·정렬", "카드 검색 화면의 검색창, 필터 12종, 정렬, 필터 초기화를 덱 빌드에도 모두 제공한다. 필터는 '필터' 버튼으로 펼친다.", "상", "완료(배포)", "SCR-004", "CMP-011, MDL-009"],
            ["REQ-017", "덱 빌드", "덱 2차원 코드(QR) 생성", "덱 조건(20장, 기본 포켓몬 1장 이상, 에너지 1~3종류)을 모두 만족할 때만 게임에서 읽을 수 있는 QR 코드를 만든다.", "상", "완료(배포)", "SCR-005", "MDL-006, SVC-005"],
            ["REQ-018", "덱 빌드", "QR 이미지 저장·복사", "QR 창에는 코드 문자를 보여 주지 않고, QR 이미지와 '이미지 저장', '이미지 복사(클립보드)'만 제공한다.", "중", "완료(배포)", "SCR-005", "PG-SCR-002, JS-001"],
            ["REQ-019", "덱 빌드", "사용 방법 팝업(덱 빌드)", "덱 규칙, 덱 에너지, 2차원 코드, 카드 찾기·필터 사용법을 설명하는 팝업을 제공한다.", "하", "완료(배포)", "SCR-006", "CMP-014, CMP-015, CMP-016"],
            ["REQ-020", "데이터", "카드 데이터 자동 갱신", "매일 한국 시간 05:00에 공개 카드 데이터를 받아 사이트용 JSON을 다시 만들고 배포한다. 검사에 실패하면 기존 파일을 유지한다.", "상", "완료(배포)", "-", "BAT-001~BAT-008, DEP-001"],
            ["REQ-021", "배포", "테스트 페이지 운영", "공개 테스트 저장소의 GitHub Pages에 테스트 사이트를 배포하고, 테스트 사이트에만 테스트 배너를 표시한다.", "중", "완료(배포)", "-", "DEP-001"],
            ["REQ-022", "배포", "정식 사이트 운영", "Cloudflare Pages(pocketdictionary.pages.dev)와 사용자 도메인(pocket-dictionary.com, www 포함)으로 정식 사이트를 운영한다. 본 저장소에서는 GitHub Pages 배포를 하지 않는다.", "상", "완료(배포)", "-", "DEP-001"],
            ["REQ-023", "보안", "비공개 자료 보호", "본 저장소는 비공개로 둔다. image-map.json(타인이 공유한 드라이브 파일 ID), 원본 마스터 데이터는 공개 저장소에 올리지 않는다. 배포 토큰은 GitHub Secrets에만 둔다.", "상", "완료", "-", ".gitignore, DEP-001"],
            ["REQ-024", "공통", "모바일 대응", "휴대폰 너비에서도 사용할 수 있게 필터 접기, 덱 영역 재배치, 상단 바 2줄 배치를 한다.", "중", "완료", "전체", "app.css"],
            ["REQ-025", "배포", "배포 후 새 화면 즉시 반영", "배포 뒤에도 브라우저가 예전 css·js를 계속 써서 화면이 깨지지 않게 한다. 배포 때 css·js 주소에 커밋 번호(?v=)를 붙이고, 사용자 도메인의 브라우저 캐시는 사이트가 보내는 캐시 헤더를 따르게 한다.", "상", "완료(배포)", "전체", "DEP-001, Cloudflare 설정"],
            ["REQ-026", "공통", "키워드 필터 팝업", "키워드를 팝업에서 검색·선택한다. 창을 닫을 때 한 번에 적용하고, 적용한 키워드를 필터의 키워드 버튼 바로 아래에 나열해 하나씩 뺄 수 있게 한다.", "상", "완료(배포)", "SCR-001, SCR-004, SCR-008", "CMP-017"],
            ["REQ-027", "공통", "필터 초기화", "검색어와 모든 필터를 한 번에 지우는 버튼을 필터 영역에 항상 보여 준다. 정렬은 유지한다.", "상", "완료(배포)", "SCR-001, SCR-004", "CMP-011"],
            ["REQ-028", "공통", "기술 에너지(개수) 필터", "기술 하나에 필요한 에너지의 전체 개수로 찾는다. 0~4개는 정확히 그 개수, '5개 이상'은 5개 이상 모두. 기술이 여러 개면 하나라도 맞으면 된다. 기술 에너지 필터와 함께 쓰면 한 기술이 둘 다 맞아야 한다.", "중", "완료(배포)", "SCR-001, SCR-004", "CMP-011, MDL-002, MDL-003"],
            ["REQ-029", "덱 빌드", "덱 일람", "덱 조건을 모두 채우면 덱의 카드 20장과 덱 에너지를 그림 한 장(PNG)으로 만들어 보여 주고, 이미지 복사·저장을 제공한다.", "상", "완료(배포)", "SCR-009", "CMP-018, CMP-019, JS-001"],
            ["REQ-030", "덱 빌드", "덱 빌드에서 카드 상세 보기", "카드 목록과 내 덱의 카드에 '상세' 버튼을 두어 카드 상세 창을 연다. 카드를 누르면 덱에 넣거나 빼는 동작은 그대로 둔다. 상세 창에서도 덱에 넣고 뺄 수 있다.", "상", "완료(배포)", "SCR-002, SCR-004", "CMP-001, PG-SCR-002"],
            ["REQ-031", "데이터", "기절·트래쉬·HP 키워드 구분", "'즉시 기절'은 효과로 기절시키는 카드만, 상대 배틀 포켓몬을 트래쉬하면 '필드 트래쉬'(K129), 남은 HP를 특정 수치로 만들면 'HP 조작'(K130)으로 나눈다.", "상", "완료(배포)", "SCR-008", "BAT-005"],
            ["REQ-032", "공통", "버전 관리와 업데이트 내역", "사이트 버전을 네 자리로 관리하고 바닥글에 표시한다. '업데이트 내역' 화면에 최신순으로 보여 주고, 버전별 문서를 산출물/업데이트내역에 만든다. 앞 세 자리의 기준은 미정.", "중", "완료(배포)", "SCR-010", "PG-SCR-003, PG-LAY-001"],
            ["REQ-033", "덱 빌드", "2차원 코드로 덱 불러오기", "덱 QR이 보이는 이미지를 고르거나 붙여 넣으면 카드와 덱 에너지를 읽어 미리 보여 주고, 확인하면 지금 덱을 바꾼다. 이미지는 브라우저 안에서만 읽는다. 카메라 스캔은 제외.", "상", "완료(배포)", "SCR-011", "CMP-020, MDL-006, JS-001"],
        ]);
    d.Note("요구사항 목록", "상태 기준: '완료(배포)' = 정식 사이트(pocket-dictionary.com)와 테스트 사이트에 반영됨. REQ-025까지는 2026-12-26(커밋 8e22fd6), REQ-026부터는 2026-12-28(사이트 버전 1.0.0.2, 커밋 6246bca)에 배포.");
    d.Save(Path.Combine(outDir, "01_요구사항정의서.xlsx"));
}

// ───────────────────────── 2. 프로그램 설계서 ─────────────────────────
{
    var d = new Doc("프로그램 설계서", "PGM");
    d.Table("시스템 구성", "시스템 구성",
        ["구분", "항목", "내용"],
        [16, 24, 90],
        [
            ["아키텍처", "형태", "서버 없는 정적 웹사이트. 브라우저에서 실행되는 Blazor WebAssembly 앱이 정적 JSON 데이터를 읽어 동작한다."],
            ["아키텍처", "데이터 생성", "DataBuilder(콘솔 앱)가 공개 저장소의 카드 데이터를 받아 PocketCards/wwwroot/data에 사이트용 JSON을 만든다."],
            ["개발 환경", "언어/런타임", ".NET 9, C# (Blazor WebAssembly, InvariantGlobalization)"],
            ["개발 환경", "솔루션", "PocketCards.sln — DataBuilder(콘솔), PocketCards(웹사이트), DocGen(산출물 생성). 데이터 형식(SiteData.cs)은 세 프로젝트가 링크로 공유한다."],
            ["개발 환경", "외부 패키지", "QRCoder 1.10.0 (덱 QR 코드 PNG 생성)"],
            ["개발 환경", "외부 스크립트", "jsQR 1.4.0 (QR 읽기, Apache-2.0). wwwroot/lib/jsqr에 두고 불러오기 창에서 이미지를 고를 때만 내려받음"],
            ["개발 환경", "JSON 직렬화", "System.Text.Json 소스 생성(SiteJsonContext), camelCase, null 값 생략"],
            ["운영 환경", "정식 사이트", "Cloudflare Pages 프로젝트 pocketdictionary — https://pocket-dictionary.com, https://www.pocket-dictionary.com, https://pocketdictionary.pages.dev"],
            ["운영 환경", "테스트 사이트", "GitHub Pages — https://pkmaroa.github.io/PocketDictionary_Test/ (테스트 배너 표시)"],
            ["운영 환경", "배포 자동화", "GitHub Actions(.github/workflows/deploy.yml): push, 매일 05:00(KST), 수동 실행 시 데이터 생성 → 게시 → css·js 주소에 커밋 번호 붙이기 → 배포"],
            ["운영 환경", "캐시 정책", "사이트는 Cache-Control: max-age=0, must-revalidate. 사용자 도메인은 Cloudflare 브라우저 캐시 TTL을 \"기존 헤더 준수\"로 설정. _framework 파일은 이름에 해시가 들어 있음"],
            ["저장소", "본 저장소", "PKMaroa/PocketDictionary_Project (비공개) → Cloudflare Pages 배포"],
            ["저장소", "테스트 저장소", "PKMaroa/PocketDictionary_Test (공개) → GitHub Pages 배포"],
            ["브라우저 저장", "localStorage", "card-language(카드 국가), deck(덱 카드), deck-energies(덱 에너지). 상세는 테이블 정의서 참조."],
        ]);

    d.Table("프로그램 목록", "프로그램 목록",
        ["프로그램 ID", "프로그램명", "유형", "파일 경로", "주요 기능", "관련 요구사항"],
        [12, 22, 12, 46, 62, 18],
        [
            ["PG-LAY-001", "공통 레이아웃", "Layout", "PocketCards/Layout/MainLayout.razor", "상단 바(사이트 이름, 주 메뉴 '카드 검색'/'덱 빌드'/'업데이트 내역', 화면별 오른쪽 영역 SectionOutlet), 본문, 바닥글(사이트 버전 표시)", "REQ-010, REQ-032"],
            ["PG-SCR-001", "카드 검색 화면", "Page", "PocketCards/Pages/Home.razor (@page \"/\")", "카드 데이터 로딩, 필터 패널, 검색 결과 목록(30장씩 더 보기), 정렬, 필터 초기화, 상세 창 열기, 주소(쿼리) 읽기/쓰기, 뒤로 가기 처리", "REQ-001~009"],
            ["PG-SCR-002", "덱 빌드 화면", "Page", "PocketCards/Pages/DeckBuilder.razor (@page \"/deck\")", "카드 찾기(필터·정렬), 덱 넣기/빼기/비우기, 덱 에너지 선택·자동 추가, 덱 조건 점검, QR 창(이미지 복사·저장), 덱 일람과 카드 상세 창 열기, 사용 방법, 덱 저장/불러오기", "REQ-011~019, REQ-029, REQ-030"],
            ["PG-SCR-003", "업데이트 내역 화면", "Page", "PocketCards/Pages/Updates.razor (@page \"/updates\")", "updates.json을 읽어 버전별 업데이트 내역을 최신순으로 표시", "REQ-032"],
            ["CMP-001", "카드 상세 창", "Component", "PocketCards/Components/CardDialog.razor", "카드 큰 이미지, 기술·특성·효과, 키워드, 다른 일러스트/같은 이름/관련 카드 목록, ← → 이동. Actions로 아래쪽에 버튼을 더 넣을 수 있음(덱 빌드의 넣기/빼기)", "REQ-005, REQ-030"],
            ["CMP-002", "카드 그림 목록", "Component", "PocketCards/Components/CardThumbs.razor", "상세 창에서 다른 카드로 이어지는 작은 그림 목록. 많으면 일부만 보이고 눌러서 펼침", "REQ-005"],
            ["CMP-003", "효과 글", "Component", "PocketCards/Components/EffectText.razor", "효과 글의 \"[R]\" 같은 에너지 표기를 아이콘으로 바꿔 표시", "REQ-005"],
            ["CMP-004", "타입 아이콘", "Component", "PocketCards/Components/ElementIcon.razor", "타입(에너지)별 원형 SVG 아이콘. 덱 일람 그림도 같은 모양(ShapeOf)을 씀", "REQ-002, REQ-029"],
            ["CMP-005", "기술 에너지 필터", "Component", "PocketCards/Components/EnergyCostFilter.razor", "에너지 종류·개수 조건을 만들어 필터로 묶는 창", "REQ-002"],
            ["CMP-006", "에너지 나열", "Component", "PocketCards/Components/EnergyParts.razor", "\"불꽃 2, 무색 1\"처럼 에너지 종류와 개수를 아이콘으로 나열", "REQ-002"],
            ["CMP-007", "다중 선택 필터", "Component", "PocketCards/Components/FilterMultiSelect.razor", "체크박스 목록 팝오버. 트리(Parent) 지원", "REQ-002"],
            ["CMP-008", "단일 선택", "Component", "PocketCards/Components/FilterSelect.razor", "select 상자(정렬 등)", "REQ-004"],
            ["CMP-009", "카드 이미지", "Component", "PocketCards/Components/CardImage.razor", "선택 국가의 드라이브 이미지 → 대체 소스 → 회색 대체 카드 순으로 표시", "REQ-008"],
            ["CMP-010", "국가 선택", "Component", "PocketCards/Components/LanguagePicker.razor", "상단 바의 카드 국가 select. 이미지 목록·글을 불러온 뒤 화면에 변경을 알림", "REQ-006"],
            ["CMP-011", "카드 필터 패널", "Component", "PocketCards/Components/CardFilterPanel.razor", "검색창 + 필터 초기화 + 필터 12종. 카드 검색과 덱 빌드가 공용. 글자 입력은 200ms 지연 후 반영. Collapsible이면 '필터' 버튼으로 펼침", "REQ-002, REQ-016"],
            ["CMP-012", "사용 방법 창 틀", "Component", "PocketCards/Components/HelpFrame.razor", "dialog 틀(제목, 닫기, 본문 ChildContent)", "REQ-009, REQ-019"],
            ["CMP-013", "사용 방법(카드 검색)", "Component", "PocketCards/Components/HelpDialog.razor", "카드 검색 화면 사용 방법 내용", "REQ-009"],
            ["CMP-014", "사용 방법(덱 빌드)", "Component", "PocketCards/Components/DeckHelpDialog.razor", "덱 빌드 화면 사용 방법 내용", "REQ-019"],
            ["CMP-015", "필터 설명", "Component", "PocketCards/Components/FilterHelp.razor", "필터 조합 규칙과 필터별 사용법(두 사용 방법 창 공용)", "REQ-009, REQ-019"],
            ["CMP-016", "정렬 설명", "Component", "PocketCards/Components/SortHelp.razor", "정렬 종류 설명(두 사용 방법 창 공용)", "REQ-004"],
            ["CMP-017", "키워드 필터", "Component", "PocketCards/Components/KeywordFilter.razor", "키워드 선택 창(검색, 분류별 체크박스, 선택한 키워드)과 적용한 키워드 목록. 창을 닫을 때 적용", "REQ-026"],
            ["CMP-018", "이미지 복사·저장 버튼", "Component", "PocketCards/Components/ImageActions.razor", "PNG를 클립보드에 복사하거나 파일로 저장(QR, 덱 일람 공용)", "REQ-018, REQ-029"],
            ["CMP-019", "덱 일람 창", "Component", "PocketCards/Components/DeckListDialog.razor", "덱의 카드와 에너지를 그림 한 장으로 만들어 표시. 창을 닫으면 그림을 메모리에서 지움", "REQ-029"],
            ["CMP-020", "덱 불러오기 창", "Component", "PocketCards/Components/DeckImportDialog.razor", "덱 QR 이미지를 골라 읽고 카드와 에너지를 미리 보여 준 뒤 내 덱에 적용", "REQ-033"],
            ["SVC-001", "카드 목록 서비스", "Service", "PocketCards/Services/CardCatalog.cs", "data/*.json 로딩, 수록 카드(Card) 구성, 세트·팩 이름 번역, 검색 필터 선택지(Options) 생성, 다른 일러스트/같은 이름/관련 카드 조회", "REQ-001~005"],
            ["SVC-002", "카드 이미지 서비스", "Service", "PocketCards/Services/CardImages.cs", "국가별 이미지 목록(images/{언어}.json) 로딩, 고른 국가 저장(localStorage card-language)", "REQ-006, REQ-008"],
            ["SVC-003", "카드 글 서비스", "Service", "PocketCards/Services/CardTexts.cs", "국가별 카드 이름·기술·효과(texts/{언어}.json). 그 언어 글이 없으면 null", "REQ-006"],
            ["SVC-004", "덱 저장소", "Service", "PocketCards/Services/DeckStorage.cs", "IDeckStorage 인터페이스와 localStorage 구현(LocalDeckStorage). 나중에 로그인 저장소로 바꿀 수 있게 분리", "REQ-013"],
            ["SVC-005", "QR 이미지", "Service", "PocketCards/Services/QrImages.cs", "문자열을 QR(버전 9, 오류 정정 H) PNG data: 주소로 생성", "REQ-017"],
            ["MDL-001", "수록 카드", "Model", "PocketCards/Models/Card.cs", "Card(수록 카드 한 장), CardSet, Pack. 종류(Kind), 데미지 범위(DamageRange), 데미지 숫자 해석(Damage)", "REQ-003"],
            ["MDL-002", "검색 조건", "Model", "PocketCards/Models/CardFilter.cs", "검색 조건 보관, 필터 적용(Apply), 정렬, 활성 필터 수, 정렬 선택지(SortOptions)", "REQ-001~004"],
            ["MDL-003", "기술 에너지 조건", "Model", "PocketCards/Models/EnergyCost.cs", "에너지 조건 문자열(예: fire2.colorless1) 해석·형식화·일치 판단. 기술에 필요한 에너지 전체 개수(Totals, Total)", "REQ-002, REQ-028"],
            ["MDL-004", "코드·표시 이름", "Model", "PocketCards/Models/Labels.cs", "타입·종류·진화 단계·레어도·특성 코드와 한국어 표시 이름", "REQ-002"],
            ["MDL-005", "덱", "Model", "PocketCards/Models/Deck.cs", "덱 규칙(20장, 같은 이름 2장), 넣기/빼기 결과(DeckAddResult), 기본 포켓몬 여부, 보여 줄 순서", "REQ-011, REQ-012"],
            ["MDL-006", "덱 코드", "Model", "PocketCards/Models/DeckCode.cs", "덱 ↔ 게임 덱 코드(Base64) 인코딩/디코딩, 에너지 코드표", "REQ-017"],
            ["MDL-007", "사이트 데이터 형식", "Model", "PocketCards/Models/SiteData.cs", "JSON DTO(CardDto, PrintDto, SetDto, KeywordDto, UpdateDto 등)와 SiteJsonContext. DataBuilder, DocGen과 공유", "REQ-020"],
            ["MDL-008", "필터 선택지", "Model", "PocketCards/Models/FilterOptions.cs", "팩 트리, 키워드(분류), 후퇴 에너지, HP·데미지 범위. 팩 펼치기/맨 위 값만 남기기", "REQ-002, REQ-016"],
            ["MDL-009", "(주소 처리)", "Logic", "PocketCards/Pages/Home.razor ReadUri/Navigate", "쿼리 문자열 ↔ CardFilter 변환. 인터페이스 정의서의 URL 파라미터 참조", "REQ-007"],
            ["JS-001", "브라우저 연동 스크립트", "JavaScript", "PocketCards/wwwroot/js/app.js", "window.pocketCards: dialog 열기/닫기, 스크롤, localStorage 읽기/쓰기, confirm, 덱 일람 그림 그리기, 이미지 클립보드 복사, QR 이미지 읽기. 콤보 목록 위치 맞춤", "REQ-005, REQ-013, REQ-018, REQ-029"],
            ["JS-002", "덱 QR 읽기", "JavaScript", "PocketCards/wwwroot/js/deck-qr.js", "이미지에서 덱 QR을 읽음(게임 화면의 점 모양 코드와 일반 QR). 불러오기 창에서 이미지를 고를 때만 내려받음", "REQ-033"],
            ["CFG-001", "앱 시작", "Config", "PocketCards/Program.cs", "루트 컴포넌트, HttpClient, 서비스 등록(CardCatalog, CardImages, CardTexts, IDeckStorage)", "-"],
            ["BAT-001", "데이터 생성 주 프로그램", "Batch", "DataBuilder/Program.cs", "원본 다운로드 → 병합(Merge) → 검사(Validate) → 글·키워드·지목 생성 → JSON 쓰기 → 결과 보고. 실패 시 기존 파일 유지, 종료 코드 1", "REQ-020"],
            ["BAT-002", "원본 형식", "Batch", "DataBuilder/Sources.cs", "원본 JSON 형식(NameSource, DetailSource, KeywordRule 등)과 직렬화 옵션", "REQ-020"],
            ["BAT-003", "다국어 글 생성", "Batch", "DataBuilder/CardTextBuilder.cs", "TCGdex 카드 파일에서 국가별 글을 만들고, 없는 카드는 card-texts.{언어}.json으로 보충", "REQ-006"],
            ["BAT-004", "TS 리터럴 해석기", "Batch", "DataBuilder/TsLiteral.cs", "TCGdex TypeScript 카드 파일의 객체 리터럴만 읽는 작은 해석기", "REQ-006"],
            ["BAT-005", "키워드 분류", "Batch", "DataBuilder/KeywordBuilder.cs", "keywords.json 규칙(정규식)과 card-keywords.json 저장 결과로 카드 키워드를 붙임", "REQ-002"],
            ["BAT-006", "카드·기술 지목", "Batch", "DataBuilder/CardMentions.cs", "효과가 이름으로 지목하는 카드·기술을 찾아 '특정 카드·기술' 키워드와 Mentions를 만듦", "REQ-002, REQ-005"],
            ["BAT-007", "드라이브 이미지 목록", "Batch", "DataBuilder/DriveImages.cs", "image-map.json으로 국가별 '세트-번호 → 드라이브 파일 ID' 표 생성(파일이 없으면 생략)", "REQ-006"],
            ["BAT-008", "실행 옵션", "Batch", "dotnet run --project DataBuilder [-- --images]", "--images: 한국어 외 국가의 드라이브 이미지 목록도 새로 만듦", "REQ-006"],
            ["DEP-001", "배포 워크플로", "CI/CD", ".github/workflows/deploy.yml", "cloudflare 작업(본 저장소에서만) / github-pages 작업(본 저장소 외에서만: base href 변경, 테스트 배너, 404.html). 두 작업 모두 css·js 주소에 커밋 번호(?v=)를 붙임", "REQ-020~022, REQ-025"],
            ["DOC-001", "산출물 생성", "Tool", "DocGen/Program.cs", "산출물 엑셀 6종과 버전별 업데이트 내역 생성. updates.json과 프로젝트의 버전이 다르면 중단", "REQ-032"],
        ]);

    d.Table("프로그램 상세", "주요 처리 로직",
        ["프로그램 ID", "처리명", "입력", "처리 내용", "출력", "예외·비고"],
        [12, 22, 24, 72, 24, 34],
        [
            ["SVC-001", "카드 데이터 로딩 (LoadAsync)", "data/cards.json, prints.json, sets.json, keywords.json", "1) 4개 파일을 동시에 받는다.\n2) 영문→한국어 이름표로 팩 이름을 번역한다.\n3) 한 글자 키(A, B, C)를 시리즈로 보고, 시리즈에 속하지 않은 세트는 출시일 당시 시리즈에 넣는다.\n4) prints 한 건마다 Card(Id=세트-번호)를 만들고 CardDto를 연결한다.\n5) 세트 목록에 없는 세트의 카드도 임시 세트로 보여 준다.\n6) 필터 선택지(FilterOptions)를 만든다.", "Cards, Sets, Keywords, Options", "이미 로딩했으면 다시 받지 않음. 실패하면 화면에 '다시 시도' 표시"],
            ["MDL-002", "필터 적용 (Apply)", "CardFilter, 카드 목록, 국가별 이름 함수", "1) 기본 조건(검색어, 팩, 레어도)을 거른다.\n2) 상세 조건이 쓰이면 상세 정보가 없는 카드 수를 센다(안내 문구용).\n3) 종류, 타입, 진화 단계, 키워드, HP, 데미지, 후퇴, 특성, 기술 에너지(개수)와 기술 에너지 조건을 AND로 적용한다(각 필터 안은 OR). 두 기술 에너지 조건은 한 기술이 모두 맞아야 한다.\n4) 정렬한다.", "결과 카드 목록, 상세 정보 없는 카드 수", "HP·후퇴·특성·데미지 조건을 쓰면 트레이너스는 제외됨"],
            ["MDL-001", "데미지 범위 (DamageRange)", "카드의 기술 목록", "기술마다 데미지 문자열 앞의 숫자를 읽는다(없으면 0). 그중 최소값과 최대값을 구해 캐시한다.", "(Min, Max) 또는 null", "기술이 없는 카드는 null"],
            ["MDL-002", "정렬", "Sort 코드", "(빈 값)=최신순(출시일 내림차순), old=오래된순, name=선택 국가 이름순, hp/hplow=HP 높은/낮은순, dmg/dmglow=가장 센 기술 데미지 높은/낮은순. 같은 값이면 최신 세트 → 번호 순.", "정렬된 목록", "HP·기술이 없는 카드는 맨 뒤. HP·공격력 정렬은 상세 정보가 있는 카드만"],
            ["MDL-005", "덱에 넣기 (Add)", "Card", "1) 덱이 20장이면 Full.\n2) 한국어 카드 이름(NameKey)이 같은 카드가 이미 2장이면 TooManyCopies.\n3) 아니면 넣고 Ok.", "DeckAddResult", "피카츄와 피카츄 ex는 이름이 달라 별개"],
            ["PG-SCR-002", "덱 에너지 자동 추가 (AddEnergiesOf)", "넣은 Card", "종류가 pokemon이면 카드의 타입마다: 이미 있거나 에너지 코드표에 없는 타입(무색·드래곤)은 건너뛰고, 3종류 미만이면 추가, 3종류면 '더하지 못함' 목록에 넣는다. 결과를 상태 문구에 덧붙인다.", "상태 문구", "카드를 빼도 에너지는 빼지 않음"],
            ["PG-SCR-002", "덱 조건 점검 (IsDeckComplete)", "덱, 덱 에너지", "카드 20장 AND 기본 포켓몬 1장 이상 AND 에너지 1~3종류", "true/false", "false면 '2차원 코드 만들기' 버튼과 '덱 일람' 버튼 비활성"],
            ["MDL-006", "덱 코드 인코딩 (Encode)", "카드 목록(보여 줄 순서), 에너지", "트레이너스와 포켓몬으로 나눠 [트레이너스 수(1B), 각 ID+10,000,000(3B)], [포켓몬 수(1B), 각 ID(3B)], [에너지 수(1B), 각 에너지 코드(1B)]를 빅 엔디언으로 이어 Base64로 만든다.", "Base64 문자열", "에너지는 코드표 순서. 형식은 인터페이스 정의서 참조"],
            ["SVC-005", "QR 생성 (DeckCodePng)", "덱 코드 문자열", "QRCoder로 버전 9, 오류 정정 H, 모듈당 8px PNG를 만든다.", "data:image/png;base64,…", "게임 카메라 인식 확인됨(사용자 확인)"],
            ["JS-001", "이미지 복사 (copyImage)", "data: 또는 blob: 주소", "fetch로 Blob을 만들어 ClipboardItem('image/png')으로 navigator.clipboard.write 한다. Safari를 위해 Blob을 Promise로 넘긴다.", "성공 여부(bool)", "지원하지 않는 브라우저·비보안(http) 주소는 false → '복사하지 못했습니다'"],
            ["JS-001", "덱 일람 그리기 (deckImage)", "카드 이름, 카드별 이미지 주소 목록, 에너지, 에너지 모양", "1) 카드 이미지를 CORS로 받는다. 실패하거나 10초 안에 오지 않으면 다음 주소로 넘어간다. 같은 카드는 한 번만 받는다.\n2) 캔버스에 제목, 에너지, 카드 5열을 그린다.\n3) PNG로 바꿔 blob: 주소를 만든다.", "{ url, missing }", "못 받은 카드는 이름으로 대신하고 장수를 안내"],
            ["JS-001", "QR 이미지 읽기 (watchQr)", "불러오기 창, 결과를 받을 컴포넌트", "1) 파일 선택과 붙여넣기에서 이미지를 받는다.\n2) jsQR과 deck-qr.js를 처음 한 번만 내려받는다.\n3) deck-qr.js의 readDeckQr로 QR을 읽는다.\n4) 결과를 OnQrRead로 알린다. 그사이 다른 이미지를 골랐거나 창을 닫았으면 버린다.", "ok / none / image / failed와 문자열", "이미지를 외부로 보내지 않음"],
            ["JS-002", "점 모양 QR 읽기 (readDeckQr)", "이미지", "크기를 바꿔 가며(긴 쪽 1400, 900, 2200, 600px) 둘레에 흰 여백을 두고 다음을 시도한다.\n1) 주변 평균보다 어두운 곳을 가려낸다.\n2) 세 모서리 사각형(1:1:3:1:1)으로 코드 위치와 칸 크기를 구한다.\n3) 칸마다 가운데 다섯 곳을 보고 점이 있는지 정한다.\n4) 네모 칸 QR로 다시 그려 jsQR로 해석한다.\n5) 실패하면 원본 이미지를 jsQR로 바로 읽는다.", "QR 문자열 또는 null", "게임 화면의 코드는 점 모양이라 jsQR만으로 읽지 못함"],
            ["CMP-020", "덱 코드 해석 (Parse)", "QR 문자열", "DeckCode.Decode로 카드 ID와 에너지를 얻는다. 카드 ID마다 처음 나온 일러스트를 골라 덱 규칙(20장, 같은 이름 2장)대로 넣는다. 목록에 없거나 규칙에 맞지 않는 카드 수와 모르는 에너지 코드는 따로 알린다.", "ImportedDeck 또는 null", "형식이 다르거나 아는 카드가 없으면 덱 코드가 아니라고 안내"],
            ["PG-SCR-002", "덱 불러오기 (LoadDeckAsync)", "localStorage deck, deck-energies", "저장된 카드 ID마다 목록에 있으면 규칙대로 넣는다. 에너지는 코드표에 있는 것만 3개까지. 빠진 것이 있으면 정리된 덱을 다시 저장한다.", "덱, 덱 에너지", "저장소를 막은 브라우저는 빈 덱"],
            ["PG-SCR-001", "주소 읽기 (ReadUri) / 쓰기 (Navigate)", "쿼리 문자열 / CardFilter", "읽기: 쿼리 값을 CardFilter로 바꾸고 팩은 하위 값까지 펼친다. 쓰기: 조건이 바뀌면 replace로, 카드를 열면 push로 주소를 바꾼다. 팩은 맨 위 값만 적는다.", "CardFilter / 주소", "직접 바꾼 주소는 다시 읽지 않음(입력 중 검색어 보호). 다른 페이지로 갈 때도 무시"],
            ["CMP-011", "입력 지연 반영", "검색어, HP·데미지 입력", "입력할 때마다 200ms 타이머를 새로 시작하고, 멈추면 Changed를 한 번 부른다. 조건 객체가 통째로 바뀌면(초기화·뒤로 가기) 기다리던 타이머를 취소한다.", "Changed 콜백", "-"],
            ["BAT-001", "데이터 병합 (Merge)", "cards.ko.json, ptcgp-data 카드 파일", "이미지 이름에서 카드 ID(PK_/TR_ + 6자리)를 뽑아 수록 카드(PrintDto)를 만들고, 세트-번호로 상세 정보를 찾아 CardDto를 만든다. 프로모 표기(P-A=PROMO-A)와 SP1 뮤 번호 차이를 맞춘다.", "cards, prints", "카드 ID를 못 찾으면 중단"],
            ["BAT-001", "데이터 검사 (Validate)", "cards, prints, sets, 이전 prints.json", "빈 값, 세트-번호 중복, 출시일 형식, 상세 정보 없는 카드 20% 초과, 이전보다 카드 수 2% 넘게 감소 여부를 검사한다.", "통과/예외", "실패 시 기존 파일을 건드리지 않고 종료 코드 1"],
        ]);
    d.Save(Path.Combine(outDir, "02_프로그램설계서.xlsx"));
}

// ───────────────────────── 3. 화면 정의서 ─────────────────────────
{
    var d = new Doc("화면 정의서", "SCR");
    d.Table("화면 목록", "화면 목록",
        ["화면 ID", "화면명", "유형", "주소 / 호출 위치", "설명", "프로그램 ID"],
        [10, 26, 10, 30, 62, 16],
        [
            ["COM-001", "공통 상단 바", "공통", "모든 화면", "사이트 이름(누르면 카드 검색), 주 메뉴(카드 검색/덱 빌드/업데이트 내역, 현재 화면 강조), 카드 국가 선택", "PG-LAY-001, CMP-010"],
            ["SCR-001", "카드 검색", "화면", "/ (쿼리 문자열로 조건 전달)", "왼쪽 필터 영역 + 오른쪽 카드 목록. 휴대폰에서는 필터가 위에 접혀 있음", "PG-SCR-001"],
            ["SCR-002", "카드 상세 창", "팝업", "SCR-001에서 카드 클릭 (?card=세트-번호), SCR-004의 '상세' 버튼", "카드 이미지와 상세 정보, 관련 카드 목록", "CMP-001"],
            ["SCR-003", "사용 방법(카드 검색)", "팝업", "SCR-001의 ? 버튼", "카드 검색 사용 방법", "CMP-013"],
            ["SCR-004", "덱 빌드", "화면", "/deck", "왼쪽 카드 찾기 + 오른쪽 내 덱(20칸), 덱 에너지, 덱 조건, 덱 일람·2차원 코드 버튼. 휴대폰에서는 덱이 위, 카드 찾기가 아래", "PG-SCR-002"],
            ["SCR-005", "덱 2차원 코드", "팝업", "SCR-004의 '2차원 코드 만들기'", "QR 이미지, 이미지 복사, 이미지 저장, 닫기", "PG-SCR-002"],
            ["SCR-006", "사용 방법(덱 빌드)", "팝업", "SCR-004 내 덱 제목 옆 ? 버튼", "덱 빌드 사용 방법", "CMP-014"],
            ["SCR-007", "기술 에너지 조건 창", "팝업", "필터의 '조건 추가'", "에너지 종류·개수를 정해 필터 조건을 만듦", "CMP-005"],
            ["SCR-008", "키워드 필터 창", "팝업", "필터의 '키워드 선택'", "키워드 검색, 분류별 체크박스, 선택한 키워드, 모두 해제, 적용하고 닫기", "CMP-017"],
            ["SCR-009", "덱 일람", "팝업", "SCR-004의 '덱 일람'", "덱 카드 20장과 에너지를 담은 그림, 이미지 복사, 이미지 저장, 닫기", "CMP-019"],
            ["SCR-010", "업데이트 내역", "화면", "/updates", "버전, 날짜, 분류별 내용을 최신순으로 표시. 가장 위 버전에 '최신' 표시", "PG-SCR-003"],
            ["SCR-011", "2차원 코드로 불러오기", "팝업", "SCR-004의 '2차원 코드로 불러오기'", "이미지 고르기(붙여넣기 가능), 찾은 카드와 에너지 미리 보기, 빠지는 카드·덱 교체 안내, 내 덱에 적용, 닫기", "CMP-020"],
        ]);

    string[] H = ["화면 ID", "영역", "항목명", "유형", "필수", "동작 / 설명", "비고"];
    double[] W = [10, 16, 22, 14, 7, 70, 30];
    d.Table("SCR-001 카드 검색", "SCR-001 카드 검색 — 화면 항목", H, W,
        [
            ["SCR-001", "필터 영역", "카드 이름 검색", "검색 입력", "N", "입력 후 200ms 멈추면 목록 갱신. 한/영/선택 국가 이름, 수록 번호. 띄어쓰기는 AND", "주소 q"],
            ["SCR-001", "필터 영역", "필터 버튼", "버튼", "-", "휴대폰 너비(≤900px)에서만 보임. 누르면 필터 펼침/접기. 고른 필터 수 배지", ""],
            ["SCR-001", "필터 영역", "필터 초기화", "버튼", "-", "항상 보임(지울 조건이 없으면 비활성). 검색어와 모든 필터를 지우고 정렬은 유지", ""],
            ["SCR-001", "필터 영역", "키워드", "버튼 → 팝업", "N", "효과 키워드 250개(규칙 130 + 특정 카드·기술 120). SCR-008에서 고르고, 적용한 키워드를 버튼 바로 아래에 나열. ×로 하나씩 빼기, 선택 해제 링크", "주소 keyword"],
            ["SCR-001", "필터 영역", "타입", "다중 선택(아이콘)", "N", "풀~무색 10종", "주소 element"],
            ["SCR-001", "필터 영역", "팩", "다중 선택(트리)", "N", "시리즈 > 세트 > 팩. 상위 선택 시 하위 모두 선택. 프로모는 시리즈 맨 아래", "주소 pack(맨 위 값만)"],
            ["SCR-001", "필터 영역", "레어도", "다중 선택", "N", "◇ ~ ♛, 특별 카드", "주소 rarity"],
            ["SCR-001", "필터 영역", "종류", "다중 선택", "N", "포켓몬(일반), 포켓몬 ex, 서포트, 아이템, 포켓몬의 도구, 스타디움, 화석", "주소 type"],
            ["SCR-001", "필터 영역", "진화 단계", "다중 선택", "N", "기본, 1진화, 2진화", "주소 stage"],
            ["SCR-001", "필터 영역", "HP", "숫자 범위", "N", "최소~최대(10 단위). 자리표시자에 데이터 최소·최대값. 최소>최대면 경고", "주소 hpmin, hpmax"],
            ["SCR-001", "필터 영역", "기술 데미지", "숫자 범위", "N", "최소는 가장 약한 기술, 최대는 가장 센 기술과 비교. 데미지 없음=0", "주소 dmgmin, dmgmax"],
            ["SCR-001", "필터 영역", "후퇴 에너지", "다중 선택", "N", "0개~n개", "주소 retreat"],
            ["SCR-001", "필터 영역", "특성", "다중 선택", "N", "있음/없음", "주소 ability"],
            ["SCR-001", "필터 영역", "기술 에너지(개수)", "다중 선택", "N", "0개, 1개, 2개, 3개, 4개, 5개 이상", "주소 costtotal"],
            ["SCR-001", "필터 영역", "기술 에너지", "버튼 → 팝업", "N", "SCR-007에서 조건을 만들고 칩으로 표시. 선택 해제 링크", "주소 cost"],
            ["SCR-001", "결과 영역", "결과 장수", "텍스트", "-", "조건에 맞는 수록 카드 수", ""],
                        ["SCR-001", "결과 영역", "정렬", "select", "-", "최신순/오래된순/이름순/HP 높은순/HP 낮은순/공격력 높은순/공격력 낮은순", "주소 sort"],
            ["SCR-001", "결과 영역", "사용 방법(?)", "원형 버튼", "-", "SCR-003 열기", ""],
            ["SCR-001", "결과 영역", "상세 정보 없음 안내", "텍스트", "-", "상세 조건 사용 시 상세 정보가 아직 없는 새 카드 수를 안내", ""],
            ["SCR-001", "결과 영역", "카드 목록", "그리드(타일)", "-", "카드 이미지, 세트 이름, 레어도 기호. 누르면 SCR-002", ""],
            ["SCR-001", "결과 영역", "더 보기", "버튼", "-", "30장씩 추가 표시, 남은 장수 표시", ""],
        ]);
    d.Table("SCR-002 카드 상세", "SCR-002 카드 상세 창 — 화면 항목", H, W,
        [
            ["SCR-002", "왼쪽", "카드 이미지", "이미지", "-", "선택 국가 이미지(실패 시 대체 이미지)", ""],
            ["SCR-002", "오른쪽", "카드 이름·종류·HP·타입", "텍스트", "-", "선택 국가 글. 그 국가 글이 없으면 표시하지 않음", ""],
            ["SCR-002", "오른쪽", "특성 / 기술 / 효과", "텍스트", "-", "기술 에너지 아이콘, 데미지, 효과 글(에너지 표기는 아이콘)", ""],
            ["SCR-002", "오른쪽", "키워드", "칩", "-", "카드에 붙은 키워드", ""],
            ["SCR-002", "아래", "다른 일러스트 / 이름이 같은 카드 / 관련 카드", "그림 목록", "-", "누르면 그 카드로 이동. 많으면 펼치기", ""],
            ["SCR-002", "버튼", "이전 / 다음 / 닫기", "버튼·키", "-", "← → 키로 결과 목록의 앞뒤 카드. 바깥 클릭·Esc로 닫기", ""],
        ]);
    d.Table("SCR-004 덱 빌드", "SCR-004 덱 빌드 — 화면 항목", H, W,
        [
            ["SCR-004", "카드 찾기", "검색창 / 필터 버튼", "검색 입력·버튼", "N", "SCR-001과 같은 검색창, 필터 초기화, 필터 12종. 필터는 화면 너비와 관계없이 '필터' 버튼으로 펼치며 여러 열로 배치", "CMP-011(Collapsible)"],
            ["SCR-004", "카드 찾기", "결과 장수 / 정렬", "텍스트·select", "-", "SCR-001과 동일한 정렬 7종", "주소에는 저장하지 않음"],
            ["SCR-004", "카드 찾기", "카드 목록", "그리드(타일)", "-", "누르면 덱에 1장 넣기. 덱에 든 카드는 'n / 2' 배지. 더 넣을 수 없는 카드는 흐리게", ""],
            ["SCR-004", "카드 찾기 / 내 덱", "상세", "버튼", "-", "카드 그림 오른쪽 아래. SCR-002를 열고, 그 창에서 덱에 넣기·빼기 가능", ""],
            ["SCR-004", "카드 찾기", "더 보기", "버튼", "-", "30장씩 추가", ""],
            ["SCR-004", "내 덱", "제목 / 장수 / 사용 방법(?)", "텍스트·버튼", "-", "'n / 20', 20장이면 초록색. ?는 SCR-006", ""],
            ["SCR-004", "내 덱", "상태 문구", "텍스트", "-", "넣기/빼기 결과, 오류(가득 참, 같은 이름 2장), 에너지 자동 추가 결과", "오류는 빨간색"],
            ["SCR-004", "내 덱", "덱 칸(20칸)", "그리드", "-", "포켓몬 → ex → 트레이너스, 이름순. 누르면 1장 빼기. 빈 칸은 점선", ""],
            ["SCR-004", "내 덱", "모두 빼기", "링크 버튼", "-", "확인 창 후 덱 비우기", ""],
            ["SCR-004", "덱 에너지", "에너지 칩(8종)", "토글 버튼", "Y", "1~3종류 선택. 3종류면 나머지 비활성. 포켓몬을 넣으면 타입 에너지 자동 켜짐", ""],
            ["SCR-004", "덱 에너지", "덱 조건 목록", "체크 목록", "-", "카드 20장 / 기본 포켓몬 1장 이상 / 덱 에너지 1~3종류. 만족 시 ✓", ""],
            ["SCR-004", "덱 에너지", "덱 일람", "버튼", "-", "조건을 모두 만족할 때만 활성. SCR-009 열기", ""],
            ["SCR-004", "덱 에너지", "2차원 코드 만들기", "버튼", "-", "조건을 모두 만족할 때만 활성. SCR-005 열기", ""],
            ["SCR-004", "덱 에너지", "2차원 코드로 불러오기", "버튼", "-", "덱 일람·2차원 코드 만들기 아래 줄. 덱 조건과 관계없이 항상 활성. SCR-011 열기", ""],
            ["SCR-004", "내 덱", "규칙 안내", "목록", "-", "20장, 같은 이름 2장, 이름이 다르면 다른 카드, 에너지 자동 추가, 브라우저 저장", ""],
        ]);
    d.Table("SCR-005 2차원 코드", "SCR-005 덱 2차원 코드 — 화면 항목", H, W,
        [
            ["SCR-005", "본문", "QR 이미지", "이미지(300px)", "-", "게임 덱 코드를 담은 QR(버전 9, 오류 정정 H). 코드 문자는 표시하지 않음", "REQ-018"],
            ["SCR-005", "본문", "안내 문구", "텍스트", "-", "게임 덱 화면에서 읽기, 일러스트·레어도는 담기지 않음", ""],
            ["SCR-005", "버튼", "이미지 복사", "버튼", "-", "QR PNG를 클립보드에 복사. 결과에 따라 '복사했습니다' / '복사하지 못했습니다'", "JS copyImage"],
            ["SCR-005", "버튼", "이미지 저장", "다운로드 링크", "-", "deck-qr.png로 저장", ""],
            ["SCR-005", "버튼", "닫기", "버튼", "-", "창 닫기(바깥 클릭·Esc 포함)", ""],
        ]);
    d.Table("반응형 기준", "반응형(화면 너비) 기준",
        ["구분", "너비", "적용 내용"],
        [16, 16, 90],
        [
            ["넓은 화면", "901px 이상", "카드 검색: 왼쪽 필터 고정 + 오른쪽 목록. 덱 빌드: 왼쪽 카드 찾기 + 오른쪽 덱 패널 고정(sticky)"],
            ["좁은 화면", "900px 이하", "카드 검색: 필터가 목록 위로, '필터' 버튼으로 펼침. 덱 빌드: 덱 패널이 위(5열 칸), 카드 찾기가 아래. 입력란 글자 16px(iOS 확대 방지)"],
            ["휴대폰", "640px 이하", "상단 바 2줄(사이트 이름·국가 / 주 메뉴), 카드 목록 2열, 상세 창은 아래에서 올라오는 시트"],
        ]);
    d.Save(Path.Combine(outDir, "03_화면정의서.xlsx"));
}

// ───────────────────────── 4. 테이블 정의서 ─────────────────────────
{
    var d = new Doc("테이블 정의서", "TBL");
    d.Note(null, "이 시스템은 데이터베이스를 쓰지 않습니다. DataBuilder가 만드는 정적 JSON 파일과 브라우저 localStorage를 '테이블'로 보고 정의합니다.");
    d.Table("테이블 목록", "테이블(데이터 파일) 목록",
        ["테이블 ID", "테이블명", "물리 위치", "생성 주체", "사용처", "건수(" + Today + ")", "공개 여부", "설명"],
        [10, 18, 40, 18, 22, 14, 12, 50],
        [
            ["TB-001", "카드", "PocketCards/wwwroot/data/cards.json", "DataBuilder", "CardCatalog", "2,573", "공개", "게임 규칙상 같은 카드 하나(일러스트와 무관한 정보)"],
            ["TB-002", "수록 카드", "PocketCards/wwwroot/data/prints.json", "DataBuilder", "CardCatalog", "4,723", "공개", "세트에 수록된 카드 한 장. 같은 카드가 일러스트·재수록으로 여러 번"],
            ["TB-003", "세트", "PocketCards/wwwroot/data/sets.json", "DataBuilder(원본 그대로)", "CardCatalog", "28 (A 12, B 12, C 3, Special 1)", "공개", "시리즈별 세트 목록(원본 pokemon-tcg-pocket-database 형식)"],
            ["TB-004", "키워드", "PocketCards/wwwroot/data/keywords.json", "DataBuilder", "CardCatalog", "250", "공개", "카드 효과 키워드(규칙 130 + 특정 카드·기술 120)"],
            ["TB-005", "국가별 카드 글", "PocketCards/wwwroot/data/texts/{언어}.json", "DataBuilder", "CardTexts", "9개 파일", "공개", "카드 ID → 그 언어의 이름, 특성, 기술, 효과"],
            ["TB-006", "국가별 이미지 목록", "PocketCards/wwwroot/data/images/{언어}.json", "DataBuilder", "CardImages", "9개 파일", "배포 사이트에 포함", "'세트-번호' → 구글 드라이브 파일 ID"],
            ["TB-007", "업데이트 내역", "PocketCards/wwwroot/updates.json", "수작업", "Updates, DocGen", "2", "공개", "버전별 업데이트 내역. [{ version, date(yyyy-MM-dd), sections: [{ title, items[] }] }]"],
            ["TB-101", "키워드 규칙(원본)", "PocketCards/json/keywords.json", "수작업", "DataBuilder", "130", "비공개 저장소", "영어 효과 문구 정규식 규칙"],
            ["TB-102", "카드 키워드(원본)", "PocketCards/json/card-keywords.json", "수작업/도구", "DataBuilder", "2,573", "비공개 저장소", "카드별로 확정한 키워드"],
            ["TB-103", "보충 카드 글(원본)", "PocketCards/json/card-texts.ko_KR.json", "수작업", "DataBuilder", "-", "비공개 저장소", "TCGdex에 없는 카드의 한국어 글"],
            ["TB-104", "이미지 맵(원본)", "PocketCards/json/image-map.json", "외부 제공", "DataBuilder", "4,723", "공개 금지(.gitignore)", "드라이브 폴더와 이미지 파일 ID. 타인이 공유한 폴더라 공개 저장소에 올리지 않음"],
            ["TB-201", "카드 국가 설정", "localStorage: card-language", "사이트", "CardImages", "1", "사용자 브라우저", "고른 카드 국가 코드"],
            ["TB-202", "덱 카드", "localStorage: deck", "사이트", "LocalDeckStorage", "0~20", "사용자 브라우저", "덱의 수록 카드 ID를 쉼표로 이은 문자열"],
            ["TB-203", "덱 에너지", "localStorage: deck-energies", "사이트", "LocalDeckStorage", "0~3", "사용자 브라우저", "덱 에너지 코드를 쉼표로 이은 문자열"],
        ]);

    string[] H = ["No", "컬럼명(JSON)", "논리명", "데이터 형식", "필수", "키", "설명", "예시"];
    double[] W = [5, 18, 18, 14, 6, 6, 62, 26];
    d.Table("TB-001 카드", "TB-001 카드 (cards.json) — 배열의 원소: CardDto", H, W,
        [
            ["1", "id", "카드 ID", "string", "Y", "PK", "구분(PK=포켓몬, TR=트레이너스) + '_' + 6자리 게임 카드 ID", "PK_000010"],
            ["2", "name", "한국어 이름", "string", "Y", "", "한국어 카드 이름. 덱의 '같은 이름' 판단 기준", "피카츄 ex"],
            ["3", "englishName", "영어 이름", "string", "N", "", "상세 정보가 없는 새 카드는 null(아래 항목 모두 동일)", "Pikachu ex"],
            ["4", "type", "종류", "string", "N", "", "pokemon / supporter / item / tool / stadium / fossil (코드 정의 참조)", "pokemon"],
            ["5", "elements", "타입", "string[]", "N", "", "포켓몬 타입. 둘인 카드도 있음", "[\"lightning\"]"],
            ["6", "stage", "진화 단계", "string", "N", "", "basic / 1 / 2", "basic"],
            ["7", "hp", "HP", "int", "N", "", "포켓몬 HP", "120"],
            ["8", "retreatCost", "후퇴 에너지", "int", "N", "", "후퇴에 필요한 에너지 수", "1"],
            ["9", "weakness", "약점", "string", "N", "", "약점 타입 코드", "fighting"],
            ["10", "evolvesFrom", "진화 전", "string", "N", "", "진화 전 포켓몬의 한국어 이름", "피츄"],
            ["11", "ability", "특성", "object(EffectDto)", "N", "", "{ name, effect } 영어 원문", ""],
            ["12", "attacks", "기술", "object[](AttackDto)", "N", "", "{ name, cost[], damage, effect }. damage는 '50+', '30x' 같은 문자열, 데미지 없으면 null", ""],
            ["13", "trainerEffect", "트레이너스 효과", "string", "N", "", "트레이너스 카드 효과(영어 원문)", ""],
            ["14", "keywords", "키워드", "string[]", "N", "FK", "TB-004 keywords.id 목록", "[\"bench-damage\"]"],
            ["15", "mentions", "지목 대상", "string[]", "N", "", "효과가 이름으로 지목하는 카드(영어 이름)와 기술('… attack')", "[\"Charizard\"]"],
        ]);
    d.Table("TB-002 수록 카드", "TB-002 수록 카드 (prints.json) — 배열의 원소: PrintDto", H, W,
        [
            ["1", "set", "세트 코드", "string", "Y", "PK1", "TB-003 세트 코드", "A1"],
            ["2", "number", "수록 번호", "int", "Y", "PK2", "세트 안의 번호. 사이트의 수록 카드 ID = '{set}-{number}'", "36"],
            ["3", "cardId", "카드 ID", "string", "Y", "FK", "TB-001 id", "PK_000010"],
            ["4", "rarity", "레어도", "string", "Y", "", "C, U, R, RR, AR, SR, SAR, IM, S, SSR, UR, AN (코드 정의 참조)", "RR"],
            ["5", "packs", "팩", "string[]", "N", "", "수록된 팩 ID(영어). 세트에 팩이 하나면 생략될 수 있음", "[\"Pikachu\"]"],
        ]);
    d.Table("TB-003 세트", "TB-003 세트 (sets.json) — { 시리즈 키: SetDto[] }", H, W,
        [
            ["1", "(객체 키)", "시리즈", "string", "Y", "", "한 글자(A, B, C)면 시리즈. 그 외(Special 등)는 출시일 당시 시리즈에 넣음", "A"],
            ["2", "code", "세트 코드", "string", "Y", "PK", "세트 코드. 프로모는 'PROMO-' 접두", "A1"],
            ["3", "releaseDate", "출시일", "string(날짜)", "Y", "", "yyyy-MM-dd. DataBuilder가 형식 검사", "2024-10-30"],
            ["4", "name", "세트 이름", "object", "Y", "", "{ 언어: 이름 }. ko 없으면 en 사용", "{\"ko\":\"최강의 유전자\"}"],
            ["5", "packs", "팩 목록", "string[]", "N", "", "세트 안의 팩 ID", "[\"Charizard\",\"Mewtwo\",\"Pikachu\"]"],
        ]);
    d.Table("TB-004 키워드", "TB-004 키워드 (keywords.json) — 배열의 원소: KeywordDto", H, W,
        [
            ["1", "id", "키워드 ID", "string", "Y", "PK", "TB-001 keywords에서 참조", ""],
            ["2", "category", "분류", "string", "Y", "", "필터 목록의 분류 제목(14개 분류 + 특정 카드·기술)", ""],
            ["3", "name", "이름", "string", "Y", "", "화면에 보이는 한국어 이름", "벤치 공격"],
        ]);
    d.Table("TB-005 카드 글", "TB-005 국가별 카드 글 (texts/{언어}.json) — { 카드 ID: CardTextDto }", H, W,
        [
            ["1", "(객체 키)", "카드 ID", "string", "Y", "PK/FK", "TB-001 id", "PK_000010"],
            ["2", "name", "이름", "string", "Y", "", "그 언어의 카드 이름", ""],
            ["3", "ability", "특성", "object(LocalTextDto)", "N", "", "{ name, effect }. 구하지 못한 부분은 null", ""],
            ["4", "attacks", "기술", "object[](LocalTextDto)", "N", "", "TB-001 attacks와 같은 순서", ""],
            ["5", "trainerEffect", "트레이너스 효과", "string", "N", "", "", ""],
        ]);
    d.Table("TB-006 이미지 목록", "TB-006 국가별 이미지 목록 (images/{언어}.json) — { 수록 카드 ID: 드라이브 파일 ID }", H, W,
        [
            ["1", "(객체 키)", "수록 카드 ID", "string", "Y", "PK", "'{set}-{number}'", "A1-36"],
            ["2", "(값)", "드라이브 파일 ID", "string", "Y", "", "구글 드라이브 이미지 파일 ID", "(생략)"],
        ]);
    d.Table("TB-2xx localStorage", "TB-201~203 브라우저 저장소 (localStorage)",
        ["테이블 ID", "키", "값 형식", "설명", "예시", "비고"],
        [10, 18, 24, 50, 30, 36],
        [
            ["TB-201", "card-language", "string", "카드 국가 코드. 목록에 없는 값이면 ko_KR", "ja_JP", "CardImages.StorageKey"],
            ["TB-202", "deck", "string (쉼표 구분)", "덱의 수록 카드 ID(세트-번호) 목록. 같은 카드 2장이면 두 번 들어감", "A1-94,A1-94,A1-96", "불러올 때 없는 카드·규칙 위반 카드는 제외 후 다시 저장"],
            ["TB-203", "deck-energies", "string (쉼표 구분)", "덱 에너지 코드 목록(최대 3)", "darkness", "코드표에 없는 값은 제외"],
        ]);

    d.Table("코드 정의", "공통 코드 정의",
        ["코드 그룹", "코드", "코드명(화면 표시)", "설명"],
        [18, 14, 24, 60],
        Codes());
    d.Save(Path.Combine(outDir, "04_테이블정의서.xlsx"));

    static IEnumerable<string[]> Codes()
    {
        foreach (var (c, n) in new[] { ("grass", "풀"), ("fire", "불꽃"), ("water", "물"), ("lightning", "번개"), ("psychic", "초"), ("fighting", "격투"), ("darkness", "악"), ("metal", "강철"), ("dragon", "드래곤"), ("colorless", "무색") })
            yield return ["타입(element)", c, n, c is "dragon" or "colorless" ? "덱 에너지로 고를 수 없음" : ""];
        foreach (var (c, n, e) in new[] { ("pokemon", "포켓몬(일반)", "데이터의 type 값. 화면 '종류' 필터에서는 ex를 따로 나눔"), ("ex", "포켓몬 ex", "데이터에는 없음. 이름이 ' ex'로 끝나면 ex로 분류(Card.Kind)"), ("supporter", "서포트", ""), ("item", "아이템", ""), ("tool", "포켓몬의 도구", ""), ("stadium", "스타디움", ""), ("fossil", "화석", "효과가 'Play this card as if it were…'인 아이템") })
            yield return ["종류(type)", c, n, e];
        foreach (var (c, n) in new[] { ("basic", "기본"), ("1", "1진화"), ("2", "2진화") })
            yield return ["진화 단계(stage)", c, n, ""];
        foreach (var (c, n) in new[] { ("C", "◇"), ("U", "◇◇"), ("R", "◇◇◇"), ("RR", "◇◇◇◇"), ("AR", "☆ 아트 레어"), ("SR", "☆☆ 슈퍼 레어"), ("SAR", "☆☆ 스페셜 아트"), ("IM", "☆☆☆ 이머시브"), ("S", "✸ 색이 다른"), ("SSR", "✸✸ 색이 다른"), ("UR", "♛ 크라운"), ("AN", "특별 카드") })
            yield return ["레어도(rarity)", c, n, ""];
        yield return ["특성(ability)", "yes", "있음", "필터 값"];
        yield return ["특성(ability)", "no", "없음", "필터 값"];
        foreach (var (c, n) in new[] { ("", "최신순"), ("old", "오래된순"), ("name", "이름순"), ("hp", "HP 높은순"), ("hplow", "HP 낮은순"), ("dmg", "공격력 높은순"), ("dmglow", "공격력 낮은순") })
            yield return ["정렬(sort)", c == "" ? "(빈 값)" : c, n, c == "hp" ? "예전 주소와 호환을 위해 코드 유지" : ""];
        foreach (var (c, n) in new[] { ("ko_KR", "대한민국 (한국어)"), ("en_US", "미국 (English)"), ("ja_JP", "일본 (日本語)"), ("zh_TW", "대만 (繁體中文)"), ("fr_FR", "프랑스 (Français)"), ("de_DE", "독일 (Deutsch)"), ("es_ES", "스페인 (Español)"), ("it_IT", "이탈리아 (Italiano)"), ("pt_BR", "브라질 (Português)") })
            yield return ["카드 국가(language)", c, n, c == "ko_KR" ? "기본값" : ""];
        foreach (var (c, n, v) in new[] { ("1", "grass", "추정"), ("2", "fire", "추정"), ("3", "water", "확인됨(게임 화면 샘플)"), ("4", "lightning", "추정"), ("5", "psychic", "확인됨(인계 예시)"), ("6", "fighting", "추정"), ("7", "darkness", "확인됨(사용자 샘플)"), ("8", "metal", "추정") })
            yield return ["덱 코드 에너지", c, n, v];
    }
}

// ───────────────────────── 5. 인터페이스 정의서 ─────────────────────────
{
    var d = new Doc("인터페이스 정의서", "IF");
    d.Table("인터페이스 목록", "인터페이스 목록",
        ["IF ID", "인터페이스명", "유형", "송신", "수신", "방식 / 주기", "설명"],
        [9, 26, 14, 22, 22, 24, 60],
        [
            ["IF-001", "카드 이름·수록 정보", "외부 수신", "flibustier/pokemon-tcg-pocket-database", "DataBuilder", "HTTPS GET / 매일 05:00", "dist/cards.ko.json, dist/sets.json"],
            ["IF-002", "카드 상세 정보", "외부 수신", "Vociferix/ptcgp-data", "DataBuilder", "HTTPS GET(tar.gz) / 매일 05:00", "master 브랜치 압축 파일의 data/cards/*.json"],
            ["IF-003", "다국어 카드 글", "외부 수신", "TCGdex 카드 파일(TypeScript)", "DataBuilder", "HTTPS GET / 매일 05:00", "TsLiteral로 객체 리터럴만 해석"],
            ["IF-004", "카드 이미지", "외부 수신", "구글 드라이브(공유 폴더)", "사이트(브라우저)", "이미지 요청 / 화면 표시 시", "images/{언어}.json의 파일 ID로 이미지 주소 구성. 요청에 출처(Referer)를 넣지 않음"],
            ["IF-005", "사이트 데이터", "내부", "정적 호스팅", "사이트(CardCatalog 등)", "HTTP GET / 최초 접속", "data/*.json (테이블 정의서 TB-001~006)"],
            ["IF-006", "브라우저 연동", "내부(JS)", "Blazor(C#)", "window.pocketCards", "JS interop / 수시", "dialog, 스크롤, localStorage, confirm, 이미지 복사"],
            ["IF-007", "덱 코드(QR)", "외부 송수신", "사이트", "게임 앱", "QR 이미지", "게임 덱 코드 문자열(Base64)을 QR로 전달. 게임이 만든 QR 이미지를 읽어 덱으로 불러오기도 함"],
            ["IF-008", "주소(URL) 파라미터", "내부", "주소창/공유 링크", "카드 검색 화면", "쿼리 문자열", "검색 조건과 열어 둔 카드"],
            ["IF-009", "배포", "외부 송신", "GitHub Actions", "Cloudflare Pages / GitHub Pages", "push, 매일 05:00, 수동", "wrangler@4 pages deploy / actions/deploy-pages"],
        ]);
    d.Table("IF-006 JS 함수", "IF-006 브라우저 연동 함수 (window.pocketCards, wwwroot/js/app.js)",
        ["함수", "인자", "반환", "설명", "호출 위치"],
        [18, 26, 12, 60, 30],
        [
            ["showDialog", "dialog 요소", "-", "열려 있지 않으면 showModal(). 마우스를 쓰는 기기에서는 data-focus 입력란에 초점", "CardDialog, HelpFrame, DeckBuilder(QR), KeywordFilter, EnergyCostFilter, DeckListDialog"],
            ["closeDialog", "dialog 요소", "-", "close()", "같은 곳"],
            ["scrollToTop", "요소", "-", "요소 스크롤을 맨 위로", "CardDialog"],
            ["showResultsTop", "-", "-", "넓은 화면(≥901px)에서만 창을 맨 위로 스크롤", "Home(조건 변경 시)"],
            ["load", "key", "string|null", "localStorage 읽기. 막힌 브라우저면 null", "CardImages, LocalDeckStorage"],
            ["save", "key, value", "-", "localStorage 쓰기. 실패는 무시", "CardImages, LocalDeckStorage"],
            ["confirm", "message", "bool", "window.confirm", "DeckBuilder(모두 빼기)"],
            ["deckImage", "names, sources, energies, shapes", "{ url, missing }", "덱 일람 PNG를 그려 blob: 주소와 못 받은 카드 수를 반환", "DeckListDialog"],
            ["copyImage", "PNG의 data: 또는 blob: 주소", "bool", "PNG를 클립보드에 이미지로 복사. 미지원·거부 시 false", "ImageActions(QR, 덱 일람)"],
            ["watchQr", "dialog, DotNet 참조", "-", "창이 열린 동안 고르거나 붙여 넣은 이미지의 QR을 읽어 OnQrReading, OnQrRead(status, text)로 알림", "DeckImportDialog"],
        ]);
    d.Table("IF-007 덱 코드 형식", "IF-007 게임 덱 코드 형식 (바이너리, 빅 엔디언 → Base64)",
        ["순서", "필드", "크기", "반복", "설명", "예시"],
        [7, 24, 10, 14, 60, 30],
        [
            ["1", "트레이너스 수", "1 byte", "-", "덱의 트레이너스 장수(같은 카드 2장이면 2)", "13"],
            ["2", "트레이너스 ID", "3 byte", "트레이너스 수만큼", "카드 ID 숫자 + 10,000,000 (TR_000123 → 10000123)", ""],
            ["3", "포켓몬 수", "1 byte", "-", "덱의 포켓몬 장수", "7"],
            ["4", "포켓몬 ID", "3 byte", "포켓몬 수만큼", "카드 ID 숫자 (PK_022330 → 22330)", ""],
            ["5", "에너지 수", "1 byte", "-", "덱 에너지 종류 수(1~3)", "1"],
            ["6", "에너지 코드", "1 byte", "에너지 수만큼", "테이블 정의서 '코드 정의'의 덱 코드 에너지(1~8)", "7(악)"],
        ]);
    d.Note("IF-007 덱 코드 형식", "검증: 사용자 샘플 코드를 해석·재인코딩해 원문과 같음을 확인. QR은 버전 9, 오류 정정 H로 생성하며 ZXing으로 해석 확인. 게임 카메라로 읽히는 것을 사용자가 확인함(2026-12-28). 코드 안의 카드 순서는 게임이 만드는 순서와 다를 수 있음.");
    d.Table("IF-008 URL 파라미터", "IF-008 카드 검색 주소 파라미터 (/?…)",
        ["파라미터", "의미", "값 형식", "예시"],
        [12, 22, 50, 30],
        [
            ["q", "카드 이름 검색어", "문자열", "q=피카츄 ex"],
            ["pack", "팩", "쉼표 구분. 상위가 골라지면 상위 값만 적음", "pack=A1"],
            ["type", "종류", "쉼표 구분 종류 코드", "type=pokemon,ex"],
            ["element", "타입", "쉼표 구분 타입 코드", "element=fire"],
            ["stage", "진화 단계", "basic,1,2", "stage=basic"],
            ["rarity", "레어도", "쉼표 구분 레어도 코드", "rarity=RR"],
            ["keyword", "키워드", "쉼표 구분 키워드 ID", ""],
            ["retreat", "후퇴 에너지", "쉼표 구분 숫자", "retreat=0,1"],
            ["ability", "특성", "yes,no", "ability=yes"],
            ["cost", "기술 에너지", "쉼표 구분 조건(종류+개수를 '.'로 연결)", "cost=fire2.colorless1"],
            ["costtotal", "기술 에너지(개수)", "쉼표 구분 0~5. 5는 5개 이상", "costtotal=0,5"],
            ["hpmin / hpmax", "HP 범위", "정수", "hpmin=150"],
            ["dmgmin / dmgmax", "기술 데미지 범위", "정수", "dmgmin=100"],
            ["sort", "정렬", "코드 정의의 정렬 코드", "sort=dmg"],
            ["card", "열어 둔 카드", "수록 카드 ID", "card=A1-36"],
        ]);
    d.Table("IF-009 배포 설정", "IF-009 배포 설정 (.github/workflows/deploy.yml)",
        ["항목", "값", "설명"],
        [26, 46, 60],
        [
            ["실행 조건", "push(main/master), cron 0 20 * * *, workflow_dispatch", "cron은 UTC 20:00 = 한국 05:00"],
            ["cloudflare 작업", "본 저장소(PKMaroa/PocketDictionary_Project)에서만", "DataBuilder → dotnet publish → wrangler pages deploy (프로젝트 pocketdictionary, 브랜치 master)"],
            ["github-pages 작업", "본 저장소가 아닌 곳(테스트 저장소)에서만", "base href를 저장소 경로로 변경, 테스트 배너 삽입, index.html을 404.html로 복사"],
            ["비밀 값", "POCKETDICTIONRY_API_TOKEN, POCKETDICTIONRY_ACCOUNT_ID", "본 저장소 GitHub Secrets. 토큰 권한: Cloudflare Pages 편집. 이름 철자는 등록된 그대로 사용"],
            ["사용자 도메인", "pocket-dictionary.com, www.pocket-dictionary.com", "Cloudflare에서 구입·연결. http는 https로 이동"],
            ["css·js 버전 붙이기", "css/app.css?v={커밋 7자리}, js/app.js?v={커밋 7자리}", "두 작업 모두 publish 뒤 index.html을 sed로 고침. 바뀌지 않으면 grep이 실패해 배포를 멈춤(기존 사이트 유지). _framework 파일은 이름에 해시가 있어 대상 아님"],
            ["브라우저 캐시(사용자 도메인)", "Cloudflare 캐싱 > 구성 > 브라우저 캐시 TTL = 기존 헤더 준수", "2026-12-26 변경. 이전 기본값(4시간)에서는 배포 후에도 브라우저가 예전 app.css를 써서 상단 메뉴가 깨져 보였음. 변경 후 Cache-Control: max-age=0, must-revalidate"],
        ]);
    d.Save(Path.Combine(outDir, "05_인터페이스정의서.xlsx"));
}

// ───────────────────────── 6. 단위 테스트 결과서 ─────────────────────────
{
    var d = new Doc("단위 테스트 결과서", "UT");
    d.Table("테스트 결과", "단위·통합 테스트 결과",
        ["테스트 ID", "대상 요구사항", "테스트 항목", "사전 조건 / 입력", "기대 결과", "실제 결과", "판정", "수행일", "비고"],
        [10, 12, 26, 40, 40, 40, 9, 12, 30],
        [
            ["UT-001", "REQ-003", "데미지 필터 최소값", "실제 데이터, dmgmin=100", "모든 기술 데미지가 100 이상인 카드만", "204종", "통과", "-", "이전 작업에서 수행"],
            ["UT-002", "REQ-003", "데미지 필터 최대값", "dmgmax=30", "가장 센 기술이 30 이하", "1,131종", "통과", "-", ""],
            ["UT-003", "REQ-003", "데미지 0~0", "dmgmin=0, dmgmax=0", "데미지 있는 기술이 없는 카드", "216종", "통과", "-", ""],
            ["UT-004", "REQ-008", "대체 이미지", "이미지 실패 상황, 3가지 크기", "회색 카드·이름 표시, 작은 칸은 안내 문구 숨김", "화면 캡처로 확인", "통과", "-", ""],
            ["UT-005", "REQ-012", "같은 이름 다른 수록", "피카츄 서로 다른 수록 2장 넣기", "Ok, Ok", "Ok, Ok", "통과", "-", "실데이터 테스트 프로그램"],
            ["UT-006", "REQ-012", "같은 이름 3장째", "UT-005 후 피카츄 1장 더", "TooManyCopies", "TooManyCopies", "통과", "-", ""],
            ["UT-007", "REQ-012", "ex는 별개", "UT-006 후 피카츄 ex 2장, 3장째", "Ok, Ok, TooManyCopies", "같음", "통과", "-", ""],
            ["UT-008", "REQ-011", "20장 초과", "20장 덱에 1장 더", "Full", "Full", "통과", "-", ""],
            ["UT-009", "REQ-011", "빼기·정렬", "덱에서 1장 빼기, 보여 줄 순서", "1장 감소, 포켓몬→ex→트레이너스", "같음", "통과", "-", ""],
            ["UT-010", "REQ-017", "덱 코드 해석", "사용자 샘플 코드", "트레이너스 13장, 포켓몬 7장, 에너지 악", "캡처본과 일치", "통과", "-", ""],
            ["UT-011", "REQ-017", "덱 코드 재인코딩", "UT-010 해석 결과를 다시 인코딩", "원문과 같은 문자열", "같음", "통과", "-", "인계 예시(초 에너지)도 일치"],
            ["UT-012", "REQ-017", "QR 생성·해석", "QRCoder로 생성 후 ZXing으로 해석", "53×53(버전 9), ECC H, 원문 복원", "같음", "통과", "-", ""],
            ["UT-013", "REQ-017", "게임 카메라 인식", "생성한 QR을 게임 덱 화면에서 읽기", "덱이 불러와짐", "QR이 읽힘", "통과", Today, "사용자 확인. 확인한 덱의 에너지 종류는 기록 없음"],
            ["UT-014", "REQ-016", "덱 빌드 필터 화면", "/deck, 필터 펼침(1400px)", "필터 11종이 여러 열로 표시(당시 기준)", "화면 캡처로 확인", "통과", "2026-12-26", ""],
            ["UT-015", "REQ-007", "주소 조건 복원", "/?pack=A1&dmgmin=100", "최강의 유전자, 데미지 100 이상 적용", "23장, 필터 표시 확인", "통과", "2026-12-26", "공용 필터 패널로 바꾼 뒤 회귀 확인"],
            ["UT-016", "REQ-024", "덱 빌드 휴대폰 화면", "/deck, 너비 500px", "덱 위, 카드 찾기 아래, 필터 접힘", "화면 캡처로 확인", "통과", "2026-12-26", "헤드리스 브라우저 최소 너비 약 500px"],
            ["UT-017", "REQ-004", "공격력 높은순", "/?sort=dmg", "가장 센 기술 데미지가 큰 카드부터", "메가리자몽Y ex(250)부터", "통과", "2026-12-26", ""],
            ["UT-018", "REQ-004", "HP 낮은순", "/?sort=hplow", "HP가 낮은 카드부터", "HP 30 카드부터", "통과", "2026-12-26", ""],
            ["UT-019", "REQ-015", "에너지 자동 추가", "빈 덱에 악 타입 포켓몬 넣기", "악 에너지 켜짐, 상태 문구 표시", "같음", "통과", Today, "브라우저 자동 테스트(Edge)"],
            ["UT-020", "REQ-015", "에너지 3종류 초과", "에너지 3종류인 덱에 다른 타입 포켓몬", "추가하지 않고 '더하지 못했습니다' 안내", "같음", "통과", Today, "브라우저 자동 테스트(Edge)"],
            ["UT-021", "REQ-018", "QR 이미지 복사", "QR 창에서 이미지 복사", "클립보드에 PNG, '복사했습니다'", "같음", "통과", Today, "브라우저 자동 테스트(Edge). 다른 브라우저는 미확인"],
            ["UT-022", "REQ-019", "덱 빌드 사용 방법", "SCR-006 열기", "사용 방법 팝업 표시", "화면 캡처로 확인", "통과", "2026-12-26", ""],
            ["UT-023", "REQ-022", "정식 사이트 응답", "pocket-dictionary.com, www, pages.dev", "200, http→https 이동", "같음", "통과", "-", ""],
            ["UT-024", "-", "빌드", "dotnet build (Debug/Release)", "경고 0, 오류 0", "경고 0, 오류 0", "통과", "2026-12-26", ""],
            ["UT-025", "REQ-021", "테스트 사이트 배포(3653fb5)", "테스트 저장소 push 후 /deck", "배포 성공, 테스트 배너와 덱 빌드 화면 표시", "같음", "통과", "2026-12-26", "GitHub Actions 성공"],
            ["UT-026", "REQ-022", "정식 사이트 배포(3653fb5)", "본 저장소 push 후 pocket-dictionary.com/deck", "배너 없이 덱 빌드 화면 표시", "같음", "통과", "2026-12-26", "약 2분 후 반영. 헤드리스 캡처는 실제 시간 대기 방식으로 확인"],
            ["UT-027", "REQ-025", "배포 직후 화면 깨짐(결함)", "배포 전에 정식 사이트를 열었던 브라우저", "새 화면 표시", "상단 메뉴가 밑줄 글자로 표시됨", "결함", "2026-12-26", "원인: 사용자 도메인 브라우저 캐시 4시간으로 예전 app.css 사용. UT-028로 조치"],
            ["UT-028", "REQ-025", "css·js 버전 주소(8e22fd6)", "세 사이트의 index.html, css·js 응답", "app.css?v=8e22fd6, app.js?v=8e22fd6, 새 파일 내용", "세 사이트 모두 같음. 사용자 도메인 Cache-Control max-age=0", "통과", "2026-12-26", "테스트·정식·pages.dev"],
            ["UT-029", "REQ-026", "키워드 팝업", "키워드 검색, 2개 선택, 적용 버튼과 Esc로 닫기", "닫을 때 적용, 버튼 바로 아래에 나열, ×로 빼기", "같음", "통과", Today, "브라우저 자동 테스트(Edge). 두 화면 모두"],
            ["UT-030", "REQ-027", "필터 초기화", "검색어, 키워드, 종류, HP, 정렬을 건 주소에서 초기화", "정렬만 남고 4,723장 표시", "같음", "통과", Today, "두 화면 모두"],
            ["UT-031", "REQ-028", "기술 에너지(개수)", "0~5 이상을 하나씩 선택", "데이터에서 따로 센 값 40, 1,741, 1,472, 944, 235, 11장과 일치", "같음", "통과", Today, "불꽃 2 이상 + 3개 = 69장도 일치"],
            ["UT-032", "REQ-029", "덱 일람", "조건을 채운 20장 덱", "PNG 표시, 복사, 저장 파일 이름 deck-list.png", "1536×1780, 약 3MB", "통과", Today, ""],
            ["UT-033", "REQ-029", "덱 일람 이미지 실패", "카드 이미지 주소를 모두 차단", "이름으로 대신하고 장수 안내", "같음", "통과", Today, ""],
            ["UT-034", "REQ-030", "덱 빌드 카드 상세", "상세 버튼, 상세 창에서 넣기 2회와 빼기", "열어도 덱은 그대로, 2장에서 넣기 비활성, 빼면 1장", "같음", "통과", Today, ""],
            ["UT-035", "REQ-031", "키워드 분류", "K010, K129, K130 검색", "5종(이븐곰, 가라르산호르곤, 날뛰는우레, 아말도, 지라치) / 악식킹, 우렁찬꼬리 / 비버니, 네이티오", "같음", "통과", Today, "전체 카드에서 규칙과 저장 결과 차이 0"],
            ["UT-036", "REQ-032", "업데이트 내역·버전", "메뉴에서 열기, 주소로 바로 열기, 너비 390px", "최신순, 바닥글 버전과 일치, 가로 스크롤 없음", "같음", "통과", Today, ""],
            ["UT-037", "REQ-033", "QR 만들기 → 불러오기", "20장 덱의 QR을 만들어 다른 덱에서 불러오기", "카드와 에너지가 원래 덱과 같음", "같음", "통과", Today, "적용 전에는 덱이 바뀌지 않음"],
            ["UT-038", "REQ-033", "게임 덱 코드 읽기", "인계 예시 코드의 QR을 스크린샷·JPG·작은 캡처·기울어진 큰 사진 크기로 읽기, 붙여넣기", "20장, 초 에너지", "같음. 여백 없이 자른 QR을 어두운 배경에 붙인 그림은 읽지 못함", "통과", Today, "합성한 그림"],
            ["UT-040", "REQ-033", "게임 화면 스크린샷 읽기", "사용자가 준 게임 화면(점 모양·그라데이션·가운데 그림)의 원본, 1/4까지 축소, JPG, 자르기, 회전, 흐림 등 16가지", "20장, 물 에너지", "15가지 읽음. 심하게 흐린 그림(4px)만 읽지 못함", "통과", Today, "jsQR만으로는 18가지 전처리로도 읽지 못해 점 모양 읽기를 추가"],
            ["UT-039", "REQ-033", "잘못된 이미지", "다른 QR, 잘린 코드, QR 없는 그림, 이미지가 아닌 파일, 없는 카드·모르는 에너지, jsQR 차단", "이유를 안내하고 덱은 그대로", "같음", "통과", Today, "차단을 풀면 다시 읽힘"],
        ]);
    d.Note("테스트 결과", "수행일 '-'은 이번 문서 작성 이전 작업에서 수행한 항목입니다(정확한 일자 기록 없음). '결함'은 발견 후 조치한 항목입니다.");
    d.Save(Path.Combine(outDir, "06_단위테스트결과서.xlsx"));
}

// ───────────────────────── 버전별 업데이트 내역 ─────────────────────────
{
    var root = FindRoot();
    var updates = JsonSerializer.Deserialize(File.ReadAllText(Path.Combine(root, "PocketCards", "wwwroot", "updates.json")), SiteJsonContext.Default.ListUpdateDto)!;

    // 버전만 올리고 내역을 적지 않았거나, 그 반대인 경우를 막습니다.
    var latest = updates.MaxBy(u => Version.Parse(u.Version))!.Version;
    var project = System.Xml.Linq.XDocument.Load(Path.Combine(root, "PocketCards", "PocketCards.csproj")).Descendants("Version").Single().Value;
    if (latest != project) throw new InvalidDataException($"updates.json의 최신 버전({latest})과 PocketCards.csproj의 버전({project})이 다릅니다.");

    var folder = Path.Combine(outDir, "업데이트내역");
    Directory.CreateDirectory(folder);
    foreach (var update in updates)
    {
        var d = new Doc("업데이트 내역", $"UPD-{update.Version}", update);
        var items = update.Sections.SelectMany(s => s.Items.Select(i => (s.Title, Item: i)));
        d.Table("업데이트 내역", $"{update.Version} 업데이트 내역 ({update.Date})", ["No", "구분", "업데이트 내용"], [6, 26, 100],
            items.Select((x, i) => new[] { (i + 1).ToString(), x.Title, x.Item }));
        d.Save(Path.Combine(folder, $"업데이트내역_{update.Version}.xlsx"));
    }
}

Console.WriteLine("완료: " + Path.GetFullPath(outDir));

sealed class Doc
{
    const string Font = "맑은 고딕";
    static readonly XLColor HeaderFill = XLColor.FromHtml("#2F3A4A");
    static readonly XLColor TitleColor = XLColor.FromHtml("#1F2937");
    static readonly XLColor Band = XLColor.FromHtml("#F3F5F8");

    readonly XLWorkbook _wb = new();
    readonly string _name;
    readonly string _prefix;
    readonly List<string> _notes = [];
    readonly string _version, _date, _basis;

    const string DocVersion = "v1.3";
    const string DocDate = "2026-12-28";

    /// <param name="update">버전별 업데이트 내역이면 그 버전. 이때는 개정 이력 대신 사이트 버전을 표지에 적습니다.</param>
    public Doc(string name, string prefix, UpdateDto? update = null)
    {
        (_version, _date, _basis) = update is null
            ? (DocVersion, DocDate, "사이트 버전 1.0.0.2 (커밋 6246bca, 2026-12-28 정식 배포)")
            : ($"사이트 버전 {update.Version}", update.Date, "PocketCards/wwwroot/updates.json");
        _name = name;
        _prefix = prefix;
        _wb.Style.Font.FontName = Font;
        _wb.Style.Font.FontSize = 10;
        Cover();
        if (update is null) History();
    }

    void Cover()
    {
        var ws = _wb.AddWorksheet("표지");
        ws.ShowGridLines = false;
        ws.Column(1).Width = 4;
        ws.Column(2).Width = 18;
        ws.Column(3).Width = 70;
        ws.Range("B4:C4").Merge().Value = _name;
        ws.Cell("B4").Style.Font.SetFontSize(26).Font.SetBold().Font.SetFontColor(TitleColor);
        ws.Row(4).Height = 44;
        ws.Range("B5:C5").Merge().Value = "포켓 카드 사전 (Pokémon TCG Pocket 카드 사전 웹사이트)";
        ws.Cell("B5").Style.Font.SetFontSize(13).Font.SetFontColor(XLColor.FromHtml("#4B5563"));
        string[][] info =
        [
            ["문서 번호", $"PKD-{_prefix}-001"],
            ["버전", _version],
            ["작성일", _date],
            ["작성", "Claude Code (초안, 검토 필요)"],
            ["기준 코드", _basis],
            ["대상 독자", "이 사이트를 유지보수·운영하는 개발자"],
        ];
        for (var i = 0; i < info.Length; i++)
        {
            var r = 8 + i;
            ws.Cell(r, 2).Value = info[i][0];
            ws.Cell(r, 3).Value = info[i][1];
            ws.Cell(r, 2).Style.Font.SetBold().Fill.SetPatternType(XLFillPatternValues.Solid).Fill.SetBackgroundColor(Band);
            ws.Range(r, 2, r, 3).Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin).Border.SetInsideBorder(XLBorderStyleValues.Thin)
                .Alignment.SetVertical(XLAlignmentVerticalValues.Center).Alignment.SetWrapText();
            ws.Row(r).Height = 22;
        }
        ws.Row(12).Height = 34;
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        ws.PageSetup.FitToPages(1, 1);
    }

    void History()
    {
        Table("개정 이력", "개정 이력", ["버전", "일자", "변경 내용", "작성"], [10, 14, 70, 26],
            [["v1.0", "2026-12-26", "최초 작성 (현재 코드 기준 역작성)", "Claude Code"], ["v1.1", "2026-12-26", "정식 배포(3653fb5) 반영: 상태를 완료(배포)로 변경. 배포 캐시 대책(8e22fd6: css·js 주소 버전, Cloudflare 브라우저 캐시 TTL) 추가", "Claude Code"],
            ["v1.2", "2026-12-28", "사이트 버전 1.0.0.2 반영: 키워드 팝업, 필터 초기화, 기술 에너지(개수) 필터, 덱 일람, 덱 빌드의 카드 상세, 키워드 분류 변경, 2차원 코드로 덱 불러오기, 버전 관리와 업데이트 내역 화면 추가. 버전별 업데이트 내역 문서 신설", "Claude Code"],
            [DocVersion, DocDate, "사이트 버전 1.0.0.2 정식 배포(6246bca) 반영: 상태를 완료(배포)로 변경", "Claude Code"]]);
    }

    public void Note(string? sheet, string text) => _notes.Add((sheet ?? "") + "\u0001" + text);

    public void Table(string sheet, string title, string[] headers, double[] widths, IEnumerable<string[]> rows)
    {
        var ws = _wb.AddWorksheet(sheet);
        ws.ShowGridLines = false;
        for (var c = 0; c < widths.Length; c++) ws.Column(c + 1).Width = widths[c];

        ws.Cell(1, 1).Value = title;
        ws.Cell(1, 1).Style.Font.SetFontSize(14).Font.SetBold().Font.SetFontColor(TitleColor);
        ws.Row(1).Height = 26;
        ws.Cell(2, 1).Value = $"{_name} · 포켓 카드 사전 · {_version}";
        ws.Cell(2, 1).Style.Font.SetFontColor(XLColor.FromHtml("#6B7280")).Font.SetFontSize(9);

        const int headerRow = 4;
        for (var c = 0; c < headers.Length; c++) ws.Cell(headerRow, c + 1).Value = headers[c];
        var header = ws.Range(headerRow, 1, headerRow, headers.Length);
        header.Style.Font.SetBold().Font.SetFontColor(XLColor.White).Fill.SetPatternType(XLFillPatternValues.Solid).Fill.SetBackgroundColor(HeaderFill)
            .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center).Alignment.SetVertical(XLAlignmentVerticalValues.Center).Alignment.SetWrapText();
        ws.Row(headerRow).Height = 24;

        var r = headerRow;
        foreach (var row in rows)
        {
            r++;
            for (var c = 0; c < headers.Length; c++)
            {
                var cell = ws.Cell(r, c + 1);
                var v = c < row.Length ? row[c] : "";
                cell.SetValue(v); // 모두 문자열로 둠(코드 값 '1', '2'가 숫자로 바뀌지 않게)
            }
            if ((r - headerRow) % 2 == 0) ws.Range(r, 1, r, headers.Length).Style.Fill.SetPatternType(XLFillPatternValues.Solid).Fill.SetBackgroundColor(Band);
            // 줄바꿈되는 글의 줄 수를 어림해 행 높이를 정합니다(ClosedXML은 행 높이를 자동으로 맞추지 않음).
            var lines = 1;
            for (var c = 0; c < headers.Length && c < row.Length; c++)
                lines = Math.Max(lines, LineCount(row[c], widths[c]));
            ws.Row(r).Height = lines * 14.5 + 5;
        }

        var body = ws.Range(headerRow, 1, Math.Max(r, headerRow), headers.Length);
        body.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin).Border.SetInsideBorder(XLBorderStyleValues.Thin)
            .Border.SetOutsideBorderColor(XLColor.FromHtml("#9CA3AF")).Border.SetInsideBorderColor(XLColor.FromHtml("#D1D5DB"));
        if (r > headerRow)
        {
            var data = ws.Range(headerRow + 1, 1, r, headers.Length);
            data.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Top).Alignment.SetWrapText();
            // 판정 열 색
            for (var c = 0; c < headers.Length; c++)
                if (headers[c] is "판정" or "상태")
                    for (var i = headerRow + 1; i <= r; i++)
                    {
                        var cell = ws.Cell(i, c + 1);
                        var t = cell.GetString();
                        cell.Style.Font.SetBold().Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
                        if (t.StartsWith("통과") || t.StartsWith("완료")) cell.Style.Font.SetFontColor(XLColor.FromHtml("#1E7A36"));
                        else if (t.StartsWith("미수행") || t.Contains("미배포")) cell.Style.Font.SetFontColor(XLColor.FromHtml("#B45309"));
                        else if (t.StartsWith("결함")) cell.Style.Font.SetFontColor(XLColor.FromHtml("#B3261E"));
                    }
            ws.Range(headerRow, 1, r, headers.Length).SetAutoFilter();
        }
        ws.SheetView.FreezeRows(headerRow);
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        ws.PageSetup.FitToPages(1, 0);
        ws.PageSetup.SetRowsToRepeatAtTop(headerRow, headerRow);
        _lastRow[sheet] = r;
    }

    readonly Dictionary<string, int> _lastRow = [];

    // 열 너비(문자 단위) 안에 들어가는 줄 수. 한글·기호는 약 1.8칸, 나머지는 1칸으로 봅니다.
    static int LineCount(string text, double width)
    {
        var usable = Math.Max(1, width - 1.5);
        var total = 0;
        foreach (var part in text.Split('\n'))
        {
            double w = 0;
            foreach (var ch in part) w += ch > 0x2E7F ? 1.8 : ch > 0x7F ? 1.4 : 1.0;
            total += Math.Max(1, (int)Math.Ceiling(w / usable));
        }
        return total;
    }

    public void Save(string path)
    {
        foreach (var n in _notes)
        {
            var parts = n.Split('\u0001');
            var sheet = parts[0] == "" ? _wb.Worksheets.Skip(2).First().Name : parts[0];
            var ws = _wb.Worksheet(sheet);
            var row = _lastRow.TryGetValue(sheet, out var last) ? last + 2 : 3;
            if (parts[0] == "") row = 3; // 문서 전체 안내는 제목 아래
            ws.Cell(row, 1).Value = "※ " + parts[1];
            ws.Cell(row, 1).Style.Font.SetFontColor(XLColor.FromHtml("#4B5563")).Font.SetItalic();
            _lastRow[sheet] = row;
        }
        _wb.SaveAs(path);
        FixFills(path);
    }

    // ClosedXML 0.105가 셀 서식에 applyFill="0"을 써서 Excel이 배경색을 무시하므로, 배경색이 있는 서식은 applyFill="1"로 고칩니다.
    static void FixFills(string path)
    {
        using var zip = System.IO.Compression.ZipFile.Open(path, System.IO.Compression.ZipArchiveMode.Update);
        var entry = zip.GetEntry("xl/styles.xml")!;
        string xml;
        using (var reader = new StreamReader(entry.Open())) xml = reader.ReadToEnd();
        xml = System.Text.RegularExpressions.Regex.Replace(xml, "<x:xf [^>]*>", m =>
            System.Text.RegularExpressions.Regex.IsMatch(m.Value, "fillId=\"(0|1)\"") ? m.Value : m.Value.Replace("applyFill=\"0\"", "applyFill=\"1\""));
        entry.Delete();
        var fixedEntry = zip.CreateEntry("xl/styles.xml");
        using var writer = new StreamWriter(fixedEntry.Open(), new System.Text.UTF8Encoding(false));
        writer.Write(xml);
    }
}
