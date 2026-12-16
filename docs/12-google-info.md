# Daily Sudoku — Google Play Console 등록 가이드

> 기준 프로젝트: Unity 스도쿠(`Daily Sudoku`) + GPGS + AdMob  
> 목표: Google Play Console 스토어 등록정보 입력, GPGS 업적/리더보드 세팅, 그래픽·정책·출시 전 점검 항목 정리

---

## 1. 기본 스토어 등록정보 (국문 / 영문)

### 1.1 국문 (`ko-KR`)

- **앱 이름 (최대 30자)**  
  `오늘의 스도쿠`
- **짧은 설명 (최대 80자)**  
  `매일 새로운 오늘의 도전과 4단계 난이도! 깔끔한 화면으로 즐기는 두뇌 퍼즐.`
- **자세한 설명 (최대 4,000자)**

  ```text
  매일 즐기는 깔끔하고 몰입감 넘치는 클래식 스도쿠 퍼즐, Daily Sudoku!
  초보자부터 숙련자까지 즐길 수 있는 4단계 난이도와 오늘의 도전, 달력 스탬프, 다양한 테마로 매일 새로운 두뇌 훈련을 경험해 보세요.

  ■ 주요 특징
  • 오늘의 도전 & 월간 달력: 매일 갱신되는 오늘의 퍼즐을 풀고 달력에 스탬프를 모아 보세요. 한 달에 15일 이상 클리어하면 보너스 EXP를 받을 수 있습니다.
  • 4단계 난이도 & 논리 기반 퍼즐: Easy, Normal, Hard, Expert 난이도를 제공하며, 유일해와 풀이 기법이 검증된 퍼즐로 몰입감을 높였습니다.
  • 편리한 플레이 도구 & 2단계 힌트: 메모(연필 자국), 자동 메모, 되돌리기(Undo), 조건 충족 시 자동 완성, 단계별 힌트 안내로 막힘없이 플레이할 수 있습니다.
  • 나만의 테마 & 편의 설정: 5가지 테마(라이트, 다크, 파스텔, 우드, 한지)와 미해금 테마 광고 체험, 다크/고대비/색약 배려 옵션, 사운드/햅틱 설정을 지원합니다.
  • 이어하기 & 오프라인 플레이: 진행 중인 판이 자동 저장되어 언제든 이어할 수 있으며, 오프라인 상태에서도 핵심 플레이와 기록 저장이 가능합니다.
  • 성장, 업적 & 클라우드 백업: 클리어 기록으로 EXP와 등급을 올리고, Google Play 게임즈(GPGS) 업적·리더보드 및 클라우드 저장으로 기기 간 데이터를 연동할 수 있습니다.

  ■ 광고 및 선택 사항
  • 무료로 플레이할 수 있으며, 힌트·부활·자동 메모·EXP 2배 등 선택형 보상형 광고와 게임 종료 시점 전면 광고가 포함될 수 있습니다.
  • 인앱 구매(광고 제거 등)를 통해 보다 쾌적한 환경을 선택할 수 있습니다.

  지금 Daily Sudoku에서 매일 한 판씩 두뇌를 깨우고 나만의 기록을 만들어 보세요!
  ```

---

### 1.2 영문 (`en-US`)

- **App Name (Up to 30 characters)**  
  `Daily Sudoku`
- **Short Description (Up to 80 characters)**  
  `Daily challenges, 4 difficulty levels, and clean themes. Play classic Sudoku daily.`
