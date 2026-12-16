using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Sudoku.Game;

namespace Sudoku.UI
{
    public sealed class LobbyPanel : PanelBase
    {
        [Header("Top")]
        [SerializeField] TMP_Text nickname, levelText, tierText, expText;
        [SerializeField] Slider expBar; [SerializeField] Image tierBadge;
        [SerializeField] Color[] tierColors = new Color[5];               // Bronze → Diamond
        [Header("Main")]
        [SerializeField] DailyCard daily;
        [SerializeField] Button resume, newGame;
        [SerializeField] TMP_Text resumeLabel;
        [Header("Nav")]
        [SerializeField] Button settings, achievements, leaderboard, stats, signIn;
        [SerializeField] Button theme, calendar;                          // 선택: 연결하지 않으면 무시

        GameContext _ctx;

        void Start()
        {
            _ctx = GameContext.Current; if (_ctx == null) return;
            newGame.onClick.AddListener(OnNewGame);
            resume.onClick.AddListener(() => { if (!_ctx.Flow.Resume()) Refresh(); });
            settings.onClick.AddListener(() => UIManager.Instance.ShowPopup<SettingsPopup>());
            stats.onClick.AddListener(() => UIManager.Instance.ShowPopup<StatsPopup>());
            if (theme != null) theme.onClick.AddListener(() => UIManager.Instance.ShowPopup<ThemePopup>());
            if (calendar != null) calendar.onClick.AddListener(() => UIManager.Instance.ShowPopup<CalendarPopup>());
            achievements.onClick.AddListener(() => WithSignIn(_ctx.Games.ShowAchievements));
            leaderboard.onClick.AddListener(() => WithSignIn(() => _ctx.Games.ShowLeaderboard(Lb.TotalExp)));
            signIn.onClick.AddListener(() => _ctx.Games.SignIn(_ => Refresh()));
            _ctx.Games.SignInChanged += Refresh;
            Loc.Changed += Refresh;                                  // 언어 변경 시 동적 문구(등급/이어하기/오늘의 도전) 갱신
            if (IsVisible) Refresh();
        }

        void OnDestroy() { Loc.Changed -= Refresh; if (_ctx != null) _ctx.Games.SignInChanged -= Refresh; }

        protected override void OnShown() => Refresh();

        void OnNewGame()
        {
            if (_ctx.Flow.HasSnapshot)
                ConfirmPopup.Ask(Loc.T("confirm_title", "새 게임"), Loc.T("confirm_abandon", "진행 중인 게임이 사라집니다."),
                    () => UIManager.Instance.ShowPopup<DifficultyPopup>());
            else UIManager.Instance.ShowPopup<DifficultyPopup>();
        }

        void WithSignIn(System.Action action)
        {
            if (_ctx.Games.IsSignedIn) action(); else _ctx.Games.SignIn(ok => { if (ok) action(); else Toast.Show(Loc.T("toast_signin_failed", "로그인하지 못했어요.")); });
        }

        public void Refresh()
        {
            if (_ctx == null) return;
            var li = ExpCalculator.FromTotal(_ctx.Progress.totalExp);
            levelText.text = "Lv." + li.Level;
            tierText.text = Loc.T("tier_" + li.Tier.ToString().ToLowerInvariant(), li.Tier.ToString());
            expText.text = li.ExpInto + " / " + li.ExpNeeded;
            expBar.value = li.Progress;
            if (tierBadge != null && (int)li.Tier < tierColors.Length) tierBadge.color = tierColors[(int)li.Tier];

            bool signed = _ctx.Games.IsSignedIn;
            nickname.text = signed ? _ctx.Games.UserName : Loc.T("guest", "게스트");
            signIn.gameObject.SetActive(!signed);

            bool has = _ctx.Flow.HasSnapshot;
            resume.gameObject.SetActive(has);
            if (has)
            {
                var snap = _ctx.Save.Load<GameSnapshot>(GameContext.SnapshotFile);
                int sec = (int)snap.elapsedSec;
                resumeLabel.text = Loc.T("resume", "이어하기") + " · " +
                    Loc.T("diff_" + ((Sudoku.Core.Difficulty)snap.difficulty).ToString().ToLowerInvariant(), ((Sudoku.Core.Difficulty)snap.difficulty).ToString()) +
                    " " + (sec / 60).ToString("00") + ":" + (sec % 60).ToString("00");
            }
            daily.Refresh();
        }
    }
}
