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
        }
    }
}
