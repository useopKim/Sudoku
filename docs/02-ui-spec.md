# 02. UI 명세 (UI Spec)

> 이 명세의 화면은 에디터 빌더(`Sudoku > 1. Build All`)가 자동 생성합니다 → [09-scripts-guide §2](09-scripts-guide.md). 생성될 화면 미리보기: [ui-wireframe.html](ui-wireframe.html) · 스타일(색/모서리/그림자/메모 글자) 조정: [10-ui-style.md](10-ui-style.md)

[← README](../README.md)

## 1. 공통 규칙

| 항목 | 값 |
| :-- | :-- |
| 기준 해상도 | 1080 × 1920 (세로), Canvas Scaler = *Scale With Screen Size*, **Screen Match Mode = Expand** (캔버스가 항상 1080×1920 이상 → 좁은 화면에서도 좌우가 잘리지 않음) |
| 화면 방향 | Portrait 고정 |
| 안전 영역 | `SafeAreaFitter` 컴포넌트로 노치/제스처 바 대응 (루트 패널에 적용) |
| 터치 영역 | 버튼 최소 **48dp** (≈ 144px @1080) |
| 폰트 | TMP Font Asset 1개(한글 정적 서브셋 + 동적 폴백), 숫자 전용 Bold 폰트 |
| 패널 전환 | `UIManager.Show<TPanel>()` + CanvasGroup 페이드(0.15s), 뒤로가기 키(Android Back) 처리 |
| 해상도 대응 | 화면 내용은 **폭 1080 중앙 컬럼**(`Column`) 안에 배치. 넓은 화면(폴드 펼침/태블릿)은 좌우 여백, 세로로 긴 화면(폴드 커버 등)은 보드 묶음/로비 가운데 블록을 **세로 중앙**에 두어 위아래 여백으로 흡수 |

## 2. 씬 / 계층

```text
Boot.unity            # 서비스 초기화(Save, Consent, Ads, GPGS), 완료 후 Main 로드
Main.unity
├── Canvas (ScreenSpace-Overlay)
│   ├── SafeAreaRoot
│   │   ├── LobbyPanel
│   │   ├── GamePanel
│   │   ├── StatsPanel / ThemePanel / SettingsPanel / CalendarPanel
│   │   └── TutorialPanel
│   ├── PopupLayer        # 난이도 선택, 일시정지, 결과, 부활, 확인 다이얼로그
│   ├── ToastLayer        # 업적 해제/보상 토스트
│   └── BlockerLayer      # 광고 로딩/통신 중 입력 차단 + 스피너
├── EventSystem
└── AudioRoot / Bootstrap
```

## 3. 화면별 구성

### 3.1 LobbyPanel
```text
┌──────────────────────────┐
│ [닉네임] [등급배지] [⚙]   │  상단 바
│ Lv.12 ▓▓▓▓▓░░░ 240/400   │  EXP 슬라이더
│                          │
│        S U D O K U       │  로고
│  ┌──────────────────┐    │
│  │ 오늘의 도전 🔥7일 │    │  카드 (미완료 시 펄스, 완료 시 ✔)
│  └──────────────────┘    │
│  [ 이어하기 · Normal 12:40 ]  (진행 중 게임이 있을 때만)
│  [      새 게임 시작     ] │  → 난이도 팝업
│                          │
│ [🏆업적] [📊순위] [🎨테마] [📈통계]│  하단 네비
│ [        배너 광고        ] │  (선택: 로비 배너)
└──────────────────────────┘
```

### 3.2 GamePanel
```text
┌──────────────────────────┐
│ [⏸] Normal  ♥♥♥  02:41   │  상단 정보 바
│ ┌──────────────────────┐ │
│ │      9×9 보드         │ │  정사각형 (AspectRatioFitter 1:1)
│ └──────────────────────┘ │
│  [⚡ 자동 완성]            │  조건 충족 시에만 표시
│ [↶Undo][🧽][✏ON/OFF][💡힌트 1/AD]│  도구 바
│ [1][2][3][4][5][6][7][8][9]│  키패드 (남은 개수 뱃지)
│ [        배너 광고        ] │  하단 적응형 배너
└──────────────────────────┘
```
- **배너는 키패드 아래 최하단**에 고정, 키패드와 최소 16dp 간격 (오클릭 방지 → 정책 및 평점 보호)
- 키패드 숫자 버튼에 **남은 개수**(9 − 정답 배치 수) 작은 뱃지 표시

### 3.3 팝업

| 팝업 | 구성 |
| :-- | :-- |
| 난이도 선택 | 4개 카드(난이도명·예상 시간·획득 EXP), 해당 난이도 최고 기록 표시 |
| 일시정지 | 보드 가림, [계속] [다시 시작] [메인으로] [설정] |
| 부활 | "하트를 모두 잃었어요" · [📺 광고 보고 부활] · [포기] |
| 결과(클리어) | 별점, 시간/실수/힌트, EXP 게이지 애니메이션, [📺 EXP 2배], [새 게임] [메인] |
| 결과(오버) | [새 게임] [메인] (부활 사용했으면 광고 버튼 숨김) |
| 레벨업/등급 승급 | 풀스크린 연출 + 해금 보상 안내 |
| 동의(UMP) | SDK 제공 폼 (직접 UI 불필요) |

