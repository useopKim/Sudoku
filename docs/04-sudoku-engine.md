# 04. 스도쿠 엔진 (생성 · 풀이 · 힌트 · 자동 완성)

[← README](../README.md)

## 1. 자료구조
```csharp
// 셀 인덱스 0..80, row = i / 9, col = i % 9, box = (row / 3) * 3 + col / 3
public static class Geo {
    public static readonly int[][] Peers = BuildPeers();   // 각 셀의 20개 이웃
    public static readonly int[][] Units = BuildUnits();   // 27개 유닛(9행+9열+9박스)
}
// 후보: ushort mask (bit n-1 = 숫자 n 후보). 팝카운트/최하위비트는 BitOperations 활용
```
- 풀이 속도: **행/열/박스 사용 마스크 3종(`ushort[9]`)** 유지 → 후보 = `~(row|col|box) & 0x1FF`

## 2. 유일해 보장 솔버 (필수)

```csharp
// 해를 최대 limit(=2)개까지 센다. 2개 이상이면 "다중해" → 해당 퍼즐 폐기
public int CountSolutions(Grid g, int limit = 2) {
    int count = 0;
    Search(g, ref count, limit);
    return count;
}
void Search(Grid g, ref int count, int limit) {
    int idx = PickMrvCell(g);                // 후보가 가장 적은 빈칸 (MRV)
    if (idx < 0) { count++; return; }        // 빈칸 없음 = 해 1개
    ushort cand = g.Candidates(idx);
    while (cand != 0 && count < limit) {
        int n = LowestBit(cand) + 1; cand &= (ushort)(cand - 1);
        g.Set(idx, n);
        Search(g, ref count, limit);
        g.Clear(idx);
    }
}
```
> 초안의 "백트래킹 정답판 생성 + 빈칸 처리"만으로는 **다중해 퍼즐**이 나옵니다. 칸을 지울 때마다 `CountSolutions == 1`을 확인해야 합니다.

## 3. 퍼즐 생성 파이프라인

```text
1. 완성판 생성: 랜덤 순서 후보로 백트래킹 (rng 주입)
2. 대칭 변환(선택): 숫자 치환/행·열 밴드 셔플/전치 → 다양성↑
3. 칸 제거 루프: 셀 순서를 rng로 셔플
     for idx in order:
        v = g[idx]; g[idx] = 0
        if CountSolutions(g) != 1 → g[idx] = v (복구)
        if given 수 ≤ 목표 하한 → break
4. 등급 판정: TechniqueSolver로 사람 방식 풀이 → 필요한 최고 기법 확인
5. 목표 난이도와 불일치 → 2~4 반복 (최대 시도 횟수 제한, 초과 시 풀 캐시에서 대체)
```

### 난이도 등급 (기법 사다리)

| 등급 | 허용 최고 기법 | 판정 규칙 |
| :-- | :-- | :-- |
| Easy | Naked Single, Hidden Single | 싱글만으로 완전 풀이 |
| Normal | + Naked/Hidden Pair, Pointing/Claiming | 위 기법으로 풀이 가능 |
| Hard | + Naked/Hidden Triple, X-Wing | 〃 |
| Expert | + XY-Wing, Swordfish, (이상은 백트래킹 필요 시 제외 권장) | 〃 |

- **MVP 단순화**: Easy/Normal = 싱글 기반 풀이 가능 여부 + given 수 범위, Hard/Expert = 싱글만으로 안 풀림 + given 수 범위. 이후 기법을 하나씩 추가.
- 기법 풀이가 불가능한 퍼즐(추측 필요)은 **Expert에서도 폐기** (유저가 "찍기"를 강요받지 않도록)

### 성능 / 스레딩
- 모바일에서 Expert 생성은 수백 ms~수 초 가능 → **백그라운드 스레드**에서 생성, UI는 로딩 연출
- **풀 캐시**: 앱 유휴 시 난이도별 3~5판 미리 생성해 메모리/파일에 보관 → "새 게임" 즉시 시작
- 또는 사전 생성 퍼즐을 `StreamingAssets`에 포함 + 런타임 대칭 변환(숫자 치환 등)으로 무한 변형
- `Unity Profiler`/`Stopwatch`로 난이도별 평균·최대 생성 시간 기록 (Step 1 완료 기준)

