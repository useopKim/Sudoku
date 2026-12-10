using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Sudoku.Game;

namespace Sudoku.UI
{
    public sealed class ResultPopup : PopupBase
    {
        [SerializeField] TMP_Text title, stats, expGain, levelText;
        [SerializeField] GameObject[] stars = new GameObject[3];
        [SerializeField] GameObject expArea;
        [SerializeField] Slider expBar;
        [SerializeField] Button doubleExp, newGame, lobby;
        [SerializeField] GameObject doubleAdIcon;

        GameFlow Flow => GameContext.Current.Flow;
        ResultInfo _info; Coroutine _anim; bool _levelPopupShown;

        protected override void Awake()
        {
            base.Awake();
            doubleExp.onClick.AddListener(OnDouble);
            newGame.onClick.AddListener(() => { var d = _info.Result.Difficulty; Flow.LeaveResult(() => Flow.StartNewGame(d)); });
            lobby.onClick.AddListener(() => Flow.LeaveResult(Flow.ExitToLobby));
        }

        public override bool OnBack() { Flow.LeaveResult(Flow.ExitToLobby); return true; }

        protected override void OnShown()
        {
            _info = Flow.LastResult; if (_info == null) return;
            _levelPopupShown = false;
            var r = _info.Result;
            title.text = _info.Victory ? Loc.T("result_clear", "클리어!") : Loc.T("result_over", "게임 오버");
            int sec = (int)r.ElapsedSec;
            stats.text = Loc.T("time", "시간") + " " + (sec / 60).ToString("00") + ":" + (sec % 60).ToString("00") + "   "
                       + Loc.T("mistakes", "실수") + " " + r.Mistakes + "   " + Loc.T("hints", "힌트") + " " + r.HintsUsed;

            for (int i = 0; i < stars.Length; i++) stars[i].SetActive(_info.Victory && i < _info.Stars);
            expArea.SetActive(_info.Victory);
            doubleExp.gameObject.SetActive(_info.Victory);
            doubleExp.interactable = _info.Victory && !_info.Doubled;

            if (_info.Victory) { expGain.text = "+" + _info.ExpGained + " EXP"; Animate(_info.Before, _info.After, true); }
        }

        void OnDouble()
        {
            var prev = _info.After;
            Flow.ClaimDoubleExp(ok =>
            {
                if (!ok) { Toast.Show(Loc.T("toast_ad_not_ready", "광고를 불러오는 중이에요. 잠시 후 다시 시도해 주세요.")); return; }
                doubleExp.interactable = false; expGain.text = "+" + _info.ExpGained + " EXP (x2)";
                Animate(prev, _info.After, false);
            });
        }

        void Animate(LevelInfo from, LevelInfo to, bool announce)
        {
            if (_anim != null) StopCoroutine(_anim);
            _anim = StartCoroutine(AnimateRoutine(from, to, announce));
        }

        /// <summary>경험치 게이지 상승. 레벨업 시 게이지를 가득 채운 뒤 0부터 이어서 채운다.</summary>
        IEnumerator AnimateRoutine(LevelInfo from, LevelInfo to, bool announce)
        {
            int lv = from.Level; float cur = from.Progress;
            levelText.text = "Lv." + lv; expBar.value = cur;
            while (true)
            {
                float target = lv == to.Level ? to.Progress : 1f;
                float dur = Mathf.Max(0.15f, (target - cur) * 0.8f);
                for (float t = 0; t < dur; t += Time.unscaledDeltaTime) { expBar.value = Mathf.Lerp(cur, target, t / dur); yield return null; }
                expBar.value = target;
                if (lv == to.Level) break;
                lv++; cur = 0f; levelText.text = "Lv." + lv; expBar.value = 0f;
                GameContext.Current.Feedback.Play(Sfx.LevelUp);
            }
            if (announce && !_levelPopupShown && (_info.LevelUp || _info.TierUp || _info.NewThemes.Count > 0)) { _levelPopupShown = true; LevelUpPopup.Show(_info); }
        }
    }
}
