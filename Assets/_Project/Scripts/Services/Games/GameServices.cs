using System;
using System.Collections.Generic;
using UnityEngine;
using Sudoku.Game;

namespace Sudoku.Services
{
    /// <summary>논리 키 → GPGS 콘솔 ID 매핑. Play Console에서 발급된 ID로 교체.</summary>
    public static class GpgsIds
    {
        public static readonly Dictionary<string, string> Achievements = new Dictionary<string, string>
        {
            { Ach.FirstClear,   "REPLACE_ACH_FIRST_CLEAR" },
            { Ach.Perfectionist,"REPLACE_ACH_PERFECTIONIST" },
            { Ach.SpeedRunner,  "REPLACE_ACH_SPEED_RUNNER" },
            { Ach.ExpertClear,  "REPLACE_ACH_EXPERT_CLEAR" },
            { Ach.TierSilver,   "REPLACE_ACH_TIER_SILVER" },
            { Ach.TierGold,     "REPLACE_ACH_TIER_GOLD" },
            { Ach.TierPlatinum, "REPLACE_ACH_TIER_PLATINUM" },
            { Ach.TierDiamond,  "REPLACE_ACH_TIER_DIAMOND" },
            { Ach.Lover,        "REPLACE_ACH_LOVER_INCREMENTAL" },
            { Ach.DailyHero,    "REPLACE_ACH_DAILY_INCREMENTAL" },
            { Ach.Streak,       "REPLACE_ACH_STREAK_INCREMENTAL" },
        };
        public static readonly Dictionary<string, string> Leaderboards = new Dictionary<string, string>
        {
            { Lb.TotalExp, "REPLACE_LB_TOTAL_EXP" },
        };
        public const string CloudFile = "sudoku_progress";
    }

    /// <summary>에디터/비GPGS 빌드용. 항상 게스트로 동작.</summary>
    public sealed class MockGameServices : IGameServices
    {
        public bool IsSignedIn { get; private set; }
        public string UserName => IsSignedIn ? "Editor Player" : "";
        public event Action SignInChanged;
        public void Init() { }
        public void SignIn(Action<bool> done) { IsSignedIn = true; SignInChanged?.Invoke(); done?.Invoke(true); }
        public void Unlock(string id) => Debug.Log("[GPGS Mock] unlock " + id);
        public void Increment(string id, int steps) => Debug.Log($"[GPGS Mock] increment {id} +{steps}");
        public void SubmitScore(string id, long score) => Debug.Log($"[GPGS Mock] score {id} = {score}");
        public void ShowAchievements() => Debug.Log("[GPGS Mock] show achievements");
        public void ShowLeaderboard(string id) => Debug.Log("[GPGS Mock] show leaderboard " + id);
        public void LoadCloud(Action<string> json) => json(null);
        public void SaveCloud(string json, string description, TimeSpan played, Action<bool> done) => done?.Invoke(true);
    }
}
