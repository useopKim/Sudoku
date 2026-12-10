# 05. 성장(EXP·레벨·등급) · 저장 · 클라우드 동기화

[← README](../README.md)

## 1. EXP 공식

```text
획득 EXP = max(최소EXP, 기본점수 + 시간보너스 − 실수감점 − 힌트감점) × 연속보너스배율
```

| 항목 | 규칙 |
| :-- | :-- |
| 기본점수 | Easy 30 / Normal 60 / Hard 100 / Expert 160 |
| 시간보너스 | `기본점수 × 0.5 × clamp01((목표시간 − 경과) / 목표시간)` (목표시간: 난이도별 상수) |
| 실수감점 | 실수 1회당 `기본점수 × 0.1` |
| 힌트감점 | 힌트 1회당 5 (최대 20) |
| 최소EXP | `기본점수 × 0.3` (완료 시 항상 보상) |
| 연속보너스 | 연속 접속 N일: 1.0 → 최대 1.5배 (7일 상한), 오늘의 도전 +50% |
| 자동완성 | 감점 없음, 시간은 버튼 누른 시점 확정 |
| 광고 2배 | 결과 화면에서 1회, 최종 EXP × 2 |

> 모든 숫자는 `BalanceConfig`(ScriptableObject)로 분리 → 출시 후 튜닝 용이 (Remote Config 연동 가능)

## 2. 레벨 곡선 · 등급

```csharp
// Lv n → n+1 에 필요한 EXP (완만한 지수 곡선)
static int ExpToNext(int lv) => (int)(80 + 20 * lv + 2.5 * lv * lv);   // 예: Lv1=102, Lv10=530, Lv30=2930
public static LevelInfo FromTotal(long total) {
    int lv = 1; long rest = total;
    while (rest >= ExpToNext(lv)) { rest -= ExpToNext(lv); lv++; }      // 레벨 최대 ≈ 100 → 루프 비용 무시 가능
    return new LevelInfo(lv, rest, ExpToNext(lv), TierOf(lv));
}
static Tier TierOf(int lv) => lv <= 5 ? Tier.Bronze : lv <= 15 ? Tier.Silver
                            : lv <= 30 ? Tier.Gold : lv <= 50 ? Tier.Platinum : Tier.Diamond;
```
- 레벨/등급은 **저장하지 않고 `totalExp`에서 계산** (곡선 변경 시 데이터 마이그레이션 불필요)
- 등급 보상(초안 3.2 표) 유지: Silver 다크 테마, Gold 우드 테마, Platinum 무료 힌트 +1, Diamond 골드 프로필 테두리
- 곡선 목표: 하루 2~3판 플레이 시 **Silver ≈ 1주, Gold ≈ 한 달** 정도로 시뮬레이션 후 조정

## 3. 저장 데이터 스키마

### 3.1 파일 구성 (`Application.persistentDataPath`)

| 파일 | 내용 | 저장 시점 |
| :-- | :-- | :-- |
| `progress.json` | `UserProgressData` (EXP, 통계, 해금, 일일 기록) | 클리어/설정 변경/앱 일시정지 |
| `snapshot.json` | 진행 중 판(`GameSnapshot`) | 입력 후 디바운스 0.5s, 일시정지 |
| `settings.json` | `SettingsData` | 변경 시 |

