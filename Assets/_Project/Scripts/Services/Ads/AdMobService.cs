// Scripting Define Symbols에 SUDOKU_ADMOB 추가 + Google Mobile Ads Unity Plugin 임포트 후 활성화.
// 플러그인에 asmdef가 있으면 Sudoku.Services.asmdef의 references에 GoogleMobileAds 어셈블리를 추가한다.
#if SUDOKU_ADMOB
using System;
using System.Threading.Tasks;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;
using Sudoku.Game;

namespace Sudoku.Services
{
    /// <summary>UMP 동의. Gather 완료 후 CanRequestAds가 true일 때만 AdMobService.Init을 호출할 것.</summary>
    public sealed class ConsentService : IConsentService
    {
        public bool CanRequestAds => ConsentInformation.CanRequestAds();
        public bool PrivacyOptionsRequired => ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

        public void Gather(Action done)
        {
            ConsentInformation.Update(new ConsentRequestParameters(), updateError =>
            {
                if (updateError != null) { Debug.LogWarning("[UMP] " + updateError.Message); done?.Invoke(); return; }
                ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                {
                    if (formError != null) Debug.LogWarning("[UMP] " + formError.Message);
                    done?.Invoke();
                });
            });
        }

        public void ShowPrivacyOptions(Action done) => ConsentForm.ShowPrivacyOptionsForm(_ => done?.Invoke());
    }

    public sealed class AdMobService : IAdService
    {
        readonly AdPolicy _policy;
        RewardedAd _rewarded; InterstitialAd _inter; BannerView _banner;
        bool _initialized, _bannerWanted; int _rewardedRetry, _interRetry;

        public AdMobService(AdPolicy policy) { _policy = policy; }

        public bool AdsRemoved { get; set; }
        public bool IsRewardedReady => _rewarded != null && _rewarded.CanShowAd();
        public float BannerHeightPx => _banner != null && _bannerWanted ? _banner.GetHeightInPixels() : 0f;

        public void Init()
        {
            if (_initialized) return;
            MobileAds.RaiseAdEventsOnUnityMainThread = true;             // 콜백을 메인 스레드로
            MobileAds.Initialize(_ =>
            {
                _initialized = true; LoadRewarded(); LoadInterstitial();
                if (_bannerWanted) CreateBanner();
            });
        }

        // ───────── 보상형 ─────────
        void LoadRewarded()
        {
            if (!_initialized) return;
            RewardedAd.Load(AdIds.Rewarded, new AdRequest(), (ad, err) =>
            {
                if (err != null || ad == null) { Retry(ref _rewardedRetry, LoadRewarded); return; }
                _rewarded = ad; _rewardedRetry = 0;
            });
        }

        public void ShowRewarded(string placement, Action<bool> onResult)
        {
            if (!IsRewardedReady) { onResult(false); LoadRewarded(); return; }
            var ad = _rewarded; _rewarded = null; bool earned = false;
            ad.OnAdFullScreenContentClosed += () => { AudioListener.pause = false; _policy.MarkRewardedShown(); LoadRewarded(); onResult(earned); };
            ad.OnAdFullScreenContentFailed += err => { AudioListener.pause = false; LoadRewarded(); onResult(false); };
            AudioListener.pause = true;
            ad.Show(_ => earned = true);                                  // 보상은 콜백 기준으로만 지급
        }

        // ───────── 전면 ─────────
        void LoadInterstitial()
        {
            if (!_initialized || AdsRemoved) return;
            InterstitialAd.Load(AdIds.Interstitial, new AdRequest(), (ad, err) =>
            {
                if (err != null || ad == null) { Retry(ref _interRetry, LoadInterstitial); return; }
                _inter = ad; _interRetry = 0;
            });
        }

        public bool TryShowInterstitial(string placement, Action onClosed)
        {
            if (_inter == null || !_inter.CanShowAd() || !_policy.CanShowInterstitial(AdsRemoved)) return false;
            var ad = _inter; _inter = null;
            ad.OnAdFullScreenContentClosed += () => { AudioListener.pause = false; _policy.MarkInterstitialShown(); LoadInterstitial(); onClosed?.Invoke(); };
            ad.OnAdFullScreenContentFailed += err => { AudioListener.pause = false; LoadInterstitial(); onClosed?.Invoke(); };
            AudioListener.pause = true;
            ad.Show();
            return true;
        }

        // ───────── 배너 (적응형, 하단) ─────────
        public void SetBannerVisible(bool visible)
        {
            _bannerWanted = visible && !AdsRemoved;
            if (!_initialized) return;
            if (_bannerWanted) { if (_banner == null) CreateBanner(); else _banner.Show(); }
            else if (_banner != null) _banner.Hide();
        }

        void CreateBanner()
        {
            var size = AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(AdSize.FullWidth);
            _banner = new BannerView(AdIds.Banner, size, AdPosition.Bottom);
            _banner.LoadAd(new AdRequest());
        }

        public void NotifyGameFinished() => _policy.NotifyGameFinished();

        // 지수 백오프 재시도 (5s → 10s → 20s … 최대 60s). async 메서드는 ref 인자를 못 받으므로 분리.
        void Retry(ref int attempt, Action load)
        {
            int delay = Math.Min(60, 5 * (1 << Math.Min(attempt, 4))); attempt++;
            DelayThen(delay, load);
        }

        static async void DelayThen(int seconds, Action action)
        {
            await Task.Delay(seconds * 1000);
            action();
        }
    }
}
#endif
