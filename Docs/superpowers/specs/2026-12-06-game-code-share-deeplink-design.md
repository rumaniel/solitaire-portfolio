# 일반 게임 공유 + 딥링크 설계

- **작성일**: 2026-12-06
- **상태**: 승인됨 (2026-12-06)
- **규모**: 프로젝트 — Service 1개 + Gateway 1개 신규, Lobby/Ingame 흐름 수정, 승리 패널 프리팹, 번역 키, Android 매니페스트, 별도 저장소(www.mangru.dev)의 랜딩 페이지
- **관련**: `2026-11-28` Daily 공유 포맷(메모리 `daily-share-format`)

## 의도

일반 게임(Daily 아님)을 이긴 뒤, 그 판(시드)을 친구에게 도전장으로 보낼 수 있게 한다. 받은 사람이 링크를 누르면 **앱이 깔려 있을 때** 앱이 열리고, 로비를 거쳐 같은 판으로 시작한다.

Daily 공유는 "모두 같은 판 → 결과 비교"이고, 일반 공유는 "내가 깬 이 판, 너도 깰 수 있어?"라는 1:1 도전장이다. 두 공유가 SNS에서 구분돼 보여야 한다.

## 현재 상태 (조사 결과)

- `GameCode`가 이미 `(GameType, variant, seed)`를 `KLO-1A2B3C4D` / `KL3-…` 형태로 인코딩·디코딩한다(보드 게임 포함).
- "코드로 플레이"가 로비(`LobbyPresenter.OnCodeSubmitted`)와 일시정지(`ShellFlowController`)에 있다. 클립보드 자동 읽기(`ClipboardGameCodeReader`)는 클립보드 **전체**가 코드일 때만 인식한다.
- 시드 지정 진입(`GameRouteParams.ForDeal`)은 스냅샷 로드와 풀이 가능 시드 탐색을 둘 다 건너뛰므로(`IngamePresenter` ~541, ~586) 공유한 코드로 같은 딜이 재현된다.
- 일반 공유 코드(`BuildAndCopyShareTextAsync`, `share.challenge.won/lose`)는 있지만 **죽은 경로**다: `WinPanel.prefab`의 `shareButton`이 비어 있다(`{fileID: 0}`). 승리 패널에는 "코드 복사" 버튼만 있다.
- 일반 카드 게임도 `RunTrace`(되돌리기 수, 덱 회전 수)를 기록한다. 보드 게임은 기록하지 않는다.
- 스냅샷은 상태가 바뀔 때마다 자동 저장된다(`GameSnapshotService.StartAutoSave`). Ingame에서 로비로 나가도 진행 중인 판은 남는다.
- Ingame에 시드로 다시 들어가면, 진행 중이던 자기 판은 패배로 기록된다(`IngamePresenter.EvaluateOwnership`의 `MarkLost`). 시드 진입은 일반 판과 같은 스냅샷 슬롯을 쓰므로 저장된 판을 덮어쓴다.
- Login은 동의 후 `UserService.Login()`이 성공해야 `Lobby`로 간다(`LoginPresenter` 93-109). 실패하면 Login에 남는다. 이때 대기 링크는 그냥 기다린다.
- 카드 게임 저장은 첫 상태 변화 뒤 1초 디바운스로 시작한다(`GameSnapshotService` 45-47). 시드 진입은 기존 저장을 지우지 않는다. 반면 보드 게임은 딜을 시작할 때 저장을 지운다(`BoardPresenter` 243-245).
- 로비에는 토스트 뷰가 없다(`LobbyComponent`). Daily 복사도 로비에서는 토스트 없이 동작한다.
- Android 패키지는 `com.mangru.solitaire`이고 intent-filter는 아직 없다. `studio-mangru.github.io` 루트는 200을 돌려주고, `/.well-known/assetlinks.json`은 404다.
- itch 페이지는 `?query`를 게임 iframe에 넘기지 않는다(curl로 확인). 그래서 웹에서는 URL로 시드를 전달할 수 없다.

