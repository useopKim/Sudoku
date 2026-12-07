# 🧩 Unity 스도쿠 (Sudoku) + GPGS + AdMob 프로젝트

Unity 기반 모바일 스도쿠 게임의 **기준 문서(허브)** 입니다. 세부 내용은 `docs/` 하위 문서로 분리했습니다.

| 문서                                                    | 내용                                                                 |
| :------------------------------------------------------ | :------------------------------------------------------------------- |
| [01-game-design.md](docs/01-game-design.md)             | 핵심 플레이, 재미 요소, 편의 기능 명세, 리텐션, 누락 보완 항목       |
| [02-ui-spec.md](docs/02-ui-spec.md)                     | 화면 구성, Canvas/레이아웃 규칙, 셀 프리팹, 색상·상태, 팝업          |
| [03-architecture.md](docs/03-architecture.md)           | 폴더/스크립트 구조, asmdef, 상태 머신, 이벤트, 데이터 흐름           |
| [04-sudoku-engine.md](docs/04-sudoku-engine.md)         | 생성기·솔버·유일해 검증·난이도 등급·힌트·자동 완성 알고리즘          |
| [05-progress-save.md](docs/05-progress-save.md)         | EXP/레벨/등급 공식, 저장 스키마, 이어하기, 클라우드 세이브 충돌 처리 |
| [06-gpgs.md](docs/06-gpgs.md)                           | GPGS 로그인·업적·리더보드·Saved Games 설계                           |
| [07-ads-monetization.md](docs/07-ads-monetization.md)   | AdMob 배치 전략, 동의(UMP), 빈도 제어, 수익 지표, IAP(광고 제거)     |
| [08-release-checklist.md](docs/08-release-checklist.md) | QA, Play Console, 정책·심사, 출시 전 체크리스트                      |

---

## 1. 목표 및 원칙

- **목표:** 광고 수익형 캐주얼 스도쿠. 핵심은 _오래 켜두고, 매일 돌아오게_ 하는 것 (세션 수 × 광고 노출).
- **서버리스:** 백엔드/DB 없이 `로컬 JSON + GPGS(업적/리더보드/Saved Games)`.
- **원칙**
  1. 퍼즐 품질(유일해 보장, 난이도 일관성)이 리뷰 점수를 결정 → 엔진을 먼저 완성.
  2. 광고는 **보상형 중심**, 전면은 게임 종료 시점에만 + 쿨다운. 플레이 중 강제 광고 금지.
  3. 순수 C# 로직(`Sudoku.Core`)과 Unity UI 분리 → EditMode 테스트 가능.
  4. 오프라인 100% 플레이 가능 (GPGS/광고 실패가 게임을 막지 않음).

---

## 2. 사전 준비 체크리스트

### 2.1 개발 환경

- [ ] Unity 2022.3 LTS 또는 Unity 6 LTS (Android Build Support, IL2CPP, ARM64 포함)
- [ ] `File > Build Settings > Android` 전환, **Scripting Backend: IL2CPP / Architectures: ARM64** (+ ARMv7 선택)
- [ ] 패키지: `TextMeshPro`, `Localization`(선택), `Google Play Games plugin for Unity`, `Google Mobile Ads Unity Plugin`, `Firebase Analytics/Crashlytics`(권장), `Unity IAP`(광고 제거 상품 시)
- [ ] 외부 의존성 해결: `External Dependency Manager (EDM4U)` → `Assets > External Dependency Manager > Android Resolver > Force Resolve`
- [ ] Git + Unity용 `.gitignore`, **Keystore 및 비밀번호는 저장소 제외**

### 2.2 Google Play Console / 인증

- [ ] 개발자 계정 등록 (신규 개인 계정은 비공개 테스트 요건 확인)
- [ ] Keystore 생성·백업 / **Play App Signing 사용 시 SHA-1 2종 확인** (업로드 키 + 앱 서명 키)
- [ ] Google Cloud Console OAuth 2.0 클라이언트 ID (패키지명 + SHA-1 **두 개 모두** 등록)
- [ ] GPGS 설정: 게임 서비스 생성 → 업적/리더보드 등록 → **테스터 계정 등록** → 게시 전 테스트 모드
- [ ] AdMob 앱/광고 단위 발급 (개발 중 **반드시 테스트 ID**), `app-ads.txt`(선택)
- [ ] 개인정보처리방침 URL 준비 (광고 SDK 사용 시 필수)

---

## 3. 개선·보완 요약 (초안 대비)