### 3.2 `UserProgressData`
```csharp
[Serializable] public class UserProgressData {
    public int schemaVersion = 1;
    public string deviceId;                 // 병합 시 출처 구분
    public long totalExp;
    public int hintBonusDaily; public string hintBonusDate;     // 일일 무료 힌트
    public Stats stats;                     // 난이도별 clear/play/bestTime/totalTime/noMistakeClears
    public List<string> unlockedThemes; public string equippedTheme;
    public int streakDays; public string lastPlayDate;          // yyyy-MM-dd (기준 시간대 고정)
    public List<string> dailyClearedDates;                      // 오늘의 도전 완료일
    public bool adsRemoved;                                     // IAP (광고 제거)
    public HashSet<string> unlockedAchievements;                // 로컬 캐시(오프라인 대비)
    public long updatedAtUtcTicks;
}
```
```csharp
[Serializable] public class GameSnapshot {
    public int schemaVersion = 1;
    public string mode;                     // normal | daily:20261207
    public int difficulty; public int generatorVersion;
    public string puzzle;                   // 81자 "0..9"
    public string solution;                 // 81자 (또는 시드로 재생성)
    public string current;                  // 81자 현재 입력
    public int[] notes;                     // 81 × bitmask
    public byte[] cellFlags;                // given/user/hint/wrong
    public int mistakes, hintsUsed; public float elapsedSec; public bool reviveUsed;
    public List<CommandRecord> undo;        // 최근 50개
}
```

### 3.3 저장 규칙
- **원자적 저장**: `file.tmp`에 쓰기 → `File.Replace`/`Move`로 교체 → 크래시 시 손상 방지, 직전 파일 `.bak` 유지
- **스키마 마이그레이션**: `schemaVersion` 별 `Migrate(n→n+1)` 체인, 알 수 없는 상위 버전은 읽기 전용 경고
- **Unity JsonUtility 한계**: Dictionary/HashSet 미지원 → `List<T>` 사용 또는 `Newtonsoft.Json`(Unity 패키지 `com.unity.nuget.newtonsoft-json`)
- **저장 시점 보장**: `OnApplicationPause(true)`, `OnApplicationFocus(false)`, `OnApplicationQuit` 모두 처리 (Android는 Quit이 호출되지 않을 수 있음)
- **암호화/무결성(선택)**: 단순 XOR/HMAC 수준은 어차피 우회 가능 → 리더보드 조작 방지 목적이면 *증분 상한 검증*으로 충분

## 4. 이어하기 (Resume)
- 앱 시작 시 `snapshot.json` 존재 → 로비에 `[이어하기]` 표시 (난이도/경과시간)
- 새 게임 시작 시 기존 스냅샷이 있으면 확인 팝업 ("진행 중인 게임이 사라집니다")
- 오늘의 도전은 날짜가 바뀌었으면 이어하기 불가 처리 (또는 완료 처리 정책 결정)
- 복원 실패(파싱 오류) 시 스냅샷 삭제 후 로비로 (크래시 루프 방지)

## 5. 클라우드 세이브 병합 (GPGS Saved Games)

충돌은 "기기 변경/두 기기 사용" 시 발생. **덮어쓰기 대신 필드별 병합**:

| 필드 | 병합 규칙 |
| :-- | :-- |
| `totalExp` | **max** (두 기기를 합산하면 중복 집계 위험) |
| `stats.clear/play` | 필드별 **max** |
| `bestTime` | **min** (0은 무시) |
| 해금 목록/업적/오늘의 도전 완료일 | **합집합** |
| `streakDays` | 더 최근 `lastPlayDate`의 값 |
| 설정/장착 테마 | `updatedAtUtcTicks` 최신 값 |
| `adsRemoved` | OR (단, 실제 결제는 Play 결제 복원으로 재검증) |

- 저장 타이밍: 클리어 직후 + 앱 일시정지 시 (너무 잦은 업로드 금지, 최소 30초 간격)
- 로드 타이밍: 로그인 직후 1회 → 병합 → 로컬 저장 → UI 갱신
- 진행 중 스냅샷(`snapshot.json`)은 **클라우드 제외** (기기 간 이어하기 불필요, 용량 절약)
- 파일 크기 제한(Saved Games 약 3MB) 내 → `progress.json`은 수 KB 수준으로 충분

## 6. 개인정보
- 저장 데이터에 이메일/실명 미포함 (GPGS 닉네임은 표시용으로만 사용, 저장 X)
- 데이터 삭제 기능(설정) 제공 → 개인정보 정책/데이터 세이프티와 일치