## 목표 / 비목표 / 안티 목표

- **목표**
  - 일반 게임 승리 패널에서 도전장 공유: [복사] [X 공유]
  - 공유 링크 하나(`https://www.mangru.dev/deeplink/solitaire/play/?c=<코드>`)를 둔다. 랜딩 페이지의 버튼 하나로, Android는 앱(없으면 Play 스토어)을 열고, 그 외 기기는 코드를 복사한 뒤 itch로 보낸다.
  - 앱이 깔린 Android에서 링크를 열면 로비에 도착한 뒤 그 판을 시작한다. 진행 중인 같은 게임/변형 판이 있으면 먼저 묻는다.
  - 기존 "코드로 플레이"도 같은 확인 창을 거친다.
- **비목표 (후속, 서버/웹 작업 때)**
  - 설치 후 첫 실행까지 코드를 이어 주는 지연 딥링크(Play Install Referrer)
  - WebGL 빌드를 GitHub Pages에 올리는 것. 통계가 두 웹 호스트로 갈라지므로 기각했다.
  - iOS 앱, 졌을 때 공유, 리플레이
- **안티 목표**
  - 링크 하나 때문에 진행 중인 판이 패배로 기록되거나, 묻지 않고 사라지는 것
  - 링크로 들어온 뒤 뒤로 가기가 Login이나 엉뚱한 화면으로 가는 것
  - 일반 공유가 Daily 공유처럼 보이는 것(공개 맵, 연속 기록, 회차 번호는 Daily 전용)

## 접근법

| 안 | 내용 | 트레이드오프 | 결정 |
|---|---|---|---|
| A. 앱 전역 대기 판 + 로비가 꺼내 씀 | `DeepLinkService`(Singleton)가 링크를 코드로 바꿔 대기 판으로 보관한다. Ingame이면 로비로 돌아가고, 로비가 꺼내서 확인 후 이동한다 | 링크가 언제 오든(동의 중, 게임 중, 로비) 처리하는 곳이 로비 하나다. 서비스·게이트웨이가 하나씩 늘어난다 | **채택** (오너 선택) |
| B. `Lobby?code=…` 라우트 쿼리 | 링크를 받으면 곧장 `NavigateAsync("Lobby", {code})` | 새 서비스가 없다. 대신 게임 중 이동하면 기록에 Ingame이 남아 로비의 뒤로 가기가 Ingame으로 간다. 동의 화면 도중의 링크도 따로 막아야 한다 | 기각 |
| 직행(Ingame으로 바로) | 링크 → 바로 그 판 | 패배 기록, 스냅샷 덮어쓰기, 뒤로 가기 예외가 모두 생긴다 | 기각 (오너) |

웹 링크 방식(오너 선택: 3안): 랜딩 페이지가 코드를 복사하고 itch 페이지를 연다. 그 뒤 플레이어가 게임 안에서 "코드로 플레이"에 붙여 넣는다. 다른 안: itch.zone 빌드 iframe에 쿼리를 전달하는 안은 문서화되지 않은 주소에 의존하므로 기각. GitHub Pages에 빌드를 배포하는 안은 통계가 갈라지므로 서버 작업 때 재검토.

링크 주소(2026-12-07 변경, 오너 결정): 처음에는 `studio-mangru.github.io/p/`였으나 `https://www.mangru.dev/deeplink/solitaire/play/?c=<코드>`로 바꿨다.
- 자기 도메인: 공유된 링크와 앱의 필터는 나간 뒤 바꿀 수 없다. 서버 작업 때 호스팅을 옮겨도 주소는 그대로 쓴다.
- `/deeplink/` 아래에 둔다(오너): 사이트 루트를 차지하지 않고, 다른 링크 종류와 다른 게임도 같은 구조를 쓴다. 형식은 `/deeplink/<게임 id>/<링크 종류>/`. 게임 id는 패키지·CDN 경로와 같은 `solitaire`다(제 판단: 사이트 slug `mangru-solitaire`는 마케팅 이름이라 바뀔 수 있다).
- 랜딩 페이지는 브랜드 사이트 저장소에 둔다. 개인정보 처리방침(`studio-mangru.github.io/privacy`)은 그대로 둔다.

