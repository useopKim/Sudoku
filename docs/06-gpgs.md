# 06. GPGS (Google Play Games Services) 연동

[← README](../README.md)

## 1. 설정 순서
1. Play Console → **Play Games Services → 설정 및 관리** → 게임 서비스 생성(프로젝트 연결)
2. **자격증명(Credentials)**: Android OAuth 클라이언트 2개 — *업로드 키 SHA-1*(테스트 빌드용), *앱 서명 키 SHA-1*(스토어 배포용)
3. **업적 / 리더보드 등록** → 발급된 ID를 `GpgsIds.cs` 상수로 관리
4. **테스터 등록**(게시 전): Play Console 설정 > 테스터에 Google 계정 추가
5. Unity: `Window > Google Play Games > Setup > Android Setup` 에 리소스 XML 붙여넣기 → 빌드

> 플러그인 버전에 따라 로그인 흐름이 다릅니다. **v11 이상**은 앱 시작 시 자동 로그인을 시도하고, 실패 시 수동 로그인 버튼이 필요합니다. 구현 전에 사용하는 플러그인 버전의 공식 문서를 확인하세요.

## 2. 로그인 흐름

```csharp
public void Init() {
    PlayGamesPlatform.Activate();
    PlayGamesPlatform.Instance.Authenticate(OnAuth);          // 자동 로그인 결과 수신
}
void OnAuth(SignInStatus s) {
    IsSignedIn = s == SignInStatus.Success;
    if (IsSignedIn) { /* 닉네임 갱신, 클라우드 로드/병합, 대기 중 업적·점수 플러시 */ }
    // 실패/취소 → 게스트 모드, 로비에 [Google Play 게임 로그인] 버튼 노출
}
public void ManualSignIn() => PlayGamesPlatform.Instance.ManuallyAuthenticate(OnAuth);
```
- 로그인 실패 시 **게임 차단 금지**. 이후 동작은 로컬 큐에 적재 (아래 §5)
- 사용자가 직접 로그아웃/취소한 경우 매 실행마다 팝업을 띄우지 않기 (설정에서만 재시도)

## 3. 업적 설계

| 업적 | 유형 | 해제 조건 |
| :-- | :-- | :-- |
| 첫 발걸음 | 일반 | 첫 클리어 |
| 완벽주의자 | 일반 | 실수 0 + 힌트 0 클리어 |
| 스피드러너 | 일반 | Normal 3분 이내 |
| 정점의 자리 | 일반 | Expert 클리어 |
| 등급 승급 ×4 | 일반 | Silver/Gold/Platinum/Diamond 달성 |
| 스도쿠 애호가 | **단계형** | 클리어 10/50/100/500판 (Incremental, steps) |
| 성실한 도전자 | 단계형 | 오늘의 도전 7/30/100회 |
| 불꽃 스트릭 | 단계형 | 연속 접속 7/30일 |

```csharp
// 일반
Social.ReportProgress(GpgsIds.ach_first_clear, 100.0, ok => { });
// 단계형 (Play Console에서 Incremental, 총 단계 수 설정 필요)
PlayGamesPlatform.Instance.IncrementAchievement(GpgsIds.ach_lover, 1, ok => { });
```
- 업적 이미지(512×512) · 이름 · 설명 · 포인트(총합 ≤ 1000) 등록 필요
- **로컬에도 해제 상태 저장** → 오프라인에서 해제된 업적은 로그인 후 재전송 (중복 해제는 무해)
- 해제 시 인게임 `Toast` 연출 (GPGS 기본 팝업에 의존하지 않음)

## 4. 리더보드

| 리더보드 | 점수 | 정렬 | 비고 |
| :-- | :-- | :-- | :-- |
| 누적 EXP | `totalExp` | 큰 값이 상위 | 전체 유저 순위 |
| 주간 도전 최단 시간 | 경과 ms | **작은 값이 상위**, 시간 단위 포맷 | 주간 리셋 설정 가능 |
| (선택) 난이도별 최단 시간 | ms | 작은 값 상위 | Expert 등 |

```csharp
Social.ReportScore(totalExp, GpgsIds.lb_total_exp, ok => { });
Social.ShowLeaderboardUI();                                  // 기본 UI
// 특정 리더보드: PlayGamesPlatform.Instance.ShowLeaderboardUI(GpgsIds.lb_total_exp);
```
- 점수 전송은 **클리어 시 1회**, 직전 전송값과 동일하면 생략
- 조작 방지(가벼운 수준): 1판 증분이 이론 최대 EXP × 배율을 초과하면 전송 보류 + 로그
- 리더보드 UI 외 **커스텀 순위표**가 필요하면 `LoadScores` 사용 (추후)

## 5. 오프라인 큐

```csharp
[Serializable] class PendingOps {
    public List<string> achievements;          // 해제 대기 업적 ID
    public List<IncStep> increments;           // (업적 ID, 증가 단계)
    public long lastScore;                     // 마지막 전송 대기 점수
}
```
- 로그인 안 됨 → 큐에 적재(`progress.json`에 포함) → 로그인 성공 시 일괄 플러시
- 큐 처리는 멱등(중복 전송 안전)하게 설계

## 6. Saved Games (클라우드 세이브)
- 파일명 고정: `sudoku_progress` (한 개)
- 흐름: 자동 충돌 해결 전략(최장 플레이타임 등)에 맡기지 말고, **충돌 콜백(`OpenWithManualConflictResolution`)에서 직접 병합** → [05-progress-save §5](05-progress-save.md)
- 메타데이터: `description`(레벨/등급), `playedTime`(누적 플레이 시간) 설정 → 유저가 기기 간 파일 식별 가능
- 실패 시 재시도 1회 후 다음 기회로 이월 (UI 에러 팝업 금지, 로그만)

## 7. 트러블슈팅 체크
| 증상 | 점검 |
| :-- | :-- |
| 로그인 실패 | 테스터 등록, SHA-1(업로드/앱서명) 일치, 패키지명, 리소스 XML 임포트 |
| 스토어 배포 후만 실패 | **앱 서명 SHA-1** 누락 |
| 업적/리더보드 안 보임 | Play Console에서 **게시** 상태 확인, ID 오타 |
| 에디터에서 호출 오류 | `IGameServices` Mock으로 분기 (`#if UNITY_EDITOR`) |
