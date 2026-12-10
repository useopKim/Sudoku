using System;

namespace Sudoku.Services
{
    /// <summary>전면 광고 노출 정책 (순수 로직). 값은 Remote Config 등으로 조정 가능.</summary>
    public sealed class AdPolicy
    {
        public int MinGamesBeforeFirst = 3;         // 신규 유저 보호
        public int EveryNGames = 2;                 // N판마다
        public int CooldownSec = 180;               // 최소 간격
        public int RewardedGraceSec = 60;           // 보상형 직후 전면 금지

        int _gamesTotal, _gamesSinceLast;
        DateTime _lastInterstitial = DateTime.MinValue, _lastRewarded = DateTime.MinValue;

        public AdPolicy(int gamesAlreadyPlayed = 0) { _gamesTotal = gamesAlreadyPlayed; _gamesSinceLast = gamesAlreadyPlayed; }

        public void NotifyGameFinished() { _gamesTotal++; _gamesSinceLast++; }
        public void MarkRewardedShown(DateTime? now = null) => _lastRewarded = now ?? DateTime.UtcNow;
        public void MarkInterstitialShown(DateTime? now = null) { _lastInterstitial = now ?? DateTime.UtcNow; _gamesSinceLast = 0; }

        public bool CanShowInterstitial(bool adsRemoved, DateTime? now = null)
        {
            var t = now ?? DateTime.UtcNow;
            return !adsRemoved
                && _gamesTotal >= MinGamesBeforeFirst
                && _gamesSinceLast >= EveryNGames
                && (t - _lastInterstitial).TotalSeconds >= CooldownSec
                && (t - _lastRewarded).TotalSeconds >= RewardedGraceSec;
        }
    }
}
