# 스킨 선택 패널 설계

- **작성일**: 2026-11-29
- **상태**: 구현 완료 (커밋 전)
- **규모**: 작은 기능 — Component 1개 신규, 설정 패널 수정, 프리팹, 번역 키, 테스트
- **선행**: 루비 카드 뒷면 스킨 추가 (스킨 3개가 되며 설정의 스킨 행이 넘침)

## 의도

스킨이 계속 늘어도 깨지지 않는 선택 화면을 만든다. 지금은 스킨 타일이 설정 패널의 한 행 안에 직접 들어가 있어, 세 번째 타일이 줄바꿈되어 아래 행과 겹친다.

## 목표 / 비목표

- **목표**
  - 설정 패널의 스킨 행은 한 줄(현재 스킨 미니 썸네일 + 화살표). 누르면 스킨 패널이 열린다.
  - 스킨 패널은 3열 격자 + 세로 스크롤. 타일을 누르면 즉시 적용되고 패널은 열린 채로 남는다.
  - 타일 아래에 스킨 이름을 보여 준다(한국어·영어).
  - 설정 패널에서 "테이블" 행을 숨긴다.
- **비목표**: 테이블 테마 기능 삭제(서비스·카탈로그·Addressables 그룹은 그대로), 스킨 잠금/구매, 큰 미리보기, 스킨 썸네일의 Addressable 전환.
- **안티 목표**: 스킨 수가 늘 때 레이아웃을 다시 손봐야 하는 구조.

## 접근법

| 안 | 내용 | 트레이드오프 | 결정 |
|---|---|---|---|
| A. 3열 격자 하위 패널 | 라이선스 패널처럼 설정 안에서 여는 하위 패널, 격자 + 스크롤 | 기존 `SkinSelectView`·`SkinTile` 재사용, 작업 최소. 앞면 미리보기 없음 | **채택** (오너 선택) |
| B. 큰 미리보기 + 가로 띠 | 뒷면·앞면을 크게 보고 고름 | 고르기 전 앞면 로드 필요 → 서비스에 미리보기 로드 경로 추가 | 기각 |
| C. 2열 카드형 | 타일마다 뒷면+앞면 | 스킨별 미리보기 이미지 추가 제작 | 기각 |

테이블 행은 "설정에서만 숨기기"(오너 선택): 프리팹에서 행을 비활성화하고 코드는 유지한다. 지금 두 테마가 모두 초록 펠트라 고를 이유가 약하지만, 다른 테마가 생기면 다시 켠다.

## 설계

### Component
- **`Component.Skin.SkinPanelView : ComponentBase`** (신규) — 설정 안에서 여는 하위 패널.
  - 배치는 `SettingPanelView`와 같은 구조: 컴포넌트는 **항상 활성인 루트**에 두고 `panel`은 비활성 자식(Body)을 가리킨다. `ComponentBase`는 `Awake`에서만 주입하므로, 비활성 오브젝트에 컴포넌트를 두면 첫 `Show()` 때 `ISkinService`가 아직 null이라 격자가 비어 버린다(`LicensesPanelView`는 주입이 없어 그 배치가 가능했던 것).
  - `[SerializeField]`: `panel`, `closeButton`, `skinSelectView`.
  - `[Inject]`: `ISkinService`, `IAudioService`. 스킨 선택 → 클릭음 + `SelectSkinAsync`, `CurrentSkinId` → `SetSelected` (지금 `SettingPanelView`에 있는 스킨 배선을 그대로 옮긴다).
  - `Show()`(타일 Build + 선택 표시 후 활성화), `Hide()`, `TriggerBack()`(= `Hide()`).
  - 헤더의 ✕와 기기 뒤로 버튼은 스킨 패널만 닫고 설정으로 돌아간다(라이선스 패널과 같은 동작). kit의 `SheetHeader`에 뒤로 화살표가 없어, 처음 설계의 "‹ 뒤로 + ✕ 전체 닫기"는 kit 관례에 맞춰 ✕ 하나로 줄였다.
- **`SkinTileView`** — `nameText`(TMP) 추가. `Bind(SkinInfo)`에서 `DisplayNameKey`를 지역화해 표시. 지역화 방식은 기존 컴포넌트가 동적 키를 다루는 방식을 따른다(빌더 확인).
- **`SkinSelectView`** — 변경 없음.
- **`SettingPanelView`**
  - `skinSelectView` 필드와 그 배선 제거 → `skinButton`, `currentSkinThumbnail`(Image), `skinPanelView` 추가.
  - `CurrentSkinId` 구독으로 미니 썸네일 갱신(`AvailableSkins`에서 `SkinInfo.Thumbnail` 조회).
  - `Show()`/`Hide()`에서 `skinPanelView.Hide()`. `TriggerBack()`은 변경 없음 — 기기 뒤로 버튼은 코드 분기가 아니라 프리팹의 `BackButtonLayer`로 처리한다(아래).
  - 테이블 관련 필드·배선은 유지(행만 프리팹에서 비활성).

