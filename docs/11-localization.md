# 11. 다국어 (한국어 · English · 日本語 · 中文)

[← README](../README.md) · 스타일: [10-ui-style.md](10-ui-style.md)

## 1. 무엇이 바뀌나

| 항목 | 내용 |
| :-- | :-- |
| 지원 언어 | 한국어(ko) · English(en) · 日本語(ja) · 简体中文(zh) |
| 설정 화면 | 설정 팝업에 **언어 선택 줄**(한국어 / English / 日本語 / 中文). 누르면 **즉시 전체 화면이 바뀌고** 저장됨 |
| 첫 실행 | 저장된 언어가 없으면 **기기 언어를 자동 감지**(중국어는 번체 기기도 간체로 표시, 그 외 언어는 영어) |
| 번역 파일 | `Resources/Localization/{ko,en,ja,zh}.json` — 각 **124개 키** (자리표시자 `{0}` 일치, 빈 값 없음을 테스트가 검증) |
| 대체 규칙 | 키가 없으면 ko 는 `코드 기본 문구 → 영어`, 그 외는 `영어 → 코드 기본 문구` 순 |

> 번역은 제가 작성한 초안입니다. 출시 전에 각 언어 원어민 검수를 권장합니다 (특히 스도쿠 기법 이름, 튜토리얼 문장).

## 2. 적용 방법 (연결 유지)

씬을 새로 만들지 않습니다. **파일을 하나씩 덮어쓰고** 메뉴를 한 번 실행합니다 (폴더 통째로 "교체"하지 마세요 — `.meta`가 사라져 연결이 끊깁니다).

**덮어쓸 파일 (같은 위치에 한 개씩)**

| 구분 | 파일 | 비고 |
| :-- | :-- | :-- |
| 런타임 | `Scripts/UI/Common/Loc.cs`, `LocalizedText.cs` | 언어 로딩/변경 이벤트 |
| 〃 | `Scripts/UI/Meta/SettingsPopup.cs`, `TutorialPopup.cs` | 언어 선택 로직, 이모지 제거 |
| 〃 | `Scripts/UI/Lobby/LobbyPanel.cs`, `DailyCard.cs` | 언어 변경 시 갱신, 연속일수 문구 |
| 〃 | `Scripts/UI/Game/HudView.cs`, `Scripts/Game/Data/GameSnapshot.cs` | 난이도 라벨 갱신, 언어 기본값 |
| 번역 | `Resources/Localization/ko.json`, `en.json` | 키 추가/보정. **직접 수정했다면 병합** |
| 〃 | `ja.json`, `zh.json` | **새 파일** |
| 에디터 | `Editor/LanguageSetup.cs` (**새 파일**), `SudokuProjectBuilder.cs`, `SudokuStyler.cs` | |
| 테스트 | `Tests/EditMode/LocalizationTests.cs` (**새 파일**) | 선택 |

**실행 순서**
1. 위 파일을 덮어쓰고 컴파일이 끝나길 기다린다.
2. (권장) 폰트 준비 — §3
3. 메뉴 **`Sudoku > 4. Add Languages`** 실행 (Main 씬을 자동으로 열고, 실행 전 `Scenes/Backup`에 복사본 저장)
4. Play → 설정 → 언어 선택

**`4. Add Languages`가 하는 일 / 하지 않는 일**

| 하는 일 | 하지 않는 일 |
| :-- | :-- |
| 씬에 한국어로 적힌 고정 문구(68곳)에 `LocalizedText`(키) 부착 | 기존 `[SerializeField]` 연결 변경 |
| 긴 번역에 대비해 해당 글자에 **자동 축소** 설정(현재 크기가 최대, 55%까지) | 오브젝트 삭제/이름 변경 |
| 설정 팝업에 `LanguageRow` 추가(창 높이 +170) 후 `SettingsPopup.languageButtons` **한 필드만** 연결 | 다른 팝업/패널 레이아웃 변경 |
| 오늘의 도전 카드의 제목/연속일수 폭 조정(겹침 방지), 한글 폰트에 일·중 대체 폰트 연결 | |

> 검증: 두 번 실행해도 새로 붙는 것이 없고 오브젝트 수(366개)와 추적한 연결이 그대로임을 확인(스텁 환경). 4개 언어 문구를 모든 주요 화면에 적용해 **칸 넘침 0건**(자동 축소 반영). 실제 Unity 첫 실행은 직접 확인하세요.

## 3. 폰트 (일본어·중국어가 □로 보이지 않게) — 중요