## 설계

### 1. 공유 문구 (일반 게임)

A안(제안, 오너가 정리안을 보고 이의 없음). Daily와 겹치지 않게 짧게 한다.

```
망루 솔리테어 · 클론다이크 3장
⏱️ 6:40  👣 142수  ↩️ 2
이 판, 깰 수 있어?
🔗 https://www.mangru.dev/deeplink/solitaire/play/?c=KL3-1A2B3C4D
코드 KL3-1A2B3C4D
#MangruSolitaire
```

- 첫 줄: 게임 이름과 변형. 코드가 여러 게임을 다루므로 반드시 넣는다. 게임 이름은 로비에서 쓰는 번역 문자열을 재사용한다.
- 둘째 줄: 시간, 수, 되돌리기 수. 되돌리기가 0이면 Daily처럼 `되돌리기 없음 ✨`로 쓴다. 보드 게임은 `RunTrace`가 없으므로 시간과 수만 쓴다. 기록이 없을 때 0으로 채우지 않는다(Daily 규칙과 동일).
- "실수", 봇/파 비교, 수트별 진행은 쓰지 않는다(이전 오너 결정).
- 링크와 코드를 둘 다 넣는다. 링크가 안 열리는 환경(웹, iOS)에서는 코드를 직접 입력한다.
- **이긴 판만 공유**한다. `share.challenge.lose` 키와 그 분기는 삭제한다.
- 영어·한국어 문구를 둘 다 만든다. 영어 예: `Mangru Solitaire · Klondike Draw 3` / `Can you beat this deal?` / `Code KL3-1A2B3C4D`.
- 링크의 기준 주소는 `AppConfig.challengePlayUrl`이다. 값을 `https://www.mangru.dev/deeplink/solitaire/play/`로 바꾸고, 코드는 `?c=`로 붙인다. `dailyPlayUrl`은 그대로(itch) 둔다.

### 2. 승리 패널 (`WinPanel.prefab`, `WinPanelView`)

- Daily 승리 패널처럼 [복사] [X 공유] 두 버튼을 둔다. 버튼 모양과 동작은 Daily와 같게 한다: 복사하면 "복사됨" 토스트, X는 `twitter.com/intent/tweet?text=` URL을 연다.
- 코드는 텍스트로만 보여 준다. 기존 "코드 복사" 버튼(`gameCodeButton`)과 `OnCopyCodeObservable` 경로는 공유 문구에 코드가 들어가므로 삭제한다.
- 승리 패널은 보드 게임과 같이 쓴다. 보드 게임(`BoardPresenter`)도 같은 공유를 지원한다. 시드가 없으면(`CurrentSeed == null`) 공유 버튼을 숨긴다. `BoardPresenter:413`의 `?? 0` 대체값은 엉뚱한 딜을 공유하므로 없앤다(카드 쪽은 `.Value`를 쓰므로 해당 없음).
- 공유 문구 조립은 Daily의 `DailyShareTextBuilder`처럼 정적 빌더(`ChallengeShareTextBuilder`, Service)로 뺀다. 문구는 패널을 띄울 때 한 번 만들고, 패널은 그 문자열을 들고 있다(Daily 패턴과 같음).

### 3. 딥링크 수신 — `DeepLinkService` (Service, Singleton, App 스코프)