| 구분        | 초안                 | 보완                                                                           |
| :---------- | :------------------- | :----------------------------------------------------------------------------- |
| 퍼즐 품질   | 백트래킹 생성        | **유일해 검증**, 기법 기반 난이도 등급(빈칸 수만으로 판정 X)                   |
| 자동 완성   | 빈칸 12~15칸 이하 등 | 오답 셀 없음 + 싱글 후보만으로 완료 가능할 때 (기법 기반 판정)                 |
| 셀 프리팹   | 메모 Text 9개/셀     | **셀당 TMP 1개 + 모노스페이스 문자열** (TMP 729 → 162개로 감소)                |
| 저장        | 로컬 JSON            | `schemaVersion`, 원자적 저장, **진행 중 게임 이어하기**, 클라우드 충돌 병합    |
| 오늘의 도전 | 날짜 시드            | **플랫폼 독립 PRNG** (UnityEngine.Random 사용 금지), 기준 시간대(UTC/KST) 명시 |
| 광고        | 보상형 위주          | **UMP 동의**, 전면 쿨다운/빈도, 프리로드, 실패 폴백, 광고 제거 IAP             |
| 운영        | —                    | Firebase 이벤트, 크래시 수집, 튜토리얼, 다국어, 접근성, 출시 체크리스트        |

---

## 4. 단계별 로드맵

| Step                  | 범위                                                                    | 완료 기준                                                         |
| :-------------------- | :---------------------------------------------------------------------- | :---------------------------------------------------------------- |
| 1. 코어 엔진          | `Sudoku.Core`: 솔버, 생성기, 난이도 등급, 힌트, 자동 완성 + 단위 테스트 | 난이도별 1,000판 생성 시 **전부 유일해**, 평균 생성 시간 기록     |
| 2. 보드 UI            | 셀 프리팹, 입력/메모/하이라이트/Undo, 상태 저장·이어하기                | 실기기에서 60fps, 백그라운드 복귀 시 상태 유지                    |
| 3. 성장·저장          | EXP/레벨/등급, JSON 저장, 통계, 설정                                    | 앱 재시작·강제 종료 후 데이터 유지                                |
| 4. 로비·결과·튜토리얼 | 패널 전환, 난이도 팝업, 결과 연출, 첫 실행 튜토리얼                     | 신규 유저가 설명 없이 1판 완료                                    |
| 5. 광고               | UMP + AdMob(보상형/전면/배너), 힌트·부활·2배 연결                       | 테스트 ID로 전 시나리오 통과, 실패 폴백 동작                      |
| 6. GPGS               | 로그인, 업적, 리더보드, Saved Games, 오늘의 도전                        | 기기 변경 시 데이터 복구 확인                                     |
| 7. 폴리싱·출시        | 사운드/햅틱/테마, 현지화, QA, 비공개→공개 테스트                        | [08-release-checklist](docs/08-release-checklist.md) 전 항목 통과 |

---

## 5. 폴더 구조 (요약)

```text
Assets/_Project/
├── Scenes/            # Boot.unity, Main.unity
├── Scripts/
│   ├── Core/          # 순수 C# (Unity 비의존) — Sudoku.Core.asmdef
│   ├── Game/          # 상태 머신, 모델, 진행 데이터 — Sudoku.Game.asmdef
│   ├── UI/            # 패널/뷰/프리젠터 — Sudoku.UI.asmdef
│   └── Services/      # GPGS, Ads, Save, Audio, Analytics — Sudoku.Services.asmdef
├── Prefabs/ · Art/ · Audio/ · Localization/ · Themes/ · Resources/
└── Tests/EditMode/    # Core 단위 테스트
```

전체 구조와 스크립트별 책임은 [03-architecture.md](docs/03-architecture.md) 참고.

---

## 6. 주요 리스크

| 리스크                                | 대응                                                                 |
| :------------------------------------ | :------------------------------------------------------------------- |
| 스도쿠 시장 포화 → 노출·설치 어려움   | 오늘의 도전/테마/연속 기록 등 리텐션 중심, ASO(키워드·스크린샷) 준비 |
| 광고 과다 → 평점 하락                 | 전면 쿨다운, 보상형 중심, 광고 제거 IAP                              |
| 퍼즐 품질 이슈(다중해, 난이도 불일치) | 유일해 검증 + 기법 기반 등급 + 자동 테스트                           |
| GPGS 설정 오류(SHA-1/테스터)          | 테스트/앱 서명 SHA-1 모두 등록, 오프라인 폴백                        |
| 클라우드 세이브 충돌                  | 병합 규칙 정의 ([05-progress-save](docs/05-progress-save.md))        |
