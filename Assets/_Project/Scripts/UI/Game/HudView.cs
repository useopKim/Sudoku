using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Sudoku.Core;
using Sudoku.Game;

namespace Sudoku.UI
{
    public sealed class HudView : MonoBehaviour
    {
        [SerializeField] Button pause;
        [SerializeField] TMP_Text difficulty, timer;
        [SerializeField] Image[] hearts;                 // 하트 아이콘(최대 MaxMistakes개)
        [SerializeField] GameObject infinite;            // 실수 제한 없음 표시(∞)
        [SerializeField] Color heartFull = new Color(0.9f, 0.2f, 0.25f), heartLost = new Color(0.7f, 0.7f, 0.72f, 0.5f);

        public event Action PauseClicked;
        GameSession _s;

        void Awake() { pause.onClick.AddListener(() => PauseClicked?.Invoke()); }

        public void Bind(GameSession s)
        {
            if (_s != null) { _s.SecondTick -= OnSecond; _s.MistakeMade -= OnMistake; }
            _s = s; s.SecondTick += OnSecond; s.MistakeMade += OnMistake;
            Loc.Changed -= ApplyDifficultyText; Loc.Changed += ApplyDifficultyText; ApplyDifficultyText();
            bool unlimited = s.MaxMistakes <= 0;
            if (infinite != null) infinite.SetActive(unlimited);
            foreach (var h in hearts) h.gameObject.SetActive(!unlimited);
            OnSecond((int)s.Elapsed); RefreshHearts();
        }

        void ApplyDifficultyText()
        {
            if (_s != null) difficulty.text = Loc.T("diff_" + _s.Difficulty.ToString().ToLowerInvariant(), _s.Difficulty.ToString());
        }

        public void Unbind() { Loc.Changed -= ApplyDifficultyText; if (_s != null) { _s.SecondTick -= OnSecond; _s.MistakeMade -= OnMistake; _s = null; } }
        void OnDestroy() => Unbind();

        void OnSecond(int sec) => timer.text = (sec / 60).ToString("00") + ":" + (sec % 60).ToString("00");
        void OnMistake(int _) => RefreshHearts();

        public void RefreshHearts()
        {
            if (_s == null || _s.MaxMistakes <= 0) return;
            int left = _s.HeartsLeft;
            for (int i = 0; i < hearts.Length; i++) hearts[i].color = i < left ? heartFull : heartLost;
        }
    }
}
