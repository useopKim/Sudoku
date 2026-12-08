using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Sudoku.Game;

namespace Sudoku.UI
{
    public sealed class ToolbarView : MonoBehaviour
    {
        [SerializeField] Button undo, erase, note, hint, autoNotes;
        [SerializeField] TMP_Text noteState, hintCount;
        [SerializeField] GameObject hintAdIcon, hintRevealMark, autoNotesAdIcon;   // 힌트 안내 중 '정답 보기' 표시, 자동 메모 [AD] 아이콘

        public event Action UndoClicked, EraseClicked, NoteClicked, HintClicked, AutoNotesClicked;

        void Awake()
        {
            undo.onClick.AddListener(() => UndoClicked?.Invoke());
            erase.onClick.AddListener(() => EraseClicked?.Invoke());
            note.onClick.AddListener(() => NoteClicked?.Invoke());
            hint.onClick.AddListener(() => HintClicked?.Invoke());
            if (autoNotes != null) autoNotes.onClick.AddListener(() => AutoNotesClicked?.Invoke());
        }

        public void Refresh(GameSession s)
        {
            undo.interactable = s.CanUndo;
            if (noteState != null) noteState.text = s.NoteMode ? "ON" : "OFF";
            bool free = s.FreeHintsLeft > 0;
            if (hintCount != null) { hintCount.gameObject.SetActive(free); hintCount.text = s.FreeHintsLeft.ToString(); }
            bool pending = s.PendingHint.HasValue;
            if (hintAdIcon != null) hintAdIcon.SetActive(!free && !pending);   // 무료 힌트 소진 시 [AD] (안내 중에는 정답 공개가 무료)
            if (hintRevealMark != null) hintRevealMark.SetActive(pending);
            if (autoNotes != null) autoNotes.interactable = !s.AutoNotesUsed;
            if (autoNotesAdIcon != null) autoNotesAdIcon.SetActive(!s.AutoNotesUsed);
        }
    }
}
