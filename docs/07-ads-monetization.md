# 07. 광고 · 수익화 (AdMob)

[← README](../README.md)

## 1. 광고 배치 전략

| 광고 | 위치/트리거 | 규칙 |
| :-- | :-- | :-- |
| **보상형** | 힌트 충전, 게임오버 부활, 클리어 EXP 2배, 자동 메모, 스트릭 프리즈, 테마 체험 | 항상 **유저 선택형**, 보상 지급은 *보상 콜백* 기준 |
| **전면** | 게임 종료(결과 화면 이동 시점) | 쿨다운 + N판마다, 첫 N판 제외, 광고 제거 구매자 제외 |
| **배너(적응형)** | 게임 화면 최하단, 로비 하단 | 키패드와 간격 확보, 오클릭 유발 배치 금지 |
| 앱 오픈(선택) | 콜드 스타트 복귀 | 초기에는 비활성 권장 (이탈 위험) |

### 전면 광고 정책 예시 (`AdPolicy`, Remote Config로 조정)
```csharp
bool CanShowInterstitial() =>
    !adsRemoved
    && gamesCompletedTotal >= 3                         // 신규 유저 보호
    && gamesSinceLastInterstitial >= 2                  // 2판마다
    && (now - lastInterstitialTime) >= TimeSpan.FromSeconds(180)  // 최소 간격
    && !justWatchedRewarded(60s)                        // 보상형 직후 전면 금지
    && interstitialLoaded;
```
- **절대 금지**: 플레이 도중 전면, 앱 시작 직후 전면, 버튼 바로 위 배너로 오터치 유도, 보상 없이 "보상형" 표기

## 2. 동의 · 정책 (출시 전 필수)

- **UMP(User Messaging Platform)** SDK로 동의 수집: 앱 시작 시 `RequestConsentInfoUpdate` → 필요 시 `LoadAndShowConsentFormIfRequired` → `CanRequestAds` 확인 **후** `MobileAds.Initialize`
- 설정 화면에 **개인정보/광고 설정 재진입** 메뉴 (`PrivacyOptionsRequirementStatus` 확인)
- AdMob 콘솔에서 EEA/영국/스위스 메시지 설정(GDPR), 미국 주 규정 메시지 필요 여부 확인
- **Play 데이터 보안(Data Safety)** 섹션에 광고 SDK의 수집 항목(광고 ID, 기기 정보 등) 반영
- 아동 대상 앱이 **아님**을 명확히 (타깃 연령 13+/전연령 설정 시 가족 정책 요건 확인), `tagForChildDirectedTreatment` 불필요 여부 재검토
- 광고 ID 사용 시 Android 13+ `AD_ID` 권한 매니페스트 및 Play Console 선언 확인

## 3. AdService 설계

```csharp
public interface IAdService {
    bool IsRewardedReady { get; }
    void ShowRewarded(string placement, Action<bool> onResult);   // true = 보상 지급 가능
    bool TryShowInterstitial(string placement, Action onClosed);
    void SetBannerVisible(bool visible);
}
```

### 보상형 처리 규칙
1. **프리로드**: 앱 시작 직후 1개 로드, 노출/종료 직후 다음 광고 즉시 재로드
2. 버튼 상태: 로드됨 → `[AD]` 활성 / 로드 중 → 스피너 / 실패 → 비활성 + "잠시 후 다시" 토스트
3. 시청 시작 시 **`Blocker`로 입력 차단**, 오디오 일시정지(`AudioListener.pause`, 종료 시 복구)
4. `OnUserEarnedReward` 콜백에서만 보상 지급, 창 닫힘 콜백에서 UI 복귀
5. 광고 도중 앱 강제 종료 대비: 보상은 **지급 직후 즉시 저장**
6. **메인 스레드 주의**: AdMob 콜백은 메인 스레드가 아닐 수 있음 → `MobileAds.RaiseAdEventsOnUnityMainThread = true`
7. 재로드 재시도: 지수 백오프 (5s → 10s → 20s … 최대 60s), 오프라인 시 중단 후 네트워크 복귀 시 재개
8. 실패 폴백: 일일 무료 힌트 1회 보너스 (유저 불만 방지)