- `IDeepLinkGateway`(Gateway)가 Unity의 정적 API를 감싼다: 앱 시작 시의 `Application.absoluteURL`과 실행 중의 `Application.deepLinkActivated` 이벤트. 테스트에서는 가짜 게이트웨이를 쓴다.
- `DeepLinkService`가 URL에서 `c` 파라미터를 꺼내 `GameCode.Decode`한다.
  - 호스트가 `www.mangru.dev`가 아니거나 경로가 정확히 `/deeplink/solitaire/play/`가 아니면 무시한다. 필터에 걸리지 않는 링크지만, 방어적으로 한 번 더 거른다.
  - `c`가 디코드되면 `PendingDeal`(immutable Model: `GameType`, `Variant`, `Seed`, `Code`)을 `ReadOnlyReactiveProperty<PendingDeal>`로 노출한다. 아무것도 없으면 null.
  - `c`가 없거나, 디코드에 실패하거나, 플레이할 수 없으면 별도 스트림 `Observable<Unit> OnUnknownLink`로 한 번 알린다. 지금 화면에서 "앱을 업데이트하세요" 토스트를 띄운다. Ingame이면 셸 토스트, 로비면 새 로비 토스트를 쓴다. **게임에서 빠져나가지 않는다.** 디코드는 되지만 플레이할 수 없는 게임/변형(로비에 타일이 없음)은 로비가 판단해서 같은 토스트를 띄운다. 그래서 게임 중에 받으면 다른 딜처럼 저장된 상태로 로비로 돌아간 뒤 토스트가 뜬다(2026-12-09 오너 결정: 현행 유지). `DealRuleFactory`는 Ingame 씬 스코프라 앱 전역 서비스에서 쓸 수 없기 때문이다(계획 단계에서 확정). 새 버전의 새 게임 종류 코드가 구버전에 들어오는 경우다. `GameCode`는 모든 `GameType`의 변형 1을 등록하므로, 디코드가 성공했다고 해서 플레이할 수 있다는 보장은 없다.
  - `Consume()`으로 한 번 꺼내면 비운다.
  - **중복 처리 (제 판단):** 실행 중에 받은 `deepLinkActivated`는 같은 URL이라도 매번 처리한다. 사용자가 일부러 다시 누른 것이기 때문이다. 콜드 스타트의 `absoluteURL`만 중복을 거른다. 마지막으로 처리한 콜드 스타트 URL을 PlayerPrefs에 저장하고, 같으면 무시한다. Android가 앱을 죽인 뒤 최근 앱 목록에서 다시 열 때 예전 intent를 다시 넘기는 경우를 막기 위해서다. 대가로, 앱이 꺼진 상태에서 같은 링크를 다시 누르면 무시된다. 이때는 코드로 입력하면 된다. "코드로 플레이" 입력은 이 검사를 거치지 않는다.
- WebGL에서는 게이트웨이가 아무것도 보내지 않는다. itch iframe 주소에는 쿼리가 없으므로 실익이 없다.

### 4. Ingame에서 로비로 돌아가기

- 대기 판 감시는 `ShellFlowController`에 둔다(계획 단계에서 확정). 셸을 가진 프리젠터만 연결하므로 카드·보드 중 하나만 반응하고, 일시정지 정리(`HidePausePanel`, `Resume`, `UnPause`)와 `FlushSnapshot` 콜백이 이미 거기 있다. `IngamePresenter`는 키우지 않는다.
- 대기 판이 생기면 `RouteService.GoBackAsync()`로 로비로 간다. Ingame은 항상 로비에서 들어오므로 뒤로 가기가 곧 로비다. 판은 자동 저장되어 있어 사라지지 않고 패배로도 기록되지 않는다. 일시정지 상태(오디오, 타이머)는 기존 "로비로" 버튼과 같은 정리를 거친다.
- 승리 패널이나 Daily 결과 화면이 떠 있어도 같은 방식으로 로비로 간다.
- 씬 전환 중(`RouteService.IsNavigating`)이면 전환이 끝난 뒤 처리한다.

### 5. 로비에서 꺼내 쓰기 + 확인 창

- `LobbyPresenter`는 시작할 때(스냅샷 스캔 `loadSnapshotsTask`가 끝난 뒤)와 대기 판이 새로 생길 때 대기 판을 꺼낸다.
- `snapshotElapsed`(카드와 보드 저장 모두 들어 있음)로 같은 `(GameType, Variant)`의 진행 중인 판이 있는지 본다.
  - 없으면 바로 `ForDeal`로 이동한다.
  - 있으면 확인 창을 띄운다:

