# 03. 아키텍처 · 폴더 · 스크립트 구조

[← README](../README.md)

## 1. 설계 원칙
1. **Core(순수 C#) ↔ Unity 분리**: 퍼즐 로직은 `UnityEngine` 비의존 → EditMode 테스트, 스레드 생성 가능
2. **단방향 흐름**: 입력 → `GameSession`(모델 변경) → 이벤트 → View 갱신
3. **서비스는 인터페이스 뒤에**: `IAdService`, `IGameServices`, `ISaveService` → 에디터/오프라인용 Mock 교체
4. **매 입력은 Command**: Undo/Redo, 저장 복원, 리플레이 모두 동일 구조

## 2. 폴더 구조 (확정안)

```text
Assets/
├── _Project/
│   ├── Scenes/
│   │   ├── Boot.unity                 # 서비스 초기화 → Main 로드
│   │   └── Main.unity                 # 패널 전환 단일 씬
│   ├── Scripts/
│   │   ├── Core/                      # Sudoku.Core.asmdef (noEngineReferences)
│   │   │   ├── Board/
│   │   │   │   ├── Grid.cs            # int[81] 값 + 불변 헬퍼(행/열/박스 인덱스 테이블)
│   │   │   │   ├── Candidates.cs      # ushort[81] 후보 비트마스크
│   │   │   │   └── Difficulty.cs      # enum + 난이도 파라미터
│   │   │   ├── Solver/
│   │   │   │   ├── SudokuSolver.cs    # 백트래킹(MRV) + 해 개수 카운트(최대 2)
│   │   │   │   ├── TechniqueSolver.cs # 싱글/페어/X-Wing... 사람 방식 풀이 + 사용 기법 기록
│   │   │   │   └── HintFinder.cs      # 가장 쉬운 다음 수 + 기법 이름
│   │   │   ├── Generator/
│   │   │   │   ├── SudokuGenerator.cs # 완성판 생성 → 칸 제거 → 유일해·등급 검증
│   │   │   │   ├── DifficultyGrader.cs
│   │   │   │   └── DeterministicRng.cs# xorshift 등 플랫폼 독립 난수 (오늘의 도전)
│   │   │   └── Commands/
│   │   │       ├── ICommand.cs
│   │   │       └── PlaceNumber/ToggleNote/Erase/UseHint Command
│   │   ├── Game/                      # Sudoku.Game.asmdef
│   │   │   ├── GameSession.cs         # 현재 판 상태(보드/메모/하트/시간/힌트) + 이벤트
│   │   │   ├── GameFlow.cs            # 상태 머신: Boot→Lobby→Playing→Paused→Result
│   │   │   ├── AutoCompleteService.cs # 조건 판정 + 실행 시퀀스 데이터
│   │   │   ├── ExpCalculator.cs       # EXP/레벨/등급 순수 계산
│   │   │   ├── DailyChallenge.cs      # 날짜 → 시드 → 퍼즐, 완료 기록
│   │   │   └── Data/
│   │   │       ├── UserProgressData.cs   # 영구 데이터(JSON)
│   │   │       ├── GameSnapshot.cs       # 진행 중 판 저장용
│   │   │       └── SettingsData.cs
│   │   ├── UI/                        # Sudoku.UI.asmdef
│   │   │   ├── Core/ UIManager.cs, PanelBase.cs, PopupBase.cs, SafeAreaFitter.cs
│   │   │   ├── Lobby/ LobbyPanel.cs, DifficultyPopup.cs, DailyCard.cs
│   │   │   ├── Game/  GamePanel.cs, BoardView.cs, CellView.cs, KeypadView.cs,
│   │   │   │          ToolbarView.cs, HudView.cs, AutoCompleteButton.cs
│   │   │   ├── Result/ ResultPopup.cs, ReviveePopup.cs, LevelUpPopup.cs
│   │   │   ├── Meta/  StatsPanel.cs, ThemePanel.cs, SettingsPanel.cs, CalendarPanel.cs
│   │   │   └── Common/ Toast.cs, Blocker.cs, LocalizedText.cs
│   │   └── Services/                  # Sudoku.Services.asmdef
│   │       ├── Save/    ISaveService.cs, LocalSaveService.cs, CloudMerge.cs
│   │       ├── Games/   IGameServices.cs, GpgsService.cs, MockGameServices.cs
│   │       ├── Ads/     IAdService.cs, AdMobService.cs, ConsentService.cs, AdPolicy.cs
│   │       ├── Iap/     IapService.cs (광고 제거)
│   │       ├── Audio/   AudioService.cs, HapticService.cs
│   │       ├── Analytics/ AnalyticsService.cs (Firebase)
│   │       └── Bootstrap.cs           # 서비스 생성/주입, DontDestroyOnLoad
│   ├── Prefabs/       SudokuCell, Panels, Popups, Toast
│   ├── Themes/        ThemeData(ScriptableObject) × N
│   ├── Localization/  ko.json / en.json (또는 Unity Localization)
│   ├── Art/ Audio/ Fonts/
│   └── Tests/EditMode/  SolverTests, GeneratorTests, ExpTests, MergeTests
├── Plugins/Android/ (AndroidManifest, gradle 템플릿)
├── GooglePlayGames/ · GoogleMobileAds/ · ExternalDependencyManager/
└── StreamingAssets/  (선택: 사전 생성 퍼즐 풀 puzzles_*.txt)
```

### asmdef 참조 방향
```text
Core  ←  Game  ←  UI
  ↖       ↑       ↗
      Services
```
- `Core`는 아무것도 참조하지 않음 (`Auto Referenced` 끔, `No Engine References` 체크)
- `UI` → `Game`, `Services(인터페이스)`; `Services` → `Game`
- `Tests.EditMode` → `Core`, `Game`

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
| `ISaveService` | 로컬 저장 | `Load<T>()`, `Save<T>()`(원자적), `SaveSnapshot()` |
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
