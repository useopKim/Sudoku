namespace Sudoku.Game
{
    /// <summary>서비스/데이터 컨테이너 (Bootstrap이 생성해 주입). UI는 GameContext.Current로 접근.</summary>
    public sealed class GameContext
    {
        public static GameContext Current { get; set; }

        public ISaveService Save;
        public IGameServices Games;
        public IAdService Ads;
        public IConsentService Consent;
        public IAnalyticsService Analytics;
        public IFeedbackService Feedback;
        public IIapService Iap;

        public UserProgressData Progress;
        public SettingsData Settings;
        public BalanceSettings Balance;
        public PuzzlePool Pool;
        public GameFlow Flow;

        public const string ProgressFile = "progress", SnapshotFile = "snapshot", SettingsFile = "settings";
    }

    /// <summary>게임 서비스 논리 키. 실제 GPGS ID 매핑은 GpgsService(Services/Games)가 담당.</summary>
    public static class Ach
    {
        public const string FirstClear = "first_clear", Perfectionist = "perfectionist", SpeedRunner = "speed_runner",
            ExpertClear = "expert_clear", TierSilver = "tier_silver", TierGold = "tier_gold",
            TierPlatinum = "tier_platinum", TierDiamond = "tier_diamond",
            Lover = "lover" /* 단계형: 클리어 수 */, DailyHero = "daily_hero" /* 단계형 */, Streak = "streak" /* 단계형 */;
    }

    public static class Lb { public const string TotalExp = "total_exp"; }
}