```
┌─────────────────────────────┐
│ 진행 중인 클론다이크(3장)     │
│ 게임이 있어요 (⏱️ 6:40)       │
│ 공유받은 판을 새로 시작할까요? │
│   [이어서 하기]  [새로 시작]   │
└─────────────────────────────┘
```

  - [새로 시작]: 로비가 그 키의 저장을 **먼저 지운 뒤**(`SnapshotRepository.DeleteAsync`, 보드는 `BoardSnapshotRepository`) `ForDeal`로 이동한다. 지우지 않으면 카드 게임은 한 수도 두지 않고 나왔을 때 예전 저장과 "이어하기" 표시가 남는다. 패배로 기록하지 않는다(지금 "코드로 플레이"와 같은 동작).
  - [이어서 하기]: 저장된 판으로 들어간다(`continue=true`). 공유받은 판은 버린다.
  - 뒤로 가기(Android)나 바깥 탭: 창을 닫고 로비에 남는다. 공유받은 판은 버린다.
- 기존 "코드로 플레이"(로비 입력창, 일시정지 메뉴)도 이 확인 창을 거친다. 일시정지 메뉴의 경로는 지금 Ingame에서 바로 `ForDeal`로 가며, 이때 진행 중인 판이 패배로 기록된다. 이 경로도 대기 판을 설정하고 로비로 돌아가게 바꾼다. 같은 처리를 한 곳에서 한다.
- 로비에 토스트 뷰를 새로 둔다. Ingame 셸의 토스트 프리팹을 재사용하거나 variant로 만든다. "앱을 업데이트하세요"와 로비 Daily 복사의 "복사됨"에 쓴다.
- 확인 창은 Prefab Variant 원칙에 따라 기존 `QuitConfirmView`의 구조(패널 + 두 버튼)를 base prefab으로 일반화한 variant로 만든다. 구체 방식은 빌더에게 맡긴다.
- 동의 화면이나 Login 도중에 온 링크는 서비스에 남아 있다가 로비에 도착하면 처리된다. 별도 코드가 필요 없다. 동의를 거부하면 앱이 종료되므로 링크도 사라진다.

### 6. Android

- `Assets/Plugins/Android/`에 `.androidlib`을 새로 둔다. 기존 `GooglePlayGamesManifest.androidlib` 패턴을 따른다. Unity 메인 액티비티에 intent-filter 하나를 병합한다:
  `android:autoVerify="true"`, `scheme=https`, `host=www.mangru.dev`, `pathPrefix=/deeplink/solitaire/play/`
  - 필터는 링크 종류 하나(`play`)만 잡는다. `/deeplink/solitaire/` 전체를 잡으면, 나중에 생길 링크 종류를 읽지 못하는 구버전 앱이 그 링크를 가로채고 아무것도 하지 않는다. 좁게 잡으면 그런 링크는 브라우저의 랜딩 페이지로 간다.
  - 호스트는 `www.mangru.dev`다. `mangru.dev`는 www로 301 리다이렉트하고, App Link 검증은 리다이렉트가 있으면 실패한다.
- 랜딩 페이지의 `intent://www.mangru.dev/deeplink/solitaire/play/?c=…#Intent;scheme=https;package=com.mangru.solitaire;end`도 같은 필터로 받는다. 앱이 없으면 Android가 Play 스토어를 연다. 스토어 등록은 공개 상태다(오너 확인, 2026-12-06: `play.google.com/store/apps/details?id=com.mangru.solitaire`).
- `assetlinks.json`에는 스토어 빌드와 로컬 테스트 빌드의 서명 키 지문을 넣는다. (세부 절차는 공개 미러에서 생략)

### 7. 랜딩 페이지 (별도 저장소, 별도 PR)

