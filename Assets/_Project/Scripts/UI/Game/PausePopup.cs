using UnityEngine;
using UnityEngine.UI;
using Sudoku.Game;

namespace Sudoku.UI
{
    public sealed class PausePopup : PopupBase
    {
        [SerializeField] Button resume, newGame, lobby, settings;

        protected override void Awake()
        {
            base.Awake();
            resume.onClick.AddListener(() => GameContext.Current.Flow.ResumeGame());
            newGame.onClick.AddListener(() => ConfirmPopup.Ask(Loc.T("confirm_title", "새 게임"), Loc.T("confirm_abandon", "진행 중인 게임이 사라집니다."), () =>
            {
                var f = GameContext.Current.Flow; var d = f.Session.Difficulty; f.AbandonGame(); f.StartNewGame(d);
            }));
            lobby.onClick.AddListener(() => GameContext.Current.Flow.ExitToLobby());
            settings.onClick.AddListener(() => UIManager.Instance.ShowPopup<SettingsPopup>());
        }

        public override bool OnBack() { GameContext.Current.Flow.ResumeGame(); return true; }   // 뒤로가기 = 계속하기
    }
}
