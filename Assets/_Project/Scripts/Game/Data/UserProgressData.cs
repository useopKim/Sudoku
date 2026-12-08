using System;
using System.Collections.Generic;

namespace Sudoku.Game
{
    [Serializable] public class DifficultyStats { public int played, cleared, noMistakeClears, bestTimeSec, totalTimeSec; }
    [Serializable] public class IncrementOp { public string id; public int steps; }

    /// <summary>GPGS 미로그인 상태에서 쌓인 업적/점수 (로그인 시 플러시).</summary>
    [Serializable]
    public class PendingOps
    {
        public List<string> achievements = new List<string>();
        public List<IncrementOp> increments = new List<IncrementOp>();
        public long lastScore = -1;
    }

    /// <summary>영구 저장 데이터 (progress.json). Dictionary/HashSet 미사용(JsonUtility 호환).</summary>
    [Serializable]
    public class UserProgressData
    {
        public const int CurrentSchema = 1;

        public int schemaVersion = CurrentSchema;
        public string deviceId;
        public long totalExp;
        public DifficultyStats[] stats = new DifficultyStats[4];
        public List<string> unlockedThemes = new List<string> { "light" };
        public string equippedTheme = "light";
        public int streakDays;
        public string lastPlayDate;                                    // yyyy-MM-dd (DailyChallenge 기준 시간대)
        public List<string> dailyClearedDates = new List<string>();
        public List<string> claimedMonths = new List<string>();        // 월간 보상 수령 월(yyyy-MM)
        public string bonusHintDate;                                   // 일일 무료 보너스 힌트 수령일
        public bool adsRemoved;
        public bool tutorialDone;
        public List<string> unlockedAchievements = new List<string>();
        public PendingOps pending = new PendingOps();
        public long updatedAtUtcTicks;

        public void EnsureDefaults()
        {
            if (string.IsNullOrEmpty(deviceId)) deviceId = Guid.NewGuid().ToString("N");
            if (stats == null || stats.Length != 4) stats = new DifficultyStats[4];
            for (int i = 0; i < stats.Length; i++) if (stats[i] == null) stats[i] = new DifficultyStats();
            unlockedThemes ??= new List<string> { "light" };
            dailyClearedDates ??= new List<string>();
            claimedMonths ??= new List<string>();
            unlockedAchievements ??= new List<string>();
            pending ??= new PendingOps();
            pending.achievements ??= new List<string>();
            pending.increments ??= new List<IncrementOp>();
        }

        public int TotalCleared { get { int n = 0; foreach (var s in stats) n += s.cleared; return n; } }
        public void Touch() => updatedAtUtcTicks = DateTime.UtcNow.Ticks;
    }
}
