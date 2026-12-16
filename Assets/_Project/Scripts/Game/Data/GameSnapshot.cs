using System;

namespace Sudoku.Game
{
    /// <summary>진행 중인 판 (snapshot.json). Undo 스택은 저장하지 않는다(복원 후 Undo 불가).</summary>
    [Serializable]
    public class GameSnapshot
    {
        public int schemaVersion = 1;
        public string mode;                 // "normal" | "daily:yyyy-MM-dd"
        public int difficulty;
        public int generatorVersion;
        public string puzzle;               // givens 81자
        public string solution;             // 81자
        public string current;              // 현재 값 81자
        public int[] notes;                 // 81 × 비트마스크
        public string hintFlags;            // 81자 '0'/'1'
        public int mistakes, hintsUsed, freeHintsLeft;
        public float elapsedSec;
        public bool reviveUsed, autoNotesUsed;
        public long savedAtUtcTicks;
    }

    [Serializable]
    public class SettingsData
    {
        public int schemaVersion = 1;
        public bool sfx = true, music = true, haptic = true;
        public bool highlightRegion = true, highlightSameNumber = true;
        public bool autoRemoveNotes = true;
        public bool mistakeLimit = true;
        public bool numberFirstInput = false;
        public bool twoStepHint = true;                 // 힌트: 1단계(위치·기법 안내) → 2단계(정답 입력)
        public bool colorBlind = false;
        public float textScale = 1f;
        public string language = "";                 // "" = 기기 언어 자동 감지(ko/en/ja/zh), 설정에서 선택하면 저장
    }
}
