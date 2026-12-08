using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Sudoku.Game;

namespace Sudoku.Services
{
    /// <summary>Boot 씬의 진입점. 서비스 생성·주입 후 Main 씬으로 이동한다. (03-architecture §6 부팅 순서)</summary>
    public sealed class Bootstrap : MonoBehaviour
    {
        [SerializeField] BalanceConfigAsset balanceAsset;
        [SerializeField] string mainScene = "Main";
        [SerializeField, Tooltip("동의 폼 대기 최대 시간(초). 초과 시 광고 없이 진행")] float consentTimeout = 8f;

        async void Start()
        {
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            // 1. 로컬 데이터 먼저 로드 (UI는 즉시 사용 가능)
            var save = new LocalSaveService();
            var ctx = new GameContext
            {
                Save = save,
                Progress = save.Load<UserProgressData>(GameContext.ProgressFile),
                Settings = save.Load<SettingsData>(GameContext.SettingsFile),
                Balance = balanceAsset != null ? balanceAsset.Settings : new BalanceSettings(),
                Pool = new PuzzlePool(2),
                Analytics = new AnalyticsService(),
            };
            ctx.Progress.EnsureDefaults();
            ThemeRules.UnlockByLevel(ctx.Progress, ExpCalculator.FromTotal(ctx.Progress.totalExp).Level);   // 레벨 기준 테마 보정
            GameContext.Current = ctx;

            // 2. 피드백(사운드/햅틱) + 설정 적용
            var feedback = gameObject.AddComponent<FeedbackService>();
            feedback.ApplySettings(ctx.Settings); ctx.Feedback = feedback;

            // 3. 광고/동의/GPGS 구현 선택 (에디터·미설치 환경은 Mock)
            var policy = new AdPolicy(ctx.Progress.TotalCleared);
#if SUDOKU_ADMOB && !UNITY_EDITOR
            ctx.Ads = new AdMobService(policy); ctx.Consent = new ConsentService();
#else
            var mock = new MockAdService(policy); ctx.Ads = mock; ctx.Consent = mock;
#endif
#if SUDOKU_GPGS && !UNITY_EDITOR
            ctx.Games = new GpgsService();
#else
            ctx.Games = new MockGameServices();
#endif
            ctx.Ads.AdsRemoved = ctx.Progress.adsRemoved;
            ctx.Iap = new NullIapService(ctx.Progress, ctx.Ads); ctx.Iap.Init();

            // 4. UMP 동의 → 5. 동의 이후에만 광고 초기화 (타임아웃 시 광고 없이 진행)
            var consentDone = new TaskCompletionSource<bool>();
            ctx.Consent.Gather(() => consentDone.TrySetResult(true));
            await Task.WhenAny(consentDone.Task, Task.Delay((int)(consentTimeout * 1000)));
            if (ctx.Consent.CanRequestAds) ctx.Ads.Init();

            // 6. GPGS 자동 로그인 (UI를 막지 않음), GameFlow 시작
            ctx.Flow = gameObject.AddComponent<GameFlow>();
            ctx.Flow.Init(ctx);          // SignInChanged 구독이 먼저 이뤄져야 하므로 Games.Init보다 앞
            ctx.Games.Init();
            ctx.Analytics.Log("app_open");

            SceneManager.LoadScene(mainScene);
        }
    }
}