- Astro 페이지 하나(`src/pages/deeplink/solitaire/play.astro` → `/deeplink/solitaire/play/`). 쿼리의 코드를 읽어 게임 이름과 변형, 코드를 보여 준다. 코드 앞자리 → 게임 이름 표는 페이지에 하드코딩한다.
- 버튼은 하나(`이 판 플레이` / `Play this deal`):
  - Android(UA 판별): 위의 `intent://` 주소로 이동한다.
  - 그 외: `navigator.clipboard.writeText(코드)` 후 itch 페이지를 연다. 안내 한 줄: "게임에서 '코드로 플레이'에 붙여 넣으세요".
- 코드가 없거나 형식이 틀리면 사이트의 게임 페이지(`/games/mangru-solitaire/`, Play와 itch 링크가 다 있음) 링크만 보여 준다(제 판단, 2026-12-07).
- 언어는 `navigator.language`로 한국어와 영어 중에서 고른다. 링크 주소가 하나여야 하므로 `/en` 버전은 두지 않는다.
- `assetlinks.json`은 랜딩 페이지와 같은 사이트에 올리고, 배포 뒤 Google 쪽에서 보이는지 확인한다. (세부 절차는 공개 미러에서 생략)

### 8. 클립보드 코드 인식 개선

- `ClipboardGameCodeReader`가 클립보드 문자열 안에서 코드 패턴(`[A-Z0-9]{3}-[0-9A-F]{8}`, 대소문자 무시)을 찾아 첫 번째 유효 코드를 돌려주게 한다. 공유글 전체를 붙여 넣어도 동작한다.

## 예외 상황 정리

| 상황 | 동작 |
|---|---|
| 앱 꺼짐 → 링크 | 동의 → Login → 로비에서 처리 |
| 로비에 있을 때 링크 | 바로 처리 (모달이 떠 있어도 확인 창을 위에 띄움) |
| 일반·Daily·보드 게임 중 링크 | 저장된 상태로 로비 복귀 → 처리. Daily는 다른 슬롯이라 확인 창이 뜨지 않음 |
| 승리 패널·Daily 결과 화면에서 링크 | 로비 복귀 → 처리 |
| 씬 전환 중 링크 | 전환 끝난 뒤 처리 |
| 같은 링크를 실행 중에 다시 탭 | 다시 처리 |
| 앱이 죽은 뒤 최근 앱에서 재실행(예전 intent 재전달) | 콜드 스타트 URL이 PlayerPrefs의 값과 같으면 무시 |
| 모르는 코드·`c` 없음 | 지금 화면에서 "앱을 업데이트하세요" 토스트. 게임 중이어도 나가지 않음 |
| 디코드는 되지만 로비에 타일이 없는 게임·변형 | 저장된 상태로 로비 복귀 → 로비에서 "앱을 업데이트하세요" 토스트. 플레이 가능 여부는 로비만 판단할 수 있다(2026-12-09 오너 결정: 현행 유지) |
| `/deeplink/solitaire/play/`가 아닌 경로 | 무시 |
| 앱 미설치 Android | Play 스토어. 설치 후 코드는 이어지지 않음 (후속 작업) |
| iOS·PC | 코드 복사 → itch → "코드로 플레이" |
| 카카오톡·X 인앱 브라우저 | App Link가 안 열릴 수 있음 → 랜딩 페이지 버튼(사용자 탭)의 `intent://`로 연다. 실기기 테스트 필요 |

## 검증

- **EditMode 테스트**
  - `DeepLinkService`: URL 파싱, 디코드 실패, 재전달 무시, `Consume`
  - `ChallengeShareTextBuilder`: 카드·보드, 되돌리기 0
  - `ClipboardGameCodeReader`: 공유글 전체에서 코드 추출
  - **고정 딜 테스트:** 대표 코드 몇 개가 정해진 첫 배치를 만드는지 검사. 딜 알고리즘이 바뀌면 예전 링크가 다른 판을 보여 주는 것을 잡는다. `GameCode`에 버전 필드를 넣는 대신 이 테스트로 막는다.