- **Full Description (Up to 4,000 characters)**

  ```text
  Enjoy a clean, focused classic Sudoku experience built for both newcomers and seasoned puzzle fans with Daily Sudoku.
  Sharpen your mind every day with 4 difficulty levels, Daily Challenges, monthly calendar stamps, and customizable themes.

  ■ Key Features
  • Daily Challenges & Monthly Calendar: Solve each day's challenge, collect stamps on your monthly calendar, and earn bonus EXP by clearing 15 or more days in a month.
  • 4 Difficulties & Verified Logic: Play across Easy, Normal, Hard, and Expert with unique-solution puzzles graded by solving techniques.
  • Helpful Tools & 2-Step Hints: Use notes, auto-notes, undo, smart auto-complete when eligible, and 2-step hints with technique explanations.
  • Themes & Comfort Options: Switch between 5 themes (Light, Dark, Pastel, Wood, Hanji), try locked themes with rewarded ads, and customize sound, haptics, and accessibility options.
  • Instant Resume & Offline Play: Your active board is saved automatically so you can continue anytime, even offline.
  • Progression, Achievements & Cloud Sync: Level up your rank, unlock achievements, compete on leaderboards, and back up progress via Google Play Games (GPGS).

  ■ Ads & Optional Purchases
  • Free to play with optional rewarded ads (hints, revive, auto-notes, 2x EXP) and interstitial ads between rounds.
  • Optional in-app purchases (such as ad removal) may be available for a less interrupted experience.

  Start your next Daily Sudoku puzzle today and build your daily habit!
  ```

---

## 2. GPGS 업적 등록 명세 (재미·도전 요소 포함)

> Google Play Console **Play Games Services → 업적** 등록 시 활용할 수 있도록 **국문/영문 이름, 설명, 유형, 목표 수치, 추천 포인트(총합 1,000pt 이내 기준)**를 정리했습니다.  
> ※ 실제 코드 상수(`GpgsIds.cs`)와 업적 ID를 1:1로 맞춰 등록하세요.

### 2.1 일반 업적 (Standard) & 단계형 업적 (Incremental)

| 업적 키(예시)            | 국문 이름       | 영문 이름            | 유형   | 목표/조건                    | 포인트 | 재미·도전 포인트 & 설명(국문 / 영문)                                                                                        |
| :----------------------- | :-------------- | :------------------- | :----- | :--------------------------- | :----: | :-------------------------------------------------------------------------------------------------------------------------- |
| `ach_first_clear`        | 첫 발걸음       | First Step           | 일반   | 첫 퍼즐 클리어               |   20   | **시작의 짜릿함** — 첫 스도쿠 판을 완성해 보세요.<br>_Complete your very first Sudoku puzzle._                              |
| `ach_no_mistake_no_hint` | 완벽주의자      | Perfectionist        | 일반   | 실수 0 + 힌트 0 클리어       |   60   | **무결점 도전** — 실수도, 힌트도 없이 한 판을 깔끔하게 마무리하세요.<br>_Clear a puzzle with zero mistakes and zero hints._ |
| `ach_speedrunner`        | 스피드러너      | Speedrunner          | 일반   | Normal 3분 이내 클리어       |   50   | **시간과의 승부** — Normal 난이도를 3분 안에 완성해 보세요.<br>_Clear a Normal puzzle in under 3 minutes._                  |
| `ach_expert_master`      | 정점의 자리     | Master of the Grid   | 일반   | Expert 난이도 클리어         |   80   | **고난도 정복** — 가장 까다로운 Expert 퍼즐을 끝까지 풀어내세요.<br>_Clear an Expert difficulty puzzle._                    |
| `ach_auto_finish`        | 도미노 피니시   | Domino Finish        | 일반   | 자동 완성으로 클리어         |   30   | **막판 스퍼트** — 싱글 후보 완성 조건을 달성해 자동 완성 연출을 감상하세요.<br>_Finish a puzzle using Auto-Complete._       |
| `ach_comeback`           | 기사회생        | Last-Second Comeback | 일반   | 하트 0 부활 후 클리어        |   40   | **위기 탈출** — 위기의 순간 부활한 뒤 끝내 퍼즐을 완성해 보세요.<br>_Clear a puzzle after reviving from zero hearts._       |
| `ach_theme_collector`    | 감각적인 수집가 | Style Collector      | 일반   | 테마 해금(또는 체험 포함)    |   40   | **나만의 분위기** — 새로운 보드 테마를 적용해 나만의 스타일을 만들어 보세요.<br>_Unlock or try out a new board theme._      |
| `ach_tier_silver`        | 실버 승급       | Rank Up: Silver      | 일반   | Silver 등급 달성             |   40   | **성장 실감** — 누적 EXP를 모아 Silver 등급에 도달하세요.<br>_Reach the Silver rank._                                       |
| `ach_tier_gold`          | 골드 승급       | Rank Up: Gold        | 일반   | Gold 등급 달성               |   60   | **꾸준함의 결실** — 누적 EXP를 쌓아 Gold 등급에 올라서세요.<br>_Reach the Gold rank._                                       |
| `ach_tier_platinum`      | 플래티넘 승급   | Rank Up: Platinum    | 일반   | Platinum 등급 달성           |   80   | **베테랑의 품격** — Platinum 등급을 달성하고 무료 힌트 보너스도 챙겨 보세요.<br>_Reach the Platinum rank._                  |
| `ach_tier_diamond`       | 다이아몬드 승급 | Rank Up: Diamond     | 일반   | Diamond 등급 달성            |  100   | **최상위 경지** — 최고 등급인 Diamond에 도달해 실력을 증명하세요.<br>_Reach the Diamond rank._                              |
| `ach_lover`              | 스도쿠 애호가   | Sudoku Enthusiast    | 단계형 | 클리어 10 / 50 / 100 / 500판 |  100   | **누적 도전의 재미** — 스도쿠 판을 거듭할수록 기록과 실력이 쌓입니다.<br>_Clear puzzles milestone by milestone._            |
| `ach_daily_challenger`   | 성실한 도전자   | Daily Challenger     | 단계형 | 오늘의 도전 7 / 30 / 100회   |   90   | **달력 스탬프 수집** — 매일의 퍼즐과 월간 보너스 도전을 이어가 보세요.<br>_Complete Daily Challenges across days._          |
| `ach_streak_flame`       | 불꽃 스트릭     | Streak Flame         | 단계형 | 연속 접속 7 / 30일           |   80   | **끊기지 않는 열정** — 매일 접속해 연속 기록의 불꽃을 이어가세요.<br>_Keep your daily play streak alive._                   |

