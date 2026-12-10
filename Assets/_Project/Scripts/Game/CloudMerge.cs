using System;
using System.Linq;

namespace Sudoku.Game
{
    /// <summary>로컬/클라우드 진행 데이터 병합. 덮어쓰기 대신 필드별 규칙(max/min/합집합/최신) 적용.</summary>
    public static class CloudMerge
    {
        public static UserProgressData Merge(UserProgressData local, UserProgressData remote)
        {
            local.EnsureDefaults(); if (remote == null) return local; remote.EnsureDefaults();
            var m = new UserProgressData { deviceId = local.deviceId, pending = local.pending };

            m.totalExp = Math.Max(local.totalExp, remote.totalExp);                        // 합산 금지(중복 집계 위험)
            for (int i = 0; i < 4; i++)
            {
                DifficultyStats a = local.stats[i], b = remote.stats[i];
                m.stats[i] = new DifficultyStats
                {
                    played = Math.Max(a.played, b.played), cleared = Math.Max(a.cleared, b.cleared),
                    noMistakeClears = Math.Max(a.noMistakeClears, b.noMistakeClears),
                    totalTimeSec = Math.Max(a.totalTimeSec, b.totalTimeSec),
                    bestTimeSec = a.bestTimeSec == 0 ? b.bestTimeSec : b.bestTimeSec == 0 ? a.bestTimeSec : Math.Min(a.bestTimeSec, b.bestTimeSec)
                };
            }
            m.unlockedThemes = local.unlockedThemes.Union(remote.unlockedThemes).ToList();
            m.unlockedAchievements = local.unlockedAchievements.Union(remote.unlockedAchievements).ToList();
            m.dailyClearedDates = local.dailyClearedDates.Union(remote.dailyClearedDates).OrderBy(x => x, StringComparer.Ordinal).ToList();
            m.claimedMonths = local.claimedMonths.Union(remote.claimedMonths).OrderBy(x => x, StringComparer.Ordinal).ToList();
            m.adsRemoved = local.adsRemoved || remote.adsRemoved;      // 실제 구매는 스토어 복원으로 재검증
            m.tutorialDone = local.tutorialDone || remote.tutorialDone;
            m.bonusHintDate = string.CompareOrdinal(local.bonusHintDate, remote.bonusHintDate) >= 0 ? local.bonusHintDate : remote.bonusHintDate;

            int cmp = string.CompareOrdinal(local.lastPlayDate, remote.lastPlayDate);          // yyyy-MM-dd 는 사전순 = 날짜순
            var s = cmp > 0 ? local : cmp < 0 ? remote : (local.streakDays >= remote.streakDays ? local : remote);
            m.streakDays = s.streakDays; m.lastPlayDate = s.lastPlayDate;

            var latest = local.updatedAtUtcTicks >= remote.updatedAtUtcTicks ? local : remote;
            m.equippedTheme = latest.equippedTheme;
            m.updatedAtUtcTicks = Math.Max(local.updatedAtUtcTicks, remote.updatedAtUtcTicks);
            m.EnsureDefaults();
            return m;
        }
    }
}
