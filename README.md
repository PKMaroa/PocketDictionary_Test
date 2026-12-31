# 포켓 카드 사전

포켓몬 카드 게임 포켓과 포켓몬 카드 게임(TCG)의 카드를 검색하는 Blazor WebAssembly 웹사이트입니다. 서버 없이 Cloudflare Pages(정식)와 GitHub Pages(테스트)에서 동작합니다.

- 위쪽 메뉴에서 게임(Pocket / TCG)을 고르고 그 아래의 카드 사전과 덱 빌드로 이동. 주소는 Pocket이 `/`, `/deck`, TCG가 `/tcg`, `/tcg/deck`(준비 중)
- 한국어와 영문 이름, 카드 번호(`A1-36`)로 검색
- 팩(시리즈 > 세트 > 팩 트리), 종류(포켓몬·트레이너스 묶음), 타입, 진화 단계, 레어도, 약점, 후퇴 에너지, 특성 유무를 여러 개씩 골라 거르고, HP와 기술 데미지는 최소값과 최대값으로 거르기 (기술이 여러 개면 가장 약한 기술을 최소값과, 가장 강한 기술을 최대값과 비교)
- 기술에 필요한 에너지의 종류와 개수 조합(예: 불꽃 2 + 무색 1)을 여러 개 만들어 거르고, 필요한 에너지의 전체 개수(0~4개, 5개 이상)로 거르기
- 효과 키워드 130개와 효과가 지목하는 특정 카드·기술 이름을 팝업에서 검색해 고르기
- 상세 창에서 키워드, 이름이 같은 카드, 관련 카드(진화, 효과에서 서로 지목하는 카드) 보기
- 덱 빌드: 덱 20장 구성, 덱 제목과 대표 카드, 카드 상세 보기, 게임용 2차원 코드와 덱 일람 그림 만들기(복사·저장), 2차원 코드 이미지로 덱 불러오기
- 하이클래스팩에 같은 일러스트로 다시 실린 카드 빼고 보기
- 메뉴, 필터, 도움말 같은 화면 글과 카드 그림, 이름을 9개 언어로 표시. 기술과 효과 글은 자료가 있는 언어만 표시
- 검색 조건과 선택한 카드가 주소에 담겨 링크로 공유 가능
- TCG 카드 사전: 한국판 카드 약 2만 장을 같은 화면과 필터로 검색. 세트(시리즈 > 세트), 레귤레이션 필터와 상세 창의 저항력·레귤레이션이 더 있음. 카드 글은 언어를 바꿔도 한국어

## 배포

`.github/workflows/deploy.yml`이 push할 때와 매일 한국 시간 오전 5시에 빌드와 배포를 합니다. 저장소에 따라 배포하는 곳이 다릅니다.

| 저장소 | 배포 | 주소 |
|---|---|---|
| `PKMaroa/PocketDictionary_Project` (본 저장소, 비공개) | Cloudflare Pages | https://pocketdictionary.pages.dev |
| 그 밖의 저장소 (테스트용 `PKMaroa/PocketDictionary_Test`) | GitHub Pages, 화면 위에 테스트 배너 표시 | https://pkmaroa.github.io/PocketDictionary_Test/ |

- 본 저장소: **Settings → Secrets and variables → Actions**에 `POCKETDICTIONRY_API_TOKEN`(Cloudflare API 토큰, 권한은 Cloudflare Pages: Edit)과 `POCKETDICTIONRY_ACCOUNT_ID`(Cloudflare 계정 ID)가 있어야 합니다. Cloudflare 프로젝트는 첫 배포 때 자동으로 만듭니다.
- 테스트 저장소: **Public**이어야 하고, **Settings → Pages → Source**를 **GitHub Actions**로, **Settings → Environments → github-pages**에 `master` 브랜치를 허용해야 합니다.

## 개발

Visual Studio 2022에서 `PocketCards.sln`을 열고 F5를 누릅니다. 명령줄에서는 `dotnet run --project PocketCards`를 씁니다.