> **포인트 합계 참고:** 위 표 기준 총 **950pt** (Play Console 업적 포인트 총합 상한 1,000pt 이내). 단계형 업적은 Play Console에서 **증분형(Incremental)**으로 체크하고 **총 단계 수(예: `100` 또는 `500`)**를 정확히 설정해야 합니다.

---

## 3. Google Play Console 그래픽 자산 & 등록 체크리스트

### 3.1 그래픽 자산 규격

- [ ] **앱 아이콘:** `512 × 512` px (32비트 PNG, 알파 채널 가능 — Play App Signing 적용 시 스토어에서 형태 자동 보정 고려)
- [ ] **그래픽 이미지(Feature Graphic):** `1024 × 500` px (JPG/PNG, 핵심 로고·보드·오늘의 도전 콘셉트 강조)
- [ ] **휴대폰 스크린샷:** 세로 `4~8장` (오늘의 도전 & 달력, 4단계 난이도, 2단계 힌트/메모 플레이 화면, 테마 변경 화면 등 포함)
- [ ] **GPGS 업적 아이콘:** `512 × 512` px (업적별 개성 있는 아이콘 준비)

### 3.2 콘솔 양식 · 정책 · 빌드 점검

- [ ] **콘텐츠 등급(IARC)** 설문 완료 및 **타깃 연령 / 광고 포함 여부** 선언
- [ ] **데이터 보안(Data Safety)** 양식에 광고 SDK(AdMob/UMP), GPGS, Firebase Analytics/Crashlytics 데이터 수집·공유 항목 반영
- [ ] **개인정보처리방침 URL** 등록 및 앱 내 설정 화면 링크 연결
- [ ] **UMP 동의 수집 후 `MobileAds.Initialize()` 호출** 순서 준수 및 설정 화면 내 동의 옵션 재진입 메뉴 제공
- [ ] **GPGS 자격증명 & 테스터:** 업로드 키 SHA-1, Play App Signing 앱 서명 키 SHA-1 등록 및 테스터 계정 추가 후 **게시(Publish)** 완료
- [ ] **릴리스 빌드 최종 확인:** 실광고 ID 교체, 테스트 기기 등록 유지, `Development Build` 해제, 디버그/치트 기능 제거, Keystore 백업 확인