### 프리팹
- `Assets/Prefabs/UI/SettingPanel.prefab`
  - 스킨 행: 타일 컨테이너 제거 → kit `ListGroup` + `ListRow Nav`(라벨 + 미니 썸네일 + 화살표). 버튼은 kit 프리팹에서만 온다는 프리팹 규칙 테스트를 따른다.
  - 테이블 행: `SetActive(false)`.
  - `SkinPanel` 하위 패널 추가: 자체 `BackButtonLayer`가 `SkinPanelView.TriggerBack`을 호출(라이선스 패널과 같은 Inspector 배선 — 스택 최상단 레이어만 동작하므로 스킨 패널이 열려 있으면 그것만 닫힌다). 헤더(카드 스킨, ✕), `ScrollRect` → Content에 `GridLayoutGroup`(Constraint = Fixed Column Count 3) + `ContentSizeFitter`. 인스펙터 설정으로 해결하고 코드로 배치하지 않는다.
- `Assets/Prefabs/Skin/SkinTile.prefab` — 썸네일 아래 이름 텍스트 추가, 선택 표시는 기존 것 유지.

### 팝업 크기 (해상도 대응과 맞춤)
- 해상도 대응 작업이 모든 `CanvasScaler`를 Expand(`m_ScreenMatchMode: 1`, 기준 1080×1920)로 바꾼다. Expand에서는 캔버스가 항상 1080×1920 단위 이상이므로, 기준 단위로 잡은 팝업은 어떤 화면비에서도 잘리지 않는다.
- 그래서 스킨 패널은 **추가 scale 없이(localScale 1)** kit의 `Sheet`(내용 높이에 맞는 짧은 시트)를 쓴다. 처음에는 `Sheet Tall`(화면을 채움)로 만들었으나 타일 3개에 빈 공간이 너무 커서 오너 피드백으로 바꿨다.
- 스크롤 영역에는 `Component.Core.ScrollHeightCap`을 붙인다: 높이 = min(내용 높이, 1200). 타일이 3줄(1044)까지는 패널이 내용에 맞게 커지고, 그 뒤로는 1200에서 멈춰 스크롤된다. uGUI에 "최대 높이" 레이아웃이 없어 이 컴포넌트 하나만 코드로 둔다.
- 격자 타일은 **기준 단위 고정 크기**(208×332, 간격 31, 3열 = 686, 가운데 정렬). 686은 프리팹 테스트가 기준으로 삼는 가장 좁은 시트 폭(966 캔버스)에 맞춘 값이다. 폴드 펼침처럼 넓은 화면에서 Card는 넓어져도 타일은 커지지 않고 가운데에 모인다.
- 1080×1920(폰), 1768×2208(Fold 펼침), 폴드 접힘 비율에서 스크린샷으로 확인한다.

### 번역
- `skin.classic` / `skin.plain` / `skin.rubi` = 클래식 / 플레인 / 루비 (en: Classic / Plain / Rubi).
- 설정 행 라벨은 기존 키 `ui.settings.skin` 재사용, 패널 제목은 "카드 스킨" / "Card Skins" 신규 키. 신규 키는 모두 `UI` 테이블에 추가.
- 타일 이름은 기존 선례대로 직렬화된 `LocalizeStringEvent`에 `new LocalizedString("UI", key)`를 넣고 `RefreshString()` (`AchievementItemView`, `LicenseEntryRow`와 같은 방식).

### 에러 처리
- 스킨 로드 실패는 기존 정책 그대로(예외 전파, 선택 표시는 이전 스킨 유지). 새 fallback 없음.

## 검증

- EditMode: `PanelPrefabTests`/`PanelWiringTests`에 추가 — `SettingPanel` 프리팹의 `skinButton`·`skinPanelView`·`currentSkinThumbnail` 배선, 격자 Constraint = 3열, 테이블 행 비활성, `SkinTile`의 `nameText` 배선. `PanelWiringTests`의 뒤로 버튼 기준 문자열(`"LicensesPanelView.TriggerBack,SettingPanelView.TriggerBack"`)에 `SkinPanelView.TriggerBack` 반영. 신규 번역 키가 ko/en 양쪽에 있는지 확인.
- `uloop compile` 무오류, EditMode 전체 통과.
- 에디터 Play(1080×1920, ko/en): 설정 → 스킨 행 한 줄 → 패널 열림 → 루비 선택 시 즉시 적용·체크 표시·미니 썸네일 갱신 → 뒤로는 설정으로, ✕는 전체 닫힘. Lobby와 Ingame 양쪽에서 스크린샷.

## 빌더 재량

- 타일 크기·간격, 스크롤 영역 높이(기존 패널 kit 수치에 맞춤).
