using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Sudoku.EditorTools
{
    /// <summary>씬/프리팹 자동 생성용 UI 헬퍼. 기준 해상도 1080×1920, 좌표는 모두 anchor 기반.</summary>
    public static class UiKit
    {
        // ───────── 팔레트 ─────────
        public static Color Hex(string h)
        {
            int Part(int i) => Convert.ToInt32(h.Substring(1 + i * 2, 2), 16);
            return new Color(Part(0) / 255f, Part(1) / 255f, Part(2) / 255f, h.Length >= 9 ? Part(3) / 255f : 1f);
        }

        // 팔레트는 UiStyle(디자인 토큰)에서 가져온다. 이름은 기존 빌더 코드와의 호환을 위해 유지.
        public static readonly Color Bg = UiStyle.Bg, Card = UiStyle.Surface, Primary = UiStyle.Primary, PrimaryDark = UiStyle.PrimaryDeep,
            Ink = UiStyle.Ink, InkSub = UiStyle.InkSub, Accent = UiStyle.Accent, Danger = UiStyle.Danger, Success = UiStyle.Success,
            Warn = UiStyle.Warn, Line = UiStyle.Line, Muted = UiStyle.SurfaceAlt, Dim = UiStyle.Dim, HintBg = UiStyle.HintBg;

        /// <summary>한글 폰트(있으면). Assets/_Project/Fonts 에 TMP Font Asset 을 만들어 두면 자동 적용된다.</summary>
        public static TMP_FontAsset Font;
        public static Sprite Rounded;

        public static void Init()
        {
            Font = null;
            foreach (var path in new[] { "Assets/_Project/Fonts/KoreanFont SDF.asset", "Assets/_Project/Fonts/NotoSansKR SDF.asset" })
            {
                Font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                if (Font != null) break;
            }
            Rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");     // 둥근 모서리(9-slice) 기본 스프라이트
            if (TMP_Settings.defaultFontAsset == null)
                throw new InvalidOperationException("TMP Essential Resources 가 없습니다. Window > TextMeshPro > Import TMP Essential Resources 후 다시 실행하세요.");
        }

        // ───────── RectTransform ─────────
        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Stretch(RectTransform rt, float l = 0, float b = 0, float r = 0, float t = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
            return rt;
        }

        public static RectTransform Anchor(RectTransform rt, float ax, float ay, float px, float py, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(ax, ay); rt.pivot = new Vector2(px, py);
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static RectTransform TopCenter(RectTransform rt, float y, float w, float h) => Anchor(rt, 0.5f, 1f, 0.5f, 1f, 0, -y, w, h);
        public static RectTransform BottomCenter(RectTransform rt, float y, float w, float h) => Anchor(rt, 0.5f, 0f, 0.5f, 0f, 0, y, w, h);
        public static RectTransform Center(RectTransform rt, float x, float y, float w, float h) => Anchor(rt, 0.5f, 0.5f, 0.5f, 0.5f, x, y, w, h);
        public static RectTransform TopLeft(RectTransform rt, float x, float y, float w, float h) => Anchor(rt, 0f, 1f, 0f, 1f, x, -y, w, h);
        public static RectTransform TopRight(RectTransform rt, float x, float y, float w, float h) => Anchor(rt, 1f, 1f, 1f, 1f, -x, -y, w, h);
        public static RectTransform BottomLeft(RectTransform rt, float x, float y, float w, float h) => Anchor(rt, 0f, 0f, 0f, 0f, x, y, w, h);
        public static RectTransform BottomRight(RectTransform rt, float x, float y, float w, float h) => Anchor(rt, 1f, 0f, 1f, 0f, -x, y, w, h);
        public static RectTransform LeftMiddle(RectTransform rt, float x, float y, float w, float h) => Anchor(rt, 0f, 0.5f, 0f, 0.5f, x, y, w, h);
        public static RectTransform RightMiddle(RectTransform rt, float x, float y, float w, float h) => Anchor(rt, 1f, 0.5f, 1f, 0.5f, -x, y, w, h);

        /// <summary>가로로 꽉 채우고 위에서 y 만큼 떨어진 고정 높이 영역.</summary>
        public static RectTransform TopStretch(RectTransform rt, float y, float h, float margin = 0)
        {
            rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(0.5f, 1);
            rt.offsetMin = new Vector2(margin, -(y + h)); rt.offsetMax = new Vector2(-margin, -y);
            return rt;
        }

        /// <summary>
        /// 화면 내용을 담는 가운데 고정폭 컬럼(기본 1080). 캔버스가 더 넓어져도(폴드 펼침/태블릿) 내용이 양 끝으로 흩어지지 않고,
        /// 정확히 1080 폭인 화면에서는 전체 폭과 같다. 세로는 부모를 꽉 채운다(위/아래 inset 조정 가능).
        /// </summary>
        public static RectTransform Column(RectTransform parent, string name = "Column", float width = 1080f)
        {
            var rt = Rect(name, parent);
            rt.anchorMin = new Vector2(0.5f, 0f); rt.anchorMax = new Vector2(0.5f, 1f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(width, 0f); rt.anchoredPosition = Vector2.zero;
            return rt;
        }

        public static RectTransform Rt(Component c) => (RectTransform)c.transform;

        // ───────── 그래픽 ─────────
        public static Image Img(RectTransform rt, Color c, bool rounded = false, bool raycast = false)
        {
            var img = rt.gameObject.GetComponent<Image>() ?? rt.gameObject.AddComponent<Image>();
            img.color = c; img.raycastTarget = raycast;
            if (rounded && Rounded != null) { img.sprite = Rounded; img.type = Image.Type.Sliced; }
            return img;
        }

        public static TextMeshProUGUI Txt(Transform parent, string name, string text, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center, bool bold = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false); Stretch(rt);
            var t = go.GetComponent<TextMeshProUGUI>();
            if (Font != null) t.font = Font;
            t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
            t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal; t.raycastTarget = false;
            return t;
        }

        public static Button Btn(Transform parent, string name, string label, Color bg, Color fg, float fontSize, out TextMeshProUGUI lbl)
        {
            var rt = Rect(name, parent);
            var img = Img(rt, bg, rounded: true, raycast: true);
            var b = rt.gameObject.AddComponent<Button>(); b.targetGraphic = img;
            lbl = Txt(rt, "Label", label, fontSize, fg, TextAlignmentOptions.Center, true);
            return b;
        }

        public static Button Btn(Transform parent, string name, string label, Color bg, Color fg, float fontSize) => Btn(parent, name, label, bg, fg, fontSize, out _);

        /// <summary>작은 칩(예: AD, 정답). 부모 우상단에 붙이려면 TopRight()로 배치.</summary>
        public static GameObject Tag(Transform parent, string name, string text, Color bg, Color fg, float size)
        {
            var rt = Rect(name, parent); Img(rt, bg, rounded: true);
            Txt(rt, "Label", text, size, fg, TextAlignmentOptions.Center, true);
            return rt.gameObject;
        }

        public static Toggle Check(Transform parent, string name)
        {
            var rt = Rect(name, parent);
            var bg = Img(rt, Muted, rounded: true, raycast: true);
            var mark = Rect("Check", rt); Stretch(mark, 10, 10, 10, 10); var markImg = Img(mark, Primary, rounded: true);
            var tg = rt.gameObject.AddComponent<Toggle>(); tg.targetGraphic = bg; tg.graphic = markImg; tg.isOn = true;
            return tg;
        }

        public static Slider Bar(Transform parent, string name, Color track, Color fill)
        {
            var rt = Rect(name, parent); Img(rt, track, rounded: true);
            var area = Stretch(Rect("Fill Area", rt));
            var fillRt = Stretch(Rect("Fill", area)); Img(fillRt, fill, rounded: true);
            var s = rt.gameObject.AddComponent<Slider>();
            s.fillRect = fillRt; s.direction = Slider.Direction.LeftToRight; s.minValue = 0; s.maxValue = 1; s.value = 0;
            s.interactable = false; s.transition = Selectable.Transition.None;
            return s;
        }

        public static CanvasGroup Group(GameObject go) => go.GetComponent<CanvasGroup>() ?? go.AddComponent<CanvasGroup>();
    }

    /// <summary>[SerializeField] 연결 도우미. 필드 이름/타입이 틀리면 즉시 예외 → 코드와 빌더의 불일치를 바로 발견.</summary>
    public static class Wire
    {
        static SerializedProperty Find(SerializedObject so, UnityEngine.Object target, string field)
        {
            var p = so.FindProperty(field);
            if (p == null) throw new InvalidOperationException($"[SudokuBuilder] {target.GetType().Name}.{field} 를 찾을 수 없습니다. ([SerializeField] 필드 이름 확인)");
            return p;
        }

        public static void Obj(UnityEngine.Object target, string field, UnityEngine.Object value)
        {
            var so = new SerializedObject(target); Find(so, target, field).objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Arr(UnityEngine.Object target, string field, params UnityEngine.Object[] values)
        {
            var so = new SerializedObject(target); var p = Find(so, target, field);
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Colors(UnityEngine.Object target, string field, params Color[] values)
        {
            var so = new SerializedObject(target); var p = Find(so, target, field);
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).colorValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Flt(UnityEngine.Object target, string field, float value)
        {
            var so = new SerializedObject(target); Find(so, target, field).floatValue = value; so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Col(UnityEngine.Object target, string field, Color value)
        {
            var so = new SerializedObject(target); Find(so, target, field).colorValue = value; so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Str(UnityEngine.Object target, string field, string value)
        {
            var so = new SerializedObject(target); Find(so, target, field).stringValue = value; so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