## 4. 오늘의 도전 (결정적 생성)

```csharp
// UnityEngine.Random / System.Random 은 버전·플랫폼별 결과가 달라질 수 있음 → 자체 PRNG 사용
public sealed class DeterministicRng {
    ulong s;
    public DeterministicRng(ulong seed) { s = seed == 0 ? 0x9E3779B97F4A7C15UL : seed; }
    public ulong NextU64() { s ^= s << 13; s ^= s >> 7; s ^= s << 17; return s; } // xorshift64
    public int Next(int max) => (int)(NextU64() % (ulong)max);
}
// 시드: 기준일 yyyyMMdd (예: 20261207) + 앱 고정 솔트
// 기준 시간대: UTC 또는 KST 중 하나로 고정 (문서화 필수, 현지 자정 기준이면 전 세계 동일 퍼즐 불가)
```
- 시간 변조 대응: 오늘의 도전 **완료 기록은 로컬에 저장**하되, 리더보드/보상은 GPGS 서버 시간(또는 `UnityWebRequest` Date 헤더) 보조 확인(선택)
- **알고리즘 버전 고정**: 생성 로직 수정 시 같은 날짜 퍼즐이 달라짐 → `GeneratorVersion` 상수 관리

## 5. 입력 처리 · 오답 정책

| 정책 | 내용 |
| :-- | :-- |
| 판정 | 입력값 == 정답판[idx]이면 정답, 아니면 오답 (규칙 충돌 여부가 아닌 **정답 일치**) |
| 오답 | 하트 -1, 셀에 빨간 표시로 남음 (지울 때까지 클리어 불가) |
| 메모 자동 제거 | 정답 입력 시 이웃 20셀의 해당 숫자 메모 제거 (Command에 제거 목록 기록 → Undo 시 복원) |
| 클리어 | 모든 셀 == 정답 |

## 6. 힌트 알고리즘

```text
1. 선택 셀이 있고 빈칸이면 → 그 셀 정답 (기법 설명 불필요)
2. 없으면 TechniqueSolver로 "현재 보드에서 적용 가능한 가장 쉬운 기법" 탐색
   우선순위: Naked Single → Hidden Single(행/열/박스) → (그 외 기법의 확정 셀)
3. 같은 우선순위에서는 후보 수가 적은 셀 / 이웃이 많이 채워진 셀 우선
4. 결과: { idx, value, technique, relatedCells[] }  → 2단계 힌트 UI에 사용
```
- 유저가 입력한 **오답이 보드에 있으면** 힌트 대신 "오답 셀 표시" 우선(선택 사항 규칙)
- 후보 계산은 유저 메모가 아니라 **보드 기준**으로 수행

## 7. 자동 완성 판정

```csharp
public bool CanAutoComplete(GameSession s) {
    if (s.HasWrongCell) return false;
    int empty = s.EmptyCount;
    bool few = empty <= Config.AutoCompleteThreshold;       // 기본 15
    bool eightDone = s.CompletedDigitCount >= 8;
    if (!(few || eightDone)) return false;
    return TechniqueSolver.SolvableBySinglesOnly(s.CurrentGrid); // 비싼 연산 → 입력 후 1회, 캐시
}
// 실행: 남은 칸을 정답판 기준으로 0.05s 간격 코루틴으로 채움 (입력 잠금, Undo 비활성)
```
- 판정은 매 프레임이 아니라 **입력 이벤트 시 1회** (결과를 `bool`로 캐시)
- 빈칸이 적을수록 솔버 비용도 작아 부담 없음

## 8. 단위 테스트 (필수)

| 테스트 | 기준 |
| :-- | :-- |
| 유일해 | 난이도별 1,000판 생성 → 전부 `CountSolutions == 1` |
| 등급 일치 | 생성 난이도 == 재판정 등급 |
| 결정성 | 같은 시드 + 같은 `GeneratorVersion` → 동일 퍼즐 100% |
| 힌트 유효성 | 힌트 적용 후 `CountSolutions == 1` 유지 |
| 자동 완성 | 판정 true일 때 싱글만으로 끝까지 해결 가능 |
| 성능 | 난이도별 평균/최악 생성 시간 로그 (CI에서 임계치 초과 시 경고) |
