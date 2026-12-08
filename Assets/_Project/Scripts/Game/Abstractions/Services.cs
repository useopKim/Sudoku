using System;

// 서비스 인터페이스는 Game 어셈블리에 둔다 (Game → Services 역참조로 인한 asmdef 순환 방지).
namespace Sudoku.Game
{
    public interface ISaveService
    {
        T Load<T>(string name) where T : class, new();   // 없거나 손상되면 새 인스턴스
        bool Exists(string name);
        void Save<T>(string name, T data) where T : class;
        void Delete(string name);
    }

    public interface IGameServices
    {
        bool IsSignedIn { get; }
        string UserName { get; }
        event Action SignInChanged;
        void Init();                                   // 자동 로그인 시도 (실패해도 게임 진행)
        void SignIn(Action<bool> done);                // 수동 로그인
        void Unlock(string achievementId);
        void Increment(string achievementId, int steps);
        void SubmitScore(string leaderboardId, long score);
        void ShowAchievements();
        void ShowLeaderboard(string leaderboardId);
        void LoadCloud(Action<string> json);           // null = 없음/실패
        void SaveCloud(string json, string description, TimeSpan played, Action<bool> done);
    }

    public interface IAdService
    {
        bool IsRewardedReady { get; }
        float BannerHeightPx { get; }                                  // 배너 표시 중 높이(UI 하단 여백 확보용)
        bool AdsRemoved { get; set; }                                  // 광고 제거 구매 시 배너/전면 차단
        void Init();                                                   // 동의 확인 이후 호출
        void ShowRewarded(string placement, Action<bool> onResult);    // true = 보상 지급
        bool TryShowInterstitial(string placement, Action onClosed);
        void SetBannerVisible(bool visible);
        void NotifyGameFinished();                                     // 전면 광고 빈도 카운트용
    }

    public interface IConsentService
    {
        bool CanRequestAds { get; }
        bool PrivacyOptionsRequired { get; }
        void Gather(Action done);                      // 동의 정보 갱신 + 필요 시 폼 표시
        void ShowPrivacyOptions(Action done);
    }

    public interface IAnalyticsService
    {
        void Log(string name, params (string key, object value)[] args);
    }

    public interface IFeedbackService                  // 오디오 + 햅틱
    {
        void Play(Sfx sfx);
        void Vibrate(int ms);
        void ApplySettings(SettingsData s);
    }

    public enum Sfx { Tap, Place, Wrong, Complete, UnitDone, LevelUp, Hint, Button }

    public interface IIapService
    {
        bool AdsRemoved { get; }
        void Init();
        void BuyRemoveAds(Action<bool> done);
        void Restore(Action<bool> done);
    }
}