한글 폰트 에셋(`KoreanFont SDF`)에는 일본어 가나/중국어 간체 한자가 모두 들어 있지 않을 수 있습니다. **대체(Fallback) 폰트**로 해결합니다.

1. 폰트 파일 준비: **Noto Sans JP**, **Noto Sans SC** (Google Fonts, OFL 라이선스 — 사용 전 라이선스 확인)
2. `Window > TextMeshPro > Font Asset Creator`에서 각각 생성
   - Atlas Population Mode = **Dynamic**, Multi Atlas Textures 체크
   - 저장 이름/경로: `Assets/_Project/Fonts/NotoSansJP SDF.asset`, `NotoSansSC SDF.asset`
3. `Sudoku > 4. Add Languages` 실행 → 두 에셋이 `KoreanFont SDF`의 **Fallback Font Asset List**에 자동 연결 (결과 대화상자에 표시)
   - 수동으로 하려면: `KoreanFont SDF` 선택 → Inspector → *Fallback Font Asset List*에 추가

**용량이 걱정되면** (CJK 폰트는 파일이 큼, 폰트당 수 MB~10MB대): `Sudoku > 5. Export Font Character Sets` 로 언어별 글자 목록(`Fonts/CharacterSet_ko|en|ja|zh.txt`)을 만들고, Font Asset Creator의 *Character Set = Characters from File* 로 **정적 아틀라스**를 만들면 사용 글자만 들어가 매우 작아진다. 단, 구글 닉네임처럼 목록에 없는 글자는 동적 폰트가 필요하므로 대체 폰트는 동적으로 하나쯤 남겨 두는 것을 권장한다.

참고: 이모지(✏, 💡, 🔥)는 폰트에 글리프가 없어 □로 보일 수 있어 **튜토리얼/연속일수에서 제거**했습니다.

## 4. 문구 추가 · 수정

| 하고 싶은 일 | 방법 |
| :-- | :-- |
| 번역 문구 수정 | 해당 언어 JSON의 `value` 수정 (키는 그대로) |
| 코드에서 새 문구 사용 | `Loc.T("my_key", "기본 한국어")` / `Loc.Fmt("my_key", "기본 {0}", 값)` → **4개 JSON 모두**에 키 추가 |
| 씬에 새 고정 라벨 추가 | TMP에 `LocalizedText` 컴포넌트를 붙이고 `key`를 입력 (또는 한국어 문구를 `LanguageSetup.Labels`에 추가 후 `4. Add Languages`) |
| 누락 확인 | `LocalizationTests`가 ① 4개 언어 키 일치 ② 코드가 쓰는 키 존재 ③ 동적 키(난이도/등급/테마/기법/튜토리얼/요일) 존재 ④ 씬 문구 매핑 일치를 자동 점검 |
| 새 언어 추가(예: 번체 zh-TW) | ① `Loc.Languages`에 코드 추가, `NativeName`에 표기 추가 ② `Resources/Localization/{code}.json` 작성 ③ `Detect()`에 시스템 언어 매핑 ④ `LanguageSetup.AddLanguageRow`의 버튼 개수/폭 조정(현재 4개 × 200) 후 `4. Add Languages` 재실행 ⑤ 해당 글자용 대체 폰트 |

## 5. 번역되지 않는 것 (별도 작업)

| 항목 | 설명 |
| :-- | :-- |
| 스토어 등록정보 | Play Console에서 언어별 이름/설명/스크린샷을 따로 등록 |
| GPGS 업적/리더보드 이름 | Play Console의 Play Games Services에서 언어별 이름/설명을 등록 |
| 광고 동의(UMP) 폼 | SDK가 기기 언어로 자동 표시 |
| 달력 제목 `2026.12`, 날짜 형식 | 숫자 고정 형식(요일 이름은 번역됨, 주 시작은 일요일 고정) |
| 앱 아이콘 아래 앱 이름 | Android 리소스 현지화(`strings.xml`)가 필요 — 현재 미지원 |

## 6. 동작 원리 (요약)

```text
시작 → Loc.T() 첫 호출 시 [저장된 설정 언어 → 없으면 기기 언어]를 로드
설정에서 언어 선택 → Settings.language 저장 → Loc.Load(code) → Loc.Changed 이벤트
   ├ LocalizedText(고정 라벨 68곳): 즉시 새 문구로 교체
   ├ LobbyPanel / HudView: 동적 문구(등급·이어하기·오늘의 도전·난이도) 다시 계산
   └ 팝업(난이도/통계/결과/달력/튜토리얼 등): 열릴 때마다 현재 언어로 생성
```
