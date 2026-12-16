using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Sudoku.Game;

namespace Sudoku.UI
{
    public sealed class SettingsPopup : PopupBase
    {
        [SerializeField] Toggle sfx, haptic, highlightRegion, highlightSameNumber, autoRemoveNotes, mistakeLimit, numberFirst, colorBlind;
        [SerializeField] Toggle twoStepHint;                         // 선택
        [SerializeField] Button privacyOptions, removeAds, close, tutorial;   // tutorial: 선택
        [SerializeField] Button[] languageButtons;                   // 선택: Loc.Languages 순서(ko, en, ja, zh). 비워 두면 언어 선택만 숨겨진다
        [SerializeField] Color languageSelected = new Color(0.298f, 0.435f, 1f), languageNormal = new Color(0.929f, 0.941f, 0.973f);

        GameContext Ctx => GameContext.Current;

        protected override void Awake()
        {
            base.Awake();
            Bind(sfx, (s, v) => s.sfx = v); Bind(haptic, (s, v) => s.haptic = v);
            Bind(highlightRegion, (s, v) => s.highlightRegion = v); Bind(highlightSameNumber, (s, v) => s.highlightSameNumber = v);
            Bind(autoRemoveNotes, (s, v) => s.autoRemoveNotes = v); Bind(mistakeLimit, (s, v) => s.mistakeLimit = v);
            Bind(numberFirst, (s, v) => s.numberFirstInput = v); Bind(colorBlind, (s, v) => s.colorBlind = v);
            if (twoStepHint != null) Bind(twoStepHint, (s, v) => s.twoStepHint = v);
            if (tutorial != null) tutorial.onClick.AddListener(() => UIManager.Instance.ShowPopup<TutorialPopup>());
            close.onClick.AddListener(Close);
            if (languageButtons != null)
                for (int i = 0; i < languageButtons.Length && i < Loc.Languages.Length; i++)
                {
                    if (languageButtons[i] == null) continue;
                    string code = Loc.Languages[i];
                    var label = languageButtons[i].GetComponentInChildren<TMP_Text>(true);
                    if (label != null) label.text = Loc.NativeName(code);          // 각 언어 이름은 자국어로 고정 표기
                    languageButtons[i].onClick.AddListener(() => SetLanguage(code));
                }
            privacyOptions.onClick.AddListener(() => Ctx.Consent.ShowPrivacyOptions(null));        // UMP 재진입(필수)
            removeAds.onClick.AddListener(() => Ctx.Iap.BuyRemoveAds(ok => { if (ok) { Ctx.Progress.adsRemoved = true; Ctx.Ads.AdsRemoved = true; Ctx.Flow.SaveProgress(); Refresh(); } }));
        }

        void Bind(Toggle t, System.Action<SettingsData, bool> set)
        {
            t.onValueChanged.AddListener(v =>
            {
                set(Ctx.Settings, v); Ctx.Save.Save(GameContext.SettingsFile, Ctx.Settings); Ctx.Feedback.ApplySettings(Ctx.Settings);
            });
        }

        /// <summary>언어 변경: 저장 → 문구 다시 로드(Loc.Changed 로 화면이 즉시 갱신됨).</summary>
        void SetLanguage(string code)
        {
            if (Ctx == null || Loc.Language == code) return;
            Ctx.Settings.language = code;
            Ctx.Save.Save(GameContext.SettingsFile, Ctx.Settings);
            Loc.Load(code);
            Ctx.Analytics.Log("language_changed", ("lang", code));
            RefreshLanguageButtons();
        }

        void RefreshLanguageButtons()
        {
            if (languageButtons == null) return;
            for (int i = 0; i < languageButtons.Length && i < Loc.Languages.Length; i++)
            {
                var b = languageButtons[i]; if (b == null) continue;
                bool on = Loc.Language == Loc.Languages[i];
                var img = b.GetComponent<Image>(); if (img != null) img.color = on ? languageSelected : languageNormal;
                var label = b.GetComponentInChildren<TMP_Text>(true); if (label != null) label.color = on ? Color.white : new Color(0.07f, 0.09f, 0.17f);
            }
        }

        protected override void OnShown() => Refresh();

        void Refresh()
        {
            var s = Ctx.Settings;
            sfx.SetIsOnWithoutNotify(s.sfx); haptic.SetIsOnWithoutNotify(s.haptic);
            highlightRegion.SetIsOnWithoutNotify(s.highlightRegion); highlightSameNumber.SetIsOnWithoutNotify(s.highlightSameNumber);
            autoRemoveNotes.SetIsOnWithoutNotify(s.autoRemoveNotes); mistakeLimit.SetIsOnWithoutNotify(s.mistakeLimit);
            numberFirst.SetIsOnWithoutNotify(s.numberFirstInput); colorBlind.SetIsOnWithoutNotify(s.colorBlind);
            if (twoStepHint != null) twoStepHint.SetIsOnWithoutNotify(s.twoStepHint);
            privacyOptions.gameObject.SetActive(Ctx.Consent.PrivacyOptionsRequired);
            removeAds.gameObject.SetActive(!Ctx.Progress.adsRemoved);
            RefreshLanguageButtons();
        }
    }
}