## 버전

버전은 `PocketCards/PocketCards.csproj`의 `<Version>` 한 곳에서 정하고, 사이트 맨 아래에 표시됩니다. 수정할 때마다 마지막 자리를 1씩 올리고 [updates.json](PocketCards/wwwroot/updates.json) 맨 위에 내역을 적습니다. 이 파일 하나로 사이트의 "업데이트 내역" 화면과 `산출물/업데이트내역` 폴더의 버전별 문서가 만들어집니다. 앞의 세 자리를 올리는 기준은 아직 정하지 않았습니다.

## 데이터 구성

| 내용 | 출처 |
|---|---|
| 카드 이름, 세트, 번호, 레어도, 팩 | [pokemon-tcg-pocket-database](https://github.com/flibustier/pokemon-tcg-pocket-database) (MIT) |
| HP, 타입, 기술, 특성, 효과(영어) | [ptcgp-data](https://github.com/Vociferix/ptcgp-data) (MIT) |
| 기술, 특성, 효과(그 밖의 언어) | [TCGdex](https://github.com/tcgdex/cards-database) (MIT) |
| TCGdex에 없는 한국어 글 | 카드 그림을 읽어 옮긴 `PocketCards/json/card-texts.ko_KR.json` |
| 9개 언어 카드 이미지 | 구글 드라이브. `PocketCards/json/image-map.json`으로 카드와 연결 |
| 예비 이미지(영문) | [pokemon-tcg-exchange](https://github.com/flibustier/pokemon-tcg-exchange) |
| QR 읽기 | [jsQR](https://github.com/cozmo/jsQR) 1.4.0 (Apache-2.0), `PocketCards/wwwroot/lib/jsqr`. 게임 화면의 점 모양 코드는 `js/deck-qr.js`가 네모 칸으로 바꿔 넘김 |

`DataBuilder`가 이 자료를 합쳐 `PocketCards/wwwroot/data`의 JSON을 만듭니다. 직접 고치지 말고 다시 만드세요.

```
dotnet run --project DataBuilder
```

- `cards.json` 카드 정보, `prints.json` 세트별 수록, `sets.json` 세트, `keywords.json` 효과 키워드, `texts/{언어}.json` 언어별 이름과 설명, `images/{언어}.json` 드라이브 파일 ID
- 필수 값이 비었거나 카드 수가 2% 넘게 줄면 기존 파일을 바꾸지 않습니다.
- 배포할 때와 매일 오전 5시쯤 GitHub Actions가 카드 데이터를 새로 받아 배포합니다. 60일 동안 저장소에 활동이 없으면 GitHub가 예약 실행을 끕니다.
- `dotnet run --project DataBuilder -- --images`는 드라이브 폴더를 조회해 한국어 외 8개 언어의 이미지 목록도 새로 만듭니다. `image-map.json`을 바꿨을 때 실행하세요.
- 새 팩의 한국어 설명은 `PocketCards/json/card-texts.ko_KR.json`에 추가하기 전까지 비어 있을 수 있습니다. 다른 언어로 대신 보여 주지 않습니다. 빠진 카드는 `DataBuilder`가 실행될 때 알려 줍니다.
- 효과 키워드는 `PocketCards/json/card-keywords.json`을 쓰고, 거기에 없는 새 카드는 `keywords.json`의 규칙으로 붙입니다. 규칙에 없는 새 문구가 나오면 규칙을 추가해야 합니다. 효과가 이름으로 지목하는 카드와 기술("특정 카드·기술" 분류)은 카드 목록에서 자동으로 찾아, 지목하는 카드와, 지목된 카드나 그 기술을 가진 카드 양쪽에 붙입니다.
- `prints.json`의 `reprint`는 하이클래스팩(영어 세트 이름이 "Deluxe Pack"으로 시작)에 이전 세트와 같은 일러스트로 다시 실린 카드라는 표시입니다. 그림 파일 이름으로 판단해 자동으로 붙입니다.
- 새 팩이 나오면 `image-map.json`에 추가하기 전까지 새 카드는 예비 이미지로 표시됩니다.

`image-map.json`은 `.gitignore`로 저장소에서 제외되어 있습니다. 배포에는 저장소에 포함된 `wwwroot/data/images`의 언어별 목록을 쓰므로, `image-map.json`을 바꿨다면 위 명령으로 목록을 다시 만들어 함께 커밋하세요.

### TCG 카드 데이터

| 내용 | 출처 |
|---|---|
| 한국판 카드 정보(이름, 세트, 번호, 레어도, HP, 타입, 약점, 저항력, 후퇴, 기술, 특성, 효과, 레귤레이션) | [PTCG-database](https://github.com/type-null/PTCG-database) (MIT)의 `data_ko` |
| 카드 이미지 | 포켓몬코리아 공식 사이트(pokemoncard.co.kr)의 이미지를 직접 표시 |

PTCG-database는 커서 `data_ko`만 받은 뒤 `DataBuilder`로 `PocketCards/wwwroot/data/tcg`의 JSON을 만듭니다. 배포할 때도 GitHub Actions가 같은 방법으로 새로 만들고, 실패하면 저장소에 있는 파일로 배포합니다.

```
git clone --depth 1 --filter=blob:none --sparse https://github.com/type-null/PTCG-database ptcg-database
git -C ptcg-database sparse-checkout set data_ko
dotnet run --project DataBuilder -- --tcg ptcg-database
```

- 파일 구성은 Pocket과 같습니다(`cards.json`, `prints.json`, `sets.json`, `keywords.json`). 언어별 파일은 없습니다.
- 효과 키워드는 `PocketCards/json/tcg-keywords.json`의 한국어 규칙으로 붙입니다. Pocket과 같은 키워드는 같은 번호(K…)를 쓰고, TCG에만 있는 키워드는 T…입니다.
- 원본에 출시일이 없어 세트 순서는 카드 ID(`ko_id`)로 정하고, 상세 창에는 출시 연도만 보여 줍니다.
- 기본 정보가 빠졌거나 카드 수가 2% 넘게 줄면 기존 파일을 바꾸지 않습니다.

## 화면 글 번역

화면 글은 코드에 한국어로 적고 `@T["한국어"]`로 감쌉니다. 번역은 한국어 원문을 키로 `PocketCards/wwwroot/i18n/{언어}.json` 8개 파일에 있습니다. 새 글을 쓰거나 원문을 고치면 8개 파일도 함께 고치고 검사하세요. 번역이 없는 글은 한국어로 나옵니다.

```
dotnet run --project DocGen -- --translations
```

- `{0}`은 값이 들어갈 자리, `**글**`은 굵은 글씨, `[[글]]`은 칩입니다. 번역에도 같은 개수로 둡니다.
- `||`는 단수와 복수를 나누고(`{0} card||{0} cards`), 키 끝의 `#구분`은 같은 한국어를 자리마다 다르게 옮길 때 씁니다.
- 키워드 이름과 업데이트 내역도 같은 파일에서 번역합니다. 업데이트 내역을 적으면 번역도 추가하세요.

## 개발 산출물

`산출물` 폴더의 엑셀 6종(요구사항, 프로그램 설계, 화면, 테이블, 인터페이스, 단위 테스트)과 `산출물/업데이트내역`의 버전별 문서는 `DocGen`이 만듭니다. 버전별 문서는 `updates.json`에서 옵니다. 문서 내용은 `DocGen/Program.cs`에 적혀 있으니, 그 파일을 고친 뒤 다시 만드세요. 화면 글 번역이 빠져 있으면 만들지 않습니다. 엑셀을 직접 고치면 다음에 다시 만들 때 덮어써집니다.

```
dotnet run --project DocGen
```

## 권리

비공식 팬 프로젝트입니다. 포켓몬 관련 이름과 카드 이미지의 권리는 각 권리자에게 있습니다.
