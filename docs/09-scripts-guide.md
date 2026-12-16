# 09. 구현 스크립트 적용 가이드

[← README](../README.md)

`Assets/_Project/` 아래에 [03-architecture.md](03-architecture.md) 구조대로 구현한 C# 스크립트입니다. Unity 프로젝트의 `Assets/` 폴더에 그대로 복사하면 됩니다.

## 1. 검증 상태

| 영역 | 검증 방법 | 결과 |
| :-- | :-- | :-- |
| Core / Game (순수 C#) | .NET 8 콘솔에서 실제 실행, EditMode 테스트 38개를 NUnit 스텁 러너로 실행. 난이도별 퍼즐 100판 생성 검증(유일해 100%) | **38/38 통과** |
| Services / UI | Unity API를 스텁으로 대체해 전체 컴파일 + `Loc` 키 자동 검증(코드의 정적 키 36개가 ko/en JSON에 모두 존재) | 컴파일 성공 (Unity 에디터에서는 실행 안 해봄) |
| **에디터 빌더** (`Assets/_Project/Editor`) | 동작형 Unity 스텁에서 끝까지 실행: 씬 2개·오브젝트 296개·프리팹 3개·테마 5개 생성, `[SerializeField]` 전부 연결(미연결 0건). 필드명/타입 오류를 일부러 넣어 검증기가 잡아내는지 음성 테스트 확인. 좌표로 와이어프레임을 그려 겹침·넘침 점검(경고 0건) | 로직 검증 완료, **실제 Unity에서의 첫 실행은 직접 확인 필요** |
| `AdMobService`, `ConsentService`, `GpgsService`, Firebase | 플러그인 API 문서 기준으로 작성, **플러그인 없이는 컴파일 검증 불가** | 미검증 → 아래 §3 주의 참고 |

> Unity 에디터에서 처음 열 때 플러그인 버전 차이로 컴파일 오류가 날 수 있는 곳은 위 3개 파일뿐입니다 (스크립팅 심볼로 격리되어 있어 심볼을 켜기 전에는 컴파일에 포함되지 않음).

## 2. 적용 순서 (화면 자동 생성)

화면을 손으로 만들 필요가 없습니다. **에디터 메뉴 한 번**으로 Boot/Main 씬, 프리팹, 테마, 밸런스 에셋을 만들고 모든 연결을 끝냅니다. 만들어질 화면은 [ui-wireframe.html](ui-wireframe.html)에서 미리 볼 수 있습니다.

1. `Assets/_Project/` 복사 → 패키지 확인: **TextMeshPro, Unity UI(ugui), Test Framework** (Package Manager)
2. **TMP Essential Resources 임포트**: `Window > TextMeshPro > Import TMP Essential Resources` (없으면 빌더가 안내 메시지와 함께 중단)
3. **한글 폰트 만들기 (중요)**: TMP 기본 폰트에는 한글이 없어 □로 보입니다.
   - 한글 TTF 준비 (예: Noto Sans KR, 나눔고딕 — 둘 다 무료 상용 가능 라이선스인지 확인)
   - `Window > TextMeshPro > Font Asset Creator` → Source Font File 지정 → **Atlas Population Mode = Dynamic**, Multi Atlas Textures 체크 → Generate → Save
   - 저장 경로: `Assets/_Project/Fonts/KoreanFont SDF.asset` (이 이름/경로면 빌더가 모든 텍스트에 자동 적용)
4. **(처음 한 번만)** 메뉴 **`Sudoku > 1. Build All`** 실행 → 완료 대화상자에 "연결 점검 통과"가 뜨면 성공
5. `Project Settings > Player > Active Input Handling` 을 **Both** (또는 Input Manager(Old))로 설정 (UI 입력/뒤로가기에 구 Input 사용)
6. `Scenes/Boot.unity` 를 열고 Play → Mock 광고/GPGS로 전체 흐름이 동작
7. Test Runner → EditMode → 전체 실행 (생성기 테스트는 수 초 소요)
8. 플러그인 임포트 후 §3의 심볼 활성화

> **Build All은 처음 한 번만 사용하세요.** 같은 경로의 씬을 새로 만들어 직접 연결한 내용이 사라집니다(실행 전 확인창 + `Scenes/Backup` 자동 백업). 이후 디자인/값 수정은 **`3. Apply Style`**(연결 유지)로 합니다 → [10-ui-style.md](10-ui-style.md). 한글 폰트를 나중에 만든 경우에는 폰트 에셋 저장 후 Text 의 Font Asset 만 교체하면 됩니다(Build All 재실행 불필요).
> `Sudoku > 2. Validate Current Scene` 은 열려 있는 씬에서 **비어 있는 [SerializeField] 연결**을 찾아 Console에 표시합니다 (수동 편집 후 점검용).

### 빌더가 만드는 것
| 종류 | 경로 | 내용 |
| :-- | :-- | :-- |
| 씬 | `Scenes/Boot.unity`, `Scenes/Main.unity` | 카메라/EventSystem/Canvas(1080×1920 기준, Expand)/SafeArea/로비/게임/팝업 11종/토스트/블로커/UIManager/ThemeManager. Build Settings에 Boot(0), Main(1) 자동 등록 |
| 프리팹 | `Prefabs/SudokuCell`, `ThemeItem`, `CalendarDay` | 셀(TMP 2개), 테마 카드, 달력 날짜 |
| 테마 | `Themes/Theme_light·dark·pastel·wood·hanji.asset` | 팔레트 5종 (색은 에셋에서 자유롭게 수정) |
| 밸런스 | `Data/BalanceConfig.asset` | `BalanceSettings` 기본값 |

### 빌더가 못 하는 것 (직접 해야 함)
- **한글 폰트 에셋** 제작 (위 3번), 효과음 클립(`Resources/Audio/sfx_*`), 튜토리얼 일러스트(플레이스홀더 박스를 교체), 앱 아이콘/스플래시
- 색/폰트 크기 등 **디자인 다듬기**: 생성 결과는 기능 중심의 기본 디자인이다. 버튼 이미지/아이콘을 바꾸고 싶으면 씬에서 `Image.sprite`만 교체하면 되고, 연결은 유지된다.
- 레이아웃을 크게 바꾸려면 `Editor/*ScreenBuilder.cs`의 좌표를 수정하고 Build All을 다시 실행하는 편이 빠르다.

## 3. 스크립팅 심볼 · 플러그인 연결

| 심볼 | 활성화 시 | 선행 작업 |
| :-- | :-- | :-- |
| `SUDOKU_ADMOB` | `AdMobService`, `ConsentService`(UMP) 사용 | Google Mobile Ads Unity Plugin 임포트, AdMob 앱 ID 설정, `AdIds.cs` 실광고 ID 교체 |
| `SUDOKU_GPGS` | `GpgsService` 사용 | GPGS 플러그인 임포트, Android Setup 리소스 입력, `GpgsIds.cs`의 `REPLACE_*` 교체 |
| `SUDOKU_FIREBASE` | `AnalyticsService`가 Firebase로 전송 (없으면 콘솔 로그) | Firebase Analytics 패키지 |

- `Bootstrap`은 **에디터에서는 항상 Mock**(`MockAdService`, `MockGameServices`)을 쓰고, 기기 빌드에서만 심볼에 따라 실제 구현을 선택합니다.
- **asmdef 주의:** 플러그인이 자체 asmdef를 제공하면 `Sudoku.Services.asmdef`의 `references`에 해당 어셈블리 이름(예: `GoogleMobileAds`)을 추가해야 합니다. 플러그인이 asmdef 없이 `Assembly-CSharp`에 들어가면 asmdef 어셈블리에서 보이지 않습니다 → 그 경우 플러그인 폴더에 asmdef를 만들거나 어셈블리 이름을 확인해 연결하세요.
- 광고 단위 ID는 `DEVELOPMENT_BUILD` / 에디터에서는 Google 공식 테스트 ID, 릴리스 빌드에서는 `AdIds`의 `REPLACE` 값이 쓰입니다. **교체하지 않은 채 릴리스 빌드를 올리지 마세요.**
- Android Manifest: `INTERNET`, `ACCESS_NETWORK_STATE`, `com.google.android.gms.permission.AD_ID`, `VIBRATE`, AdMob `APPLICATION_ID` meta-data.

## 4. 씬 구성 (참고: 빌더가 만드는 구조 / 수동 제작·수정 시)

### 4.1 Boot.unity
| 오브젝트 | 컴포넌트 | 연결 |
| :-- | :-- | :-- |
| `Bootstrap` | `Bootstrap` | `balanceAsset` = `BalanceConfigAsset`(Create → Sudoku → Balance Config), `mainScene` = `"Main"` |
- Build Settings에 Boot(0), Main(1) 순서로 등록. Main을 직접 실행하면 `UIManager`가 자동으로 Boot를 로드합니다.

### 4.2 Main.unity
```text
Canvas (Scale With Screen Size 1080×1920, Match 0.5)
├── SafeAreaRoot            [SafeAreaFitter]
│   ├── LobbyPanel          [CanvasGroup, LobbyPanel]
│   │   ├── DailyCard       [Button, DailyCard]
│   │   └── Theme/Calendar 버튼 (LobbyPanel.theme / calendar, 선택)
│   └── GamePanel           [CanvasGroup, GamePanel]
│       └── ContentRoot     (stretch. 하단 inset을 배너 높이만큼 올려 광고와 겹침 방지) ─ 아래 요소 전부 이 아래에 둔다
│       ├── Hud             [HudView]
│       ├── Board           [BoardView]  └ Grid (RectTransform + GridLayoutGroup, 정사각형: AspectRatioFitter 1:1)
│       ├── AutoCompleteBtn [Button, AutoCompleteButton]
│       ├── HintBubble      [HintBubble]  (말풍선 root 오브젝트는 기본 비활성 가능)
│       ├── Toolbar         [ToolbarView]  (자동 메모 버튼 포함)
│       ├── Keypad          [KeypadView]
│       └── PauseCover      (비활성 상태의 가림 이미지)
├── PopupLayer              (각 팝업은 CanvasGroup + 해당 스크립트)
│   ├── DifficultyPopup / PausePopup / RevivePopup / ResultPopup
│   ├── LevelUpPopup / ConfirmPopup / SettingsPopup / StatsPopup
│   ├── ThemePopup / CalendarPopup / TutorialPopup
├── ToastLayer              [CanvasGroup, Toast]
├── BlockerLayer            [CanvasGroup, Blocker]   (전체 화면 반투명 이미지 + 스피너)
├── ThemeManager (빈 오브젝트) [ThemeManager]  themes = ThemeData 5종(light, dark, pastel, wood, hanji)
└── UIManager (빈 오브젝트) [UIManager]  panels = {LobbyPanel, GamePanel}, popups = {위 팝업 11개}
EventSystem
```
- 모든 팝업/패널은 **GameObject를 활성 상태로 둡니다** (`PanelBase`가 알파·레이캐스트로 숨김 처리 → 이벤트 구독이 유지됨).
- 팝업은 `PopupLayer` 안에서 마지막 순서가 위에 그려집니다 (`Show()`가 `SetAsLastSibling` 호출).
- `GamePanel.canvas` = 루트 Canvas, `contentRoot` = ContentRoot (배너가 뜨면 `offsetMin.y`가 배너 높이만큼 올라간다).

### 4.3 `SudokuCell.prefab`
```text
SudokuCell  [Image(raycast ON, 투명 가능), CellView]
├── Bg      Image          → CellView.bg   (SudokuCell 자신의 Image를 써도 됨)
├── Value   TMP_Text       → CellView.value  (중앙 정렬, Bold, Auto Size OFF)
└── Notes   TMP_Text       → CellView.notes  (Rich Text ON, 3줄, 작은 글자, Raycast Target OFF)
```
- `BoardView`: `grid`(GridLayoutGroup 오브젝트), `cellPrefab`, `theme`(ThemeData 에셋: Create → Sudoku → Theme) 연결.
- 셀 크기는 첫 `Bind` 시 `grid.rect.width / 9`로 계산 후 레이아웃 그룹을 끕니다. **Board가 화면에 정사각형으로 배치된 뒤**(AspectRatioFitter) 첫 게임을 시작해야 정확합니다.
- 숫자 TMP는 `Value`와 `Notes` **2개뿐** → 보드 전체 TMP 162개.

### 4.4 주요 SerializeField 연결표
| 스크립트 | 필드 | 연결 대상 |
| :-- | :-- | :-- |
| `KeypadView` | `buttons[9]`, `remainLabels[9]` | 숫자 버튼 1~9, 각 버튼의 남은 개수 TMP |
| `ToolbarView` | `undo, erase, note, hint, autoNotes`, `noteState`, `hintCount`, `hintAdIcon`, `hintRevealMark`, `autoNotesAdIcon` | 도구 버튼, ON/OFF 라벨, 힌트 잔여 TMP, `[AD]` 아이콘, 안내 중 `정답 보기` 표시, 자동 메모 `[AD]` 아이콘 |
| `GamePanel` | `board, keypad, toolbar, hud, autoComplete, hintBubble, pauseCover, contentRoot, canvas` | 게임 화면 구성 요소 |
| `HintBubble` | `root, message, reveal, close` | 말풍선 루트, 문구 TMP, [정답 보기], [닫기] |
| `HudView` | `pause`, `difficulty`, `timer`, `hearts[3]`, `infinite` | 상단 바 요소 |
| `LobbyPanel` | `nickname, levelText, tierText, expText, expBar, tierBadge, tierColors[5], daily, resume, newGame, resumeLabel, settings, achievements, leaderboard, stats, signIn` | 로비 요소 |
| `DifficultyPopup` | `buttons[4]`, `labels[4]` (Easy→Expert 순) | 난이도 카드 4개 |
| `ResultPopup` | `title, stats, expGain, levelText, stars[3], expArea, expBar, doubleExp, newGame, lobby` | 결과 화면 |
| `SettingsPopup` | 토글 8개 + `twoStepHint`(선택) + `privacyOptions, removeAds, close, tutorial`(선택) | 설정 항목 |
| `ThemePopup` | `content`(목록 부모), `itemPrefab`(ThemeItemView), `close` | 테마 목록 |
| `ThemeItemView` | `select, adTrial, title, status, previewBg, previewAccent, lockedOverlay, equippedMark` | 테마 카드 프리팹 |
| `CalendarPopup` | `monthTitle, progress, claimLabel, prev, next, claim, close, grid, dayPrefab` | 달력 (`grid`는 7열 GridLayoutGroup) |
| `CalendarDayView` | `day, stamp, todayMark` | 날짜 셀 프리팹 |
| `TutorialPopup` | `title, body, pageLabel, nextLabel, pageVisuals[](선택), next, skip` | 튜토리얼 |

## 4.5 기기별 해상도 대응 (폴드/태블릿 포함)

**증상:** 해상도를 딱 맞춘 화면은 정상인데 폴드5 등에서 좌우가 잘린다.
**원인:** 레이아웃의 보드·툴바·키패드는 폭 1000~1080 **고정**인데, Canvas Scaler가 `Match 0.5`면 폭이 좁은 화면에서 캔버스 폭이 1080보다 작아진다. (폴드5 커버 904×2316 → 캔버스 폭 약 899 → 보드가 좌우 50씩 잘림. 빌더 좌표 계산으로 재현함)

| 조정 부분 | 이전 | 현재(빌더 반영) | 기존 씬에서 직접 고치려면 |
| :-- | :-- | :-- | :-- |
| **Canvas Scaler** (가장 중요) | Screen Match Mode = Match Width Or Height (0.5) | **Expand** | `Canvas` 선택 → Canvas Scaler → *Screen Match Mode* = **Expand** (이것만으로 좌우 잘림은 해결) |
| 화면 내용 폭 | SafeAreaRoot 전체 폭 기준 (넓은 화면에서 양 끝으로 흩어짐) | LobbyPanel / GamePanel 아래에 **폭 1080 중앙 컬럼**(`Column`, 게임은 `ContentRoot`) | 패널의 자식들을 폭 1080, 가로 중앙 앵커의 RectTransform 아래로 옮김 |
| 세로로 긴 화면(커버 2316 등) | 보드가 위, 툴바가 아래에 붙어 가운데가 휑함 | 보드+말풍선+자동 완성을 `Middle/BoardGroup`으로 묶어 **세로 중앙**, 로비 가운데 블록(`Main/Group`)도 중앙 | 해당 오브젝트들을 `Middle`(상단 170 / 하단 350 inset) 아래 중앙 앵커로 이동 |
| 노치/펀치홀 | `SafeAreaFitter` | 동일 (화면 크기/Safe Area 변경을 매 프레임 감지 → 접기/펼치기 중에도 갱신) | — |
| 팝업 | 고정 크기 창을 중앙 배치 | 동일 (모든 창 높이 ≤ 1440 < 1920 이므로 Expand에서 항상 들어감) | — |

**Expand 모드 결과 (캔버스 크기 / 화면):** 기준폰 1080×1920 → 1080×1920, 폴드5 커버 → 1080×2767(세로 여유), 폴드5 펼침 → 1599×1920(가로 여유). 비교 이미지는 [ui-wireframe.html](ui-wireframe.html) 하단.

**Unity/Android 설정 (확인 필요):**
- `Project Settings > Player > Android > Resolution and Presentation`: Default Orientation = Portrait(또는 Auto Rotation 중 Portrait만 허용). 큰 화면에서 앱을 창/레터박스로 보여줄지는 **Resizable Window 옵션(버전에 따라 위치/유무 다름)** 과 기기 설정에 따라 달라지므로 폴드 펼침 상태에서 직접 확인한다.
- 접기/펼치기 중 해상도가 바뀌어도 Canvas Scaler와 `SafeAreaFitter`가 따라간다. 단 **AdMob 적응형 배너는 생성 시점의 폭**으로 만들어지므로, 펼치기/접기 직후에는 배너가 이전 폭일 수 있다(필요하면 배너를 파기 후 재생성하는 처리를 `AdMobService`에 추가).
- 보드 셀 크기는 보드 폭(1000 고정)에서 계산되므로 화면 크기가 바뀌어도 다시 계산할 필요 없다.

## 5. 리소스

| 경로 | 내용 |
| :-- | :-- |
| `Resources/Localization/ko.json`, `en.json`, `ja.json`, `zh.json` (다국어는 [11-localization.md](11-localization.md)) | **프로젝트에 포함됨(68개 키)**. `{"entries":[{"key":..,"value":..}]}` 형식, 첫 사용 시 설정 언어(기본 ko)로 자동 로드 |
| `Resources/Audio/sfx_tap, sfx_place, sfx_wrong, sfx_complete, sfx_unitdone, sfx_levelup, sfx_hint, sfx_button` | 효과음(`.wav`/`.ogg`). 없으면 무음 |

새 문구를 추가할 때는 코드에서 `Loc.T("key", "기본 한국어")` / `Loc.Fmt("key", "기본 {0}", 값)`을 쓰고 ko/en JSON에 같은 키를 넣으세요. 키가 없으면 코드의 기본 문구가 표시됩니다. 동적 키 접두어: `diff_`, `tier_`, `theme_`, `tech_`, `tut_{n}_`.

## 6. 호출 흐름 (요약)

```text
Boot: Bootstrap ─ 로컬 로드 → 피드백 → (Mock | 실제) 서비스 선택 → UMP 동의(최대 8초) → 광고 Init
                 → GameFlow.Init → GPGS 자동 로그인 → Main 로드
Lobby 새 게임 → DifficultyPopup → GameFlow.StartNewGame → PuzzlePool(없으면 백그라운드 생성) → GameSession
Playing 입력 → GamePanel → GameSession.Input → 이벤트 → BoardView(변경 셀만) / 키패드·도구·자동완성(프레임당 1회)
저장 → CellChanged 후 0.5초 디바운스 · 일시정지 · OnApplicationPause에서 snapshot.json
완료 → GameFlow.CompleteGame(EXP·통계·스트릭·업적·리더보드·클라우드) → ResultPopup
힌트 → RequestHint: 1단계(위치·기법 안내, 힌트 1회 소모) → 같은 버튼으로 2단계(정답 입력). 자동 메모 → RequestAutoNotes(보상형 광고, 판당 1회)
결과 이탈(새 게임/메인) → LeaveResult → 전면 광고 정책(AdPolicy) 통과 시에만 노출
```

## 7. 미구현 · 후속 작업

| 항목 | 상태 |
| :-- | :-- |
| 광고 제거 IAP | `NullIapService`(자리표시자). Unity IAP/Play Billing 연동 필요 |
| Undo 스택 / 안내 중인 힌트 저장 | 의도적 제외 (이어하기 후 Undo 불가, 진행 중이던 힌트 안내는 사라짐) |
| 리더보드 조작 방지 | 증분 상한 검증 미구현 (EXP는 `ExpCalculator`가 계산하므로 로컬 변조에는 취약) |
| 주간 도전 / 알림 / 인앱 리뷰 | 미구현 |
| 한글 폰트 에셋, 튜토리얼 일러스트, 효과음, 아이콘 | 에셋 제작 필요 (테마 5종은 빌더가 생성) |
| 실기기 검증 | AdMob/GPGS/Firebase 연동 코드, 기기별 UI 비율(20:9, 폴더블, 태블릿)은 직접 확인 필요. 빌더는 세로 1080×1920 기준 고정 좌표를 쓴다 |

## 8. 이번 확장 (v2) 변경 요약

| 영역 | 내용 |
| :-- | :-- |
| 엔진 | `XYWing`, `Swordfish` 추가 → Expert 적중률 28% → **100%**, 등급 매핑 개편(Hard ≤ X-Wing, Expert = XY-Wing/Swordfish) |
| 힌트 | `Hint`에 `Placement`/`Unit` 추가, 선택 칸 대상 힌트가 해당 칸이 확정되는 기법을 안내. `GameSession.StartHint/RevealPendingHint`, `GameFlow.RequestHint` 2단계 흐름 |
| 자동 메모 | `AutoNotesCommand`(Undo 가능), `GameSession.FillAutoNotes`, `GameFlow.RequestAutoNotes`(보상형 광고, 판당 1회) |
| 테마 | `ThemeRules`(레벨 해금), `ThemeManager`/`ThemePopup`/`ThemeItemView`, 광고 체험(저장 안 함), `ThemeData` 힌트 색 2종 |
| 달력 | `DailyCalendar`(월 집계/보상 15일·300 EXP), `CalendarPopup`/`CalendarDayView`, `claimedMonths`(클라우드 병합 포함) |
| 튜토리얼 | `TutorialPopup` 5페이지, 첫 실행 자동 표시(`UIManager`), 설정에서 다시 보기 |
| 기타 | 현지화 파일(ko/en) 포함 및 자동 로드, `SettingsData.twoStepHint`, 테스트 12개 추가(총 38개) |
