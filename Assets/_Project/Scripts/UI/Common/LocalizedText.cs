using TMPro;
using UnityEngine;

namespace Sudoku.UI
{
    /// <summary>TMP 텍스트에 부착하면 key로 현지화 문구를 채운다.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class LocalizedText : MonoBehaviour
    {
        [SerializeField] string key;
        void OnEnable() { var t = GetComponent<TMP_Text>(); t.text = Loc.T(key, t.text); }
    }
}