## 4. 보드 · 셀 설계

### 4.1 레이아웃
- 셀 크기 = `boardWidth / 9`를 **런타임 계산** → `GridLayoutGroup.cellSize` 설정 후 `enabled = false` (레이아웃 재계산 비용 제거)
- 3×3 굵은 구분선: 81개 Outline이 아니라 **얇은 선 Image 4개 + 굵은 선 Image 4개**를 보드 위에 오버레이 (또는 박스 9개 배경 패널 + 간격)
- 하이라이트는 셀 배경 `Image.color`만 변경 (재생성/재배치 금지)

### 4.2 셀 프리팹 (`SudokuCell.prefab`)
```text
SudokuCell (Button/Raycast Image, CellView.cs)
├── Bg        (Image)            # 상태 색
├── Value     (TMP)              # 메인 숫자
└── Notes     (TMP)              # 메모 1개로 처리
```
- **메모는 TMP 1개 + 모노스페이스 문자열**: 3줄 × 3칸, 없는 후보는 공백
  ```csharp
  // notesMask: bit0=1 ... bit8=9
  static string BuildNotes(int mask)
  {
      var sb = new System.Text.StringBuilder(24);
      for (int n = 1; n <= 9; n++)
      {
          sb.Append((mask & (1 << (n - 1))) != 0 ? (char)('0' + n) : ' ');
          if (n % 3 != 0) sb.Append(' ');
          else if (n < 9) sb.Append('\n');
      }
      return sb.ToString();
  }
  // TMP 설정: <mspace=0.6em> 적용, Line Spacing 조정, Auto Size 끔
  ```
- 셀 81개 × TMP 2개 = **162개** (초안 방식 대비 약 1/4)
- 값/메모 변경 시에만 `SetText` 호출 (`dirty` 플래그), 문자열 할당 최소화(`SetText(string)` 캐시 테이블 `"1".."9"`)

### 4.3 셀 상태 · 색상 토큰

| 상태 | 배경 | 글자 |
| :-- | :-- | :-- |
| 기본 | `bg` | — |
| 주어진 숫자(Given) | `bg` | `textGiven` (진함) |
| 유저 입력 | `bg` | `textUser` (강조색) |
| 힌트 | `bg` | `textHint` (금색) + 작은 아이콘 |
| 오답 | `bgError` | `textError` + (색약 모드: ✕ 아이콘) |
| 선택 셀 | `bgSelected` | — |
| 같은 행/열/박스 | `bgRegion` | — |
| 같은 숫자 | `bgSameNumber` | — |
| 메모 | `bg` | `textNote` (작게, 50% 알파) |

색상은 `ThemeData`(ScriptableObject) 한 곳에서 관리 → 테마 교체 = 에셋 교체. 색 토큰 이름은 위 표 그대로 사용.

## 5. 입력/연출 규칙
- 오답: 셀 흔들림(0.15s) + 햅틱 짧게 + 하트 감소 애니메이션
- 구역 완성: 해당 셀 순차 스케일 펄스(셀당 0.02s 지연)
- 클리어: 모든 셀 웨이브 → 결과 팝업 (총 1.2초 이내, 탭으로 스킵 가능)
- 트윈: DOTween 또는 코루틴 + `AnimationCurve` (GC 방지 위해 캐시 사용)
- 모든 `Update` 폴링 금지: 타이머는 `GameManager`가 1초 단위로 이벤트 발행

## 6. 외부 에셋 정책
- 초안의 "외부 이미지 에셋 없음"은 **MVP 한정**으로 유지. 출시 전에 아이콘/배지/배경은 SVG→PNG 또는 TMP Sprite Asset으로 교체.
- 아이콘 시트는 **Sprite Atlas** 1~2개로 묶어 드로우콜 최소화.

## 7. 추가 화면 (구현 반영)

| 화면 | 구성 |
| :-- | :-- |
| 힌트 말풍선 (`HintBubble`) | 게임 화면 보드 아래/위 영역. 설명 문구 + [정답 보기] [닫기]. 대상 칸은 `bgHintTarget`, Hidden Single의 행/열/박스는 `bgHintUnit` 색으로 강조 |
| 테마 (`ThemePopup`) | 테마 카드 목록: 미리보기(배경·숫자색), 사용 중 표시, 미해금은 잠금 오버레이 + `Lv.N 달성 시 해금` + [AD 체험] |
| 달력 (`CalendarPopup`) | 월 이동 ◀ ▶(미래 달 불가, 최근 12개월), 7열×6행 날짜 + 스탬프, 오늘 표시, `n / 15` 진행도, [보상 받기] |
| 튜토리얼 (`TutorialPopup`) | 5페이지, 제목+본문+(선택)일러스트, [다음]/[시작하기], [건너뛰기] |
| 툴바 | 기존 4개 + [자동 메모] (`[AD]` 아이콘, 사용 후 비활성). 힌트 버튼은 안내 중 `정답 보기` 표시로 전환 |

색상 토큰 추가: `bgHintTarget`, `bgHintUnit` (ThemeData). 셀 배경 우선순위: 선택 > 힌트 대상 > 오답 > 같은 숫자 > 힌트 유닛 > 같은 줄/박스 > 기본.