- **Editor 확인:** 로비 확인 창 세 갈래, Ingame → 로비 복귀 후 스냅샷 유지, 패배 기록 없음
- **실기기(Android):** `adb shell am start -a android.intent.action.VIEW -d "https://www.mangru.dev/deeplink/solitaire/play/?c=…"`로 콜드·웜 스타트 확인. App Link 검증은 `adb shell pm get-app-links com.mangru.solitaire`. 카카오톡과 X에서 링크를 탭해 본다.
- **itch WebGL 확인 (구현 전 먼저):** 프로젝트에 jslib가 없다. 실제 itch 빌드에서 확인할 것:
  - (1) Daily [복사]가 시스템 클립보드에 들어가는지
  - (2) "코드로 플레이" 입력란에 붙여넣기가 되는지
  - (3) 클립보드 자동 읽기가 되는지
  - (4) X 버튼 팝업이 막히지 않는지

  이 확인은 구현 계획의 첫 작업이다. 실패한 항목은 jslib로 고치는 작업을 범위에 넣는다(제 판단). 3안 웹 경로가 이 항목들에 의존하기 때문이다. WebGL에서 버튼을 숨기는 방법은 택하지 않는다. 구체적으로는 다음과 같다.
  - (1) 복사: `document.execCommand('copy')`와 1회용 `copy` 리스너. itch iframe의 `allow` 목록에 `clipboard-write`가 없어 `navigator.clipboard.writeText`는 막힌다(2026-12-07 두 출처 harness로 확인: 클릭 후 1.5초까지 성공, 6초 뒤 실패)
  - (4) X 공유: 클릭 이벤트 안에서 `window.open`
  - (2)·(3) 붙여넣기와 읽기: 입력란의 붙여넣기 이벤트에서 텍스트를 받는다. 자동 읽기는 권한 팝업이 뜨므로 WebGL에서는 끈다.

### itch WebGL 확인 결과 (2026-12-07, PC Chrome, itch 페이지 iframe 안, v0.0.19)

| 항목 | 결과 | 방법 |
|---|---|---|
| (1) 게임 안 [복사] → 시스템 클립보드 | **실패** | 설정의 ID 복사 버튼을 눌러도 시스템 클립보드는 그대로였다. 지금 웹의 Daily [복사]도 같은 경로라 같이 깨져 있다 |
| (2) "코드로 플레이" 입력란에 붙여넣기(Cmd+V) | 성공 | 페이지 밖에서 복사한 `KLO-00000001`이 입력란에 들어갔다 |
| (3) 클립보드 자동 읽기(입력란 미리 채우기) | 실패 | 입력란이 비어 있었다(예상대로) |
| (4) 게임 안 버튼으로 외부 링크 열기(`Application.OpenURL`) | 성공 | 동의 화면의 개인정보 처리방침 링크가 새 탭으로 열렸다(팝업 차단 없음) |

휴대폰 브라우저는 확인하지 못했다. Task 13 실기기 확인으로 넘긴다. 결론: Task 12에서 (1) 복사만 jslib로 고친다. (3)은 WebGL에서 자동 읽기를 끈다. (2)와 (4)는 손대지 않는다.

Task 12 확인(2026-12-07): 로컬 WebGL 빌드를 itch와 같은 `allow` 목록의 다른 출처 iframe에 띄우고 설정의 ID 복사를 눌렀다. 시스템 클립보드에 화면의 ID가 들어갔다(Edge/Chromium). Safari·Firefox·휴대폰 브라우저는 Task 13에서 확인한다.

## 빌더에게 맡기는 것

- 클래스와 파일 이름, 확인 창 base prefab을 일반화하는 방식, 승리 패널 버튼 배치(Daily 패널과 맞춤)
- 게임 이름 번역 문자열을 어디서 재사용할지
- 랜딩 페이지 디자인 세부(2026-12-07 오너 결정: 게임 펠트·금색 대신 브랜드 사이트의 보라 톤과 라이트·다크 토큰을 따른다)
