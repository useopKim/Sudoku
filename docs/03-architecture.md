# 03. 아키텍처 · 폴더 · 스크립트 구조

[← README](../README.md)

## 1. 설계 원칙
1. **Core(순수 C#) ↔ Unity 분리**: 퍼즐 로직은 `UnityEngine` 비의존 → EditMode 테스트, 스레드 생성 가능
2. **단방향 흐름**: 입력 → `GameSession`(모델 변경) → 이벤트 → View 갱신
3. **서비스는 인터페이스 뒤에**: `IAdService`, `IGameServices`, `ISaveService` → 에디터/오프라인용 Mock 교체
4. **매 입력은 Command**: Undo/Redo, 저장 복원, 리플레이 모두 동일 구조

## 2. 폴더 구조 (구현 반영본)

```text
Assets/_Project/
├── Editor
│   ├── GameScreenBuilder.cs
│   ├── LanguageSetup.cs
│   ├── LobbyScreenBuilder.cs
│   ├── PopupBuilder.cs
│   ├── Sudoku.Editor.asmdef
│   ├── SudokuProjectBuilder.cs
│   ├── SudokuStyler.cs
│   ├── UiKit.cs
│   ├── UiSprites.cs
│   ├── UiStyle.cs
│   └── UiValidator.cs
├── Resources
│   └── Localization
│       ├── en.json
│       ├── ja.json
│       ├── ko.json
│       └── zh.json
├── Scripts
│   ├── Core
│   │   ├── Board
│   │   │   ├── Difficulty.cs
│   │   │   ├── Geo.cs
│   │   │   ├── Grid.cs
│   │   │   └── PlayBoard.cs
│   │   ├── Commands
│   │   │   └── Commands.cs
│   │   ├── Generator
│   │   │   ├── DeterministicRng.cs
│   │   │   └── SudokuGenerator.cs
│   │   ├── Solver
│   │   │   ├── HintFinder.cs
│   │   │   ├── SudokuSolver.cs
│   │   │   └── TechniqueSolver.cs
│   │   └── Sudoku.Core.asmdef
│   ├── Game
│   │   ├── Abstractions
│   │   │   └── Services.cs
│   │   ├── Data
│   │   │   ├── BalanceConfig.cs
│   │   │   ├── BalanceConfigAsset.cs
│   │   │   ├── GameSnapshot.cs
│   │   │   └── UserProgressData.cs
│   │   ├── AutoCompleteService.cs
│   │   ├── CloudMerge.cs
│   │   ├── DailyCalendar.cs
│   │   ├── DailyChallenge.cs
│   │   ├── ExpCalculator.cs
│   │   ├── GameContext.cs
│   │   ├── GameFlow.cs
│   │   ├── GameSession.cs
│   │   ├── PuzzlePool.cs
│   │   ├── Sudoku.Game.asmdef
│   │   └── ThemeRules.cs
│   ├── Services
│   │   ├── Ads
│   │   │   ├── AdIds.cs
│   │   │   ├── AdMobService.cs
│   │   │   ├── AdPolicy.cs
│   │   │   └── MockAdService.cs
│   │   ├── Analytics
│   │   │   └── AnalyticsService.cs
│   │   ├── Audio
│   │   │   └── FeedbackService.cs
│   │   ├── Games
│   │   │   ├── GameServices.cs
│   │   │   └── GpgsService.cs
│   │   ├── Iap
│   │   │   └── IapService.cs
│   │   ├── Save
│   │   │   └── LocalSaveService.cs
│   │   ├── Bootstrap.cs
│   │   └── Sudoku.Services.asmdef
│   └── UI
│       ├── Common
│       │   ├── Blocker.cs
│       │   ├── ConfirmPopup.cs
│       │   ├── Loc.cs
│       │   ├── LocalizedText.cs
│       │   ├── ThemeData.cs
│       │   ├── ThemeManager.cs
│       │   └── Toast.cs
│       ├── Core
│       │   ├── PanelBase.cs
│       │   ├── SafeAreaFitter.cs
│       │   └── UIManager.cs
│       ├── Game
│       │   ├── AutoCompleteButton.cs
│       │   ├── BoardView.cs
│       │   ├── CellView.cs
│       │   ├── GamePanel.cs
│       │   ├── HintBubble.cs
│       │   ├── HintText.cs
│       │   ├── HudView.cs
│       │   ├── KeypadView.cs
│       │   ├── PausePopup.cs
│       │   └── ToolbarView.cs
│       ├── Lobby
│       │   ├── DailyCard.cs
│       │   ├── DifficultyPopup.cs
│       │   └── LobbyPanel.cs
│       ├── Meta
│       │   ├── CalendarDayView.cs
│       │   ├── CalendarPopup.cs
│       │   ├── SettingsPopup.cs
│       │   ├── StatsPopup.cs
│       │   ├── ThemeItemView.cs
│       │   ├── ThemePopup.cs
│       │   └── TutorialPopup.cs
│       ├── Result
│       │   ├── LevelUpPopup.cs
│       │   ├── ResultPopup.cs
│       │   └── RevivePopup.cs
│       └── Sudoku.UI.asmdef
└── Tests
    └── EditMode
        ├── CoreTests.cs
        ├── FeatureTests.cs
        ├── GameTests.cs
        ├── LocalizationTests.cs
        ├── ScriptNamingTests.cs
        ├── StyleTests.cs
        └── Sudoku.Tests.EditMode.asmdef
```

### 구현 시 문서 초안 대비 변경점
| 변경 | 이유 |
| :-- | :-- |
| 서비스 **인터페이스**(`ISaveService`, `IGameServices`, `IAdService` …)를 `Game/Abstractions/`로 이동 | `GameFlow`(Game)가 인터페이스를 쓰고, 구현(Services)은 Game을 참조 → 인터페이스가 Services에 있으면 asmdef 순환 참조 |
| `AppContext` → **`GameContext`** | `System.AppContext`와 이름 충돌(CS0104) |
| `CloudMerge`를 Services → **Game** | `GameFlow`(로그인 직후 병합)와 `GpgsService`(충돌 콜백)가 모두 사용하는 순수 로직 |
| `PlayBoard`를 Game → **Core** | 명령(Command)이 보드를 조작하므로 Core 내부에 있어야 Unity 비의존 유지 |
| `Blocker`를 `Toast.cs`에서 `Blocker.cs`로, `LocalizedText`를 `Loc.cs`에서 `LocalizedText.cs`로 분리 | MonoBehaviour는 **클래스 이름 = 파일 이름**이어야 씬이 스크립트를 찾는다(어긋나면 "referenced script (Unknown) is missing"). `ScriptNamingTests`가 자동 점검 |
| `ReviveePopup` → `RevivePopup`, 추가: `PausePopup`, `ConfirmPopup`, `SettingsPopup`, `StatsPopup`, `ThemeData`, `Loc`, `PuzzlePool`, `BalanceConfig(+Asset)` | 일시정지/확인/설정 팝업 및 현지화·밸런스 분리 |
| Meta: `ThemePanel`/`CalendarPanel`/`TutorialPanel` → **`ThemePopup`/`CalendarPopup`/`TutorialPopup`** (패널이 아닌 팝업), 추가: `ThemeManager`, `ThemeRules`, `DailyCalendar`, `HintBubble`, `HintText` | 로비 위에 겹쳐 열리는 보조 화면이라 팝업 스택으로 처리 |

### asmdef 참조 방향 (구현 반영)
```text
Sudoku.Core  ←  Sudoku.Game  ←  Sudoku.UI  (+ Unity.TextMeshPro, UnityEngine.UI)
                    ↑
              Sudoku.Services  (구현체 + Bootstrap)
Sudoku.Tests.EditMode → Core, Game, Services
Sudoku.Editor (Editor 전용: 씬/프리팹 자동 생성) → Core, Game, Services, UI, TMP, ugui
```
- `UI`는 `Services`를 참조하지 않는다 (`GameContext.Current`의 인터페이스만 사용).
- `Services`가 `Bootstrap`으로 모든 구현을 조립한다 (UI 씬은 Boot → Main 순서로만 로드).

## 3. 스크립트 책임 요약

| 스크립트 | 책임 | 핵심 API |
| :-- | :-- | :-- |
| `SudokuGenerator` | 퍼즐 생성(유일해·등급 보장) | `Puzzle Generate(Difficulty d, DeterministicRng rng)` |
| `TechniqueSolver` | 기법 기반 풀이/등급 | `SolveResult Solve(Grid g)` → 사용 기법 집합 |
| `HintFinder` | 다음 수 + 설명 | `Hint? Find(Grid g, Candidates c, int? selected)` |
| `GameSession` | 상태 + 규칙 | `Place(idx,n)`, `ToggleNote(idx,n)`, `Undo()`, 이벤트 `OnCellChanged/OnMistake/OnCompleted` |
| `AutoCompleteService` | 조건 판정/시퀀스 | `bool CanAutoComplete(session)`, `IEnumerable<(int idx,int n)> Plan(session)` |
| `ExpCalculator` | EXP/레벨/등급 | `int Calc(result)`, `LevelInfo FromTotal(long exp)` |
| `GameFlow` | 화면/상태 전환 | `Start(Difficulty)`, `Resume()`, `Finish(result)` |
| `BoardView` | 81셀 생성/갱신 | `Bind(GameSession)` 이벤트 구독, 변경 셀만 갱신 |
| `ISaveService` (Game/Abstractions) | 로컬 저장 | `Load<T>()`, `Save<T>()`(원자적), `SaveSnapshot()` |
| `IGameServices` | 로그인/업적/순위/클라우드 | `SignIn`, `Unlock`, `Increment`, `Submit`, `Load/SaveCloud` |
| `IAdService` | 광고 | `ShowRewarded(placement, cb)`, `TryShowInterstitial()`, `Banner` |

## 4. 상태 머신

```text
Boot ─(서비스 초기화·동의·로드)→ Lobby
Lobby ─Start/Resume/Daily→ Playing
Playing ⇄ Paused (일시정지/백그라운드)
Playing ─하트0→ GameOver ─부활(광고)→ Playing
Playing ─완성/자동완성→ Result
GameOver/Result ─→ Lobby | Playing(새 게임)
```
- 전환 시 `Save()` 호출 지점: **입력 직후(스냅샷), Paused 진입, Result 확정, OnApplicationPause(true)**

## 5. 데이터 흐름 (한 번의 숫자 입력)

```text
KeypadView.OnClick(n)
 → GamePanel → session.Execute(new PlaceNumberCommand(sel, n, noteMode))
   → 검증(정답 비교) → 모델 변경 → 이벤트 OnCellChanged(idx)
     → BoardView.Refresh(idx)  (+ 같은 행/열/박스 메모 갱신)
     → HudView(하트/남은 숫자), AutoCompleteButton.Refresh
   → snapshotDirty = true → (디바운스 0.5s) ISaveService.SaveSnapshot()
```

## 6. 부팅 순서 (`Boot.unity`)

```text
1. ISaveService.Load()                    # 로컬 데이터 먼저 (UI 즉시 가능)
2. Localization/Theme 적용
3. ConsentService.Gather()                # UMP 동의 (필요 시 폼)
4. MobileAds.Initialize()  (동의 이후)     # 보상형/전면 프리로드
5. GPGS 자동 로그인 (비동기, 실패해도 진행)
6. Firebase/Analytics 초기화
7. Main.unity 로드 → LobbyPanel
```
- 3→4 순서 준수: 동의 확인 전 광고 요청 금지
- 5는 UI를 막지 않음 (로그인 완료 시 이벤트로 닉네임/업적 UI 갱신)

## 7. 코딩 컨벤션
- 네임스페이스: `Sudoku.Core`, `Sudoku.Game`, `Sudoku.UI`, `Sudoku.Services`
- `Find`/`GetComponent` Update 호출 금지, 참조는 `[SerializeField]`
- 프레임 단위 문자열 할당 금지 (`"1".."9"` 캐시 테이블)
- 비동기: 생성기는 `Task.Run`(스레드) → 결과는 메인 스레드에서 적용 (`UnityMainThreadDispatcher` 또는 `Awaitable`)
- 모든 외부 SDK 호출은 서비스 계층 안에서만 (UI에서 SDK 직접 호출 금지)
