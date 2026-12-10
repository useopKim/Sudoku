using UnityEngine;

namespace Sudoku.UI
{
    /// <summary>보드 색상 토큰 (02-ui-spec §4.3). 테마 교체 = 에셋 교체.</summary>
    [CreateAssetMenu(menuName = "Sudoku/Theme", fileName = "Theme_")]
    public sealed class ThemeData : ScriptableObject
    {
        public string id = "light";
        public Color bg = Color.white, bgSelected = new Color(0.65f, 0.80f, 1f), bgRegion = new Color(0.90f, 0.93f, 0.98f),
                     bgSameNumber = new Color(0.78f, 0.88f, 1f), bgError = new Color(1f, 0.82f, 0.82f),
                     bgHintTarget = new Color(1f, 0.92f, 0.55f), bgHintUnit = new Color(1f, 0.97f, 0.82f);
        public Color textGiven = new Color(0.1f, 0.1f, 0.12f), textUser = new Color(0.1f, 0.35f, 0.85f),
                     textHint = new Color(0.85f, 0.62f, 0.05f), textError = new Color(0.85f, 0.15f, 0.15f), textNote = new Color(0.4f, 0.4f, 0.45f, 0.75f);
        public Color lineThin = new Color(0.75f, 0.77f, 0.8f), lineThick = new Color(0.2f, 0.22f, 0.28f);
    }
}
