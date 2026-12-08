using UnityEngine;

namespace Sudoku.UI
{
    /// <summary>노치/제스처 바 대응. SafeAreaRoot의 RectTransform에 부착.</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        Rect _last; Vector2Int _res;

        void OnEnable() => Fit();
        void Update() { if (Screen.safeArea != _last || _res.x != Screen.width || _res.y != Screen.height) Fit(); }

        void Fit()
        {
            var r = Screen.safeArea; _last = r; _res = new Vector2Int(Screen.width, Screen.height);
            if (Screen.width <= 0 || Screen.height <= 0) return;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(r.xMin / Screen.width, r.yMin / Screen.height);
            rt.anchorMax = new Vector2(r.xMax / Screen.width, r.yMax / Screen.height);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
