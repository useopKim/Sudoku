using TMPro;
using UnityEngine;

namespace Sudoku.UI
{
    /// <summary>TMP 텍스트에 부착하면 key로 현지화 문구를 채우고, 언어가 바뀌면 즉시 다시 채운다. 처음 텍스트는 키가 없을 때의 기본 문구로 쓴다.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class LocalizedText : MonoBehaviour
    {
        [SerializeField] string key;
        string _fallback;

        void OnEnable() { Loc.Changed += Apply; Apply(); }
        void OnDisable() { Loc.Changed -= Apply; }

        void Apply()
        {
            var t = GetComponent<TMP_Text>();
            if (_fallback == null) _fallback = t.text;               // 씬에 적어 둔 문구(기본 언어)를 대체 문구로 보관
            t.text = Loc.T(key, _fallback);
        }
    }
}
