using System;
using UnityEngine;
using Sudoku.Game;

namespace Sudoku.Services
{
    /// <summary>에디터/비AdMob 빌드용. 보상형은 즉시 지급.</summary>
    public sealed class MockAdService : IAdService, IConsentService
    {
        readonly AdPolicy _policy;
        public MockAdService(AdPolicy policy) { _policy = policy; }

        public bool IsRewardedReady => true;
        public float BannerHeightPx => 0f;
        public bool AdsRemoved { get; set; }
        public void Init() { }
        public void ShowRewarded(string placement, Action<bool> onResult) { Debug.Log("[Ad Mock] rewarded " + placement); _policy.MarkRewardedShown(); onResult(true); }
        public bool TryShowInterstitial(string placement, Action onClosed)
        {
            if (!_policy.CanShowInterstitial(AdsRemoved)) return false;
            Debug.Log("[Ad Mock] interstitial " + placement); _policy.MarkInterstitialShown(); onClosed?.Invoke(); return true;
        }
        public void SetBannerVisible(bool visible) { }
        public void NotifyGameFinished() => _policy.NotifyGameFinished();

        // IConsentService
        public bool CanRequestAds => true;
        public bool PrivacyOptionsRequired => false;
        public void Gather(Action done) => done?.Invoke();
        public void ShowPrivacyOptions(Action done) => done?.Invoke();
    }
}