### 테스트 ID (개발 중 필수 사용)
| 유형 | 테스트 ID |
| :-- | :-- |
| 보상형 | `ca-app-pub-3940256099942544/5224354917` |
| 전면 | `ca-app-pub-3940256099942544/1033173712` |
| 적응형 배너 | `ca-app-pub-3940256099942544/9214589741` |
| 앱 ID | `ca-app-pub-3940256099942544~3347511713` |
- 실광고 ID로 개발 중 본인 클릭 시 **계정 정지 위험** → 빌드 설정(Development/Release)으로 ID 분기, 출시 직전 교체 체크리스트 포함
- 실기기 테스트 시 AdMob 콘솔 **테스트 기기 등록** 병행
- ※ ID 값은 [AdMob 공식 문서의 샘플 ID](https://developers.google.com/admob/unity/test-ads)로 최종 재확인

## 4. IAP: 광고 제거 (권장)

| 상품 | 효과 | 비고 |
| :-- | :-- | :-- |
| 광고 제거 (영구) | 배너·전면 제거, **보상형은 유지**(유저 선택), 보상형 보상은 광고 없이 제공 옵션 | 비소모성 |
| (선택) 프리미엄 팩 | 광고 제거 + 전 테마 + 힌트 일일 +N | 비소모성 |
- 구매 복원 버튼 필수, `adsRemoved`는 로컬+Play 구매 내역으로 재검증
- **광고 제거 구매자 비율**이 낮아도 ARPU 보완에 유효. 가격은 지역별 설정 (Play Console)

## 5. 수익 구조 가늠 & 핵심 지표

```text
일 수익 ≈ DAU × 세션/일 × (보상형 시청률×보상형 eCPM + 판당 전면 노출×전면 eCPM + 배너 노출×배너 eCPM) / 1000
```

| 지표 | 목표 감각(참고) | 개선 레버 |
| :-- | :-- | :-- |
| D1 / D7 / D30 리텐션 | 35~45% / 15~20% / 5~8% | 오늘의 도전, 스트릭, 알림 |
| 세션당 판 수 | 2~3 | 시작 속도, 이어하기 |
| 보상형 시청률(DAU 대비) | 20~40% | 힌트 UX, 2단계 힌트 |
| 광고 평균 eCPM | 지역별 상이 | 미디에이션(AdMob 미디에이션/Meta 등) |
- 위 수치는 **일반적인 캐주얼 게임 기준 가늠값**이며 실제는 지역·광고 단가에 따라 크게 다름 → 소프트 런칭(한국/일부 국가) 후 실측으로 보정
- 한국 유저 위주면 eCPM 구조가 달라지므로 **미디에이션** 도입 시점 검토 (일정 DAU 이상)

## 6. 분석 이벤트 (Firebase Analytics)

| 이벤트 | 파라미터 |
| :-- | :-- |
| `game_start` | difficulty, mode(normal/daily), resumed |
| `game_complete` | difficulty, time, mistakes, hints, exp, auto_complete |
| `game_over` | difficulty, filled_cells |
| `hint_used` | source(free/ad/bonus), technique |
| `ad_rewarded_shown` | placement, result(earned/closed/failed) |
| `ad_interstitial_shown` | placement, games_since_last |
| `level_up` / `tier_up` | level, tier |
| `daily_complete` | date, streak |
| `tutorial_step/skip` | step |
- 이탈 구간(어느 난이도·시간대에서 이탈?) 파악 → 난이도/광고 빈도 튜닝 근거
- 광고 노출 직후 이탈률을 별도 추적 (전면 정책 조정 지표)
