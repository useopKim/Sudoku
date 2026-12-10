using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Sudoku.Game;

namespace Sudoku.UI
{
    public sealed class ThemeItemView : MonoBehaviour
    {
        [SerializeField] Button select, adTrial;
        [SerializeField] TMP_Text title, status;
        [SerializeField] Image previewBg, previewAccent;
        [SerializeField] GameObject lockedOverlay, equippedMark;

        public void Bind(ThemeData t, bool unlocked, bool equipped, bool trial, Action onSelect, Action onTrial)
        {
            title.text = Loc.T("theme_" + t.id, t.id);
            previewBg.color = t.bg; previewAccent.color = t.textUser;
            lockedOverlay.SetActive(!unlocked);
            equippedMark.SetActive(equipped);
            status.text = unlocked ? (equipped ? Loc.T("theme_equipped", "사용 중") : "")
                        : trial ? Loc.T("theme_trial_active", "체험 중")
                        : Loc.Fmt("theme_locked", "Lv.{0} 달성 시 해금", ThemeRules.RequiredLevel(t.id));
            adTrial.gameObject.SetActive(!unlocked && !trial);
            select.interactable = unlocked || trial;
            select.onClick.RemoveAllListeners(); adTrial.onClick.RemoveAllListeners();
            select.onClick.AddListener(() => onSelect());
            adTrial.onClick.AddListener(() => onTrial());
        }
    }
}
