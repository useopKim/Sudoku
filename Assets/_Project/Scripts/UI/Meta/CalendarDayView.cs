using TMPro;
using UnityEngine;

namespace Sudoku.UI
{
    public sealed class CalendarDayView : MonoBehaviour
    {
        [SerializeField] TMP_Text day; [SerializeField] GameObject stamp, todayMark;

        public void Set(int d, bool cleared, bool today) { gameObject.SetActive(true); day.text = d.ToString(); stamp.SetActive(cleared); todayMark.SetActive(today); }
        public void Clear() { day.text = ""; stamp.SetActive(false); todayMark.SetActive(false); }
    }
}
