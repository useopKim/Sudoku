using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Sudoku.UI;
using static Sudoku.EditorTools.UiStyle;

namespace Sudoku.EditorTools
{
    /// <summary>
    /// 이미 만들어진 씬/프리팹/테마의 "겉모습"만 바꾼다 (색, 둥근 모서리, 그림자, 글자 크기·굵기, 장식 요소).
    /// 오브젝트를 새로 만들거나 지우지 않고 [SerializeField] 연결도 건드리지 않으므로, 직접 연결한 씬에 안전하게 다시 적용할 수 있다.
    /// 추가하는 장식 오브젝트는 이름이 Deco_ / Shadow_ 로 시작하며 이미 있으면 재사용한다(여러 번 실행해도 중복되지 않음).
    /// 이름으로 오브젝트를 찾으므로 이름을 바꿨다면 해당 항목만 건너뛰고 Log 에 남긴다.
    /// </summary>
    public static class SudokuStyler
    {
        public static readonly List<string> Log = new List<string>();
        enum Kind { Primary, Soft, Surface, Warn, Success, Danger }

        // ═════════ 진입점 ═════════
        /// <summary>테마 에셋 + 프리팹 3종 + 씬(Canvas가 있는 루트)을 스타일링한다.</summary>
        public static void ApplyAll(IEnumerable<GameObject> sceneRoots)
        {
            Log.Clear();
            StyleThemes();
            StylePrefabs();
            if (sceneRoots != null) StyleScene(sceneRoots);
        }

        public static void StyleThemes()
        {
            foreach (var p in Themes)
            {
                var t = AssetDatabase.LoadAssetAtPath<ThemeData>("Assets/_Project/Themes/Theme_" + p.Id + ".asset");
                if (t == null) { Log.Add("테마 에셋 없음: " + p.Id); continue; }
                Apply(t, p); EditorUtility.SetDirty(t);
            }
        }

        public static void StylePrefabs()
        {
            Edit(SudokuProjectBuilder.CellPrefabPath, StyleCell);
            Edit(SudokuProjectBuilder.ThemeItemPrefabPath, StyleThemeItem);
            Edit(SudokuProjectBuilder.CalendarDayPrefabPath, StyleCalendarDay);
        }

        static void Edit(string path, Action<Transform> style)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            if (root == null) { Log.Add("프리팹 없음: " + path); return; }
            try { Recolor(root.transform); style(root.transform); PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        public static void StyleScene(IEnumerable<GameObject> roots)
        {
            var canvasGo = roots.FirstOrDefault(g => g.name == "Canvas");
            if (canvasGo == null) { Log.Add("Canvas 를 찾지 못해 씬 스타일링을 건너뜀 (Main 씬에서 실행하세요)"); return; }
            var c = canvasGo.transform;
            Recolor(c);                       // 1) 이전 팔레트 → 새 팔레트 (사용자가 바꾼 색은 그대로 둠)
            StyleBackground(c);
            StyleLobby(c);
            StyleGame(c);
            StylePopups(c);
            StyleOverlays(c);
        }

        // ═════════ 공통 도우미 ═════════
        static Transform Find(Transform root, string name)
        {
            if (root == null) return null;
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++) { var f = Find(root.GetChild(i), name); if (f != null) return f; }
            return null;
        }

        static RectTransform Rt(Transform t) => t as RectTransform;
        static Image Im(Transform t) => t != null ? t.GetComponent<Image>() : null;
        static TMP_Text Tx(Transform t) => t != null ? t.GetComponent<TMP_Text>() : null;
        static bool Miss(Transform t, string what) { if (t != null) return false; Log.Add("찾지 못함: " + what); return true; }

        static bool Near(Color a, Color b, float tol = 0.006f) =>
            Mathf.Abs(a.r - b.r) < tol && Mathf.Abs(a.g - b.g) < tol && Mathf.Abs(a.b - b.b) < tol;

        /// <summary>이전 빌더 팔레트 색이면 새 팔레트 색으로 변환. 그 외(사용자가 바꾼 색)는 그대로.</summary>
        static Color Map(Color c)
        {
            if (Mathf.Abs(c.a - 0.6f) < 0.02f && c.r < 0.01f && c.g < 0.01f && c.b < 0.01f) return Dim;      // 이전 딤(검정 60%)
            if (c.a < 0.98f) return c;
            if (Near(c, Legacy.Bg)) return Bg;
            if (Near(c, Legacy.Primary)) return Primary;
            if (Near(c, Legacy.PrimaryDark)) return PrimaryDeep;
            if (Near(c, Legacy.Ink)) return Ink;
            if (Near(c, Legacy.InkSub)) return InkSub;
            if (Near(c, Legacy.Accent)) return Accent;
            if (Near(c, Legacy.Danger)) return Danger;
            if (Near(c, Legacy.Success)) return Success;
            if (Near(c, Legacy.Warn)) return Warn;
            if (Near(c, Legacy.Muted)) return SurfaceAlt;
            if (Near(c, Legacy.HintBg)) return HintBg;
            if (Near(c, Legacy.Line)) return Line;
            return c;
        }

        static void Recolor(Transform root)
        {
            foreach (var g in root.GetComponentsInChildren<Graphic>(true)) g.color = Map(g.color);
        }

        static void Sliced(Image img, int radius) { if (img == null) return; img.sprite = UiSprites.Round(radius); img.type = Image.Type.Sliced; }
        static void Circle(Image img) { if (img == null) return; img.sprite = UiSprites.Circle(); img.type = Image.Type.Simple; }
        static int Snap(float h) => h < 70 ? RSmall : h < 100 ? RBoard : h < 130 ? RButton : RCard;      // 높이에 맞는 반지름

        static void Style(TMP_Text t, float size, Color color, bool bold, float spacing = 0f)
        {
            if (t == null) return;
            t.fontSize = size; t.color = color; t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal; t.characterSpacing = spacing;
            if (t.enableAutoSizing) { t.fontSizeMax = size; t.fontSizeMin = Mathf.Round(size * 0.55f); }          // 다국어 라벨의 자동 축소 범위 유지
        }

        static Color A(Color c, float a) => new Color(c.r, c.g, c.b, a);

        /// <summary>대상 바로 뒤(아래)에 깔리는 부드러운 그림자 형제 오브젝트. 대상의 앵커/오프셋을 그대로 따라 확장한다.</summary>
        static void Shadow(Transform target, int radius, int blur, float offsetY, Color color)
        {
            var rt = Rt(target); if (rt == null || rt.parent == null) return;
            string n = "Shadow_" + target.name;
            var s = rt.parent.Find(n) as RectTransform;
            if (s == null)
            {
                var go = new GameObject(n, typeof(RectTransform), typeof(Image)); s = (RectTransform)go.transform; s.SetParent(rt.parent, false);
            }
            s.anchorMin = rt.anchorMin; s.anchorMax = rt.anchorMax; s.pivot = rt.pivot;
            s.offsetMin = new Vector2(rt.offsetMin.x - blur, rt.offsetMin.y - blur - offsetY);
            s.offsetMax = new Vector2(rt.offsetMax.x + blur, rt.offsetMax.y + blur - offsetY);
            var img = s.GetComponent<Image>(); img.sprite = UiSprites.Shadow(radius, blur); img.type = Image.Type.Sliced; img.color = color; img.raycastTarget = false;
            PlaceBefore(s, rt);
        }

        /// <summary>item 을 anchor 바로 앞(아래)에 둔다. 이미 그 자리면 아무것도 하지 않아 여러 번 실행해도 순서가 바뀌지 않는다.</summary>
        static void PlaceBefore(Transform item, Transform anchor)
        {
            if (item == null || anchor == null || item.parent != anchor.parent) return;
            int ai = anchor.GetSiblingIndex(), ii = item.GetSiblingIndex();
            if (ii == ai - 1) return;
            item.SetSiblingIndex(ii < ai ? ai - 1 : ai);
        }

        static Image Deco(Transform parent, string name, int siblingIndex = -1)
        {
            var ex = parent.Find(name) as RectTransform;
            if (ex == null) { var go = new GameObject(name, typeof(RectTransform), typeof(Image)); ex = (RectTransform)go.transform; ex.SetParent(parent, false); }
            var img = ex.GetComponent<Image>(); img.raycastTarget = false;
            if (siblingIndex >= 0) ex.SetSiblingIndex(siblingIndex);
            return img;
        }

        static void Place(RectTransform rt, float ax, float ay, float px, float py, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(ax, ay); rt.pivot = new Vector2(px, py); rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
        }

        /// <summary>텍스트 뒤에 깔리는 알약 모양 배경 칩.</summary>
        static void Chip(Transform text, string name, Color color, float padX, float padY)
        {
            var rt = Rt(text); if (rt == null) return;
            var img = Deco(rt.parent, name); var c = (RectTransform)img.transform;
            c.anchorMin = rt.anchorMin; c.anchorMax = rt.anchorMax; c.pivot = rt.pivot;
            c.offsetMin = new Vector2(rt.offsetMin.x - padX, rt.offsetMin.y - padY); c.offsetMax = new Vector2(rt.offsetMax.x + padX, rt.offsetMax.y + padY);
            img.color = color; Sliced(img, RPill);
            PlaceBefore(c, rt);
        }

        static void Button(Transform t, Kind kind, int radius = -1, bool glow = true, float labelSize = -1f)
        {
            if (t == null) return;
            var img = Im(t); var rt = Rt(t); if (img == null || rt == null) return;
            float h = rt.rect.height > 1 ? rt.rect.height : rt.sizeDelta.y; int r = radius > 0 ? radius : Snap(h);
            Color bg, fg;
            switch (kind)
            {
                case Kind.Primary: bg = Primary; fg = Color.white; break;
                case Kind.Warn: bg = Warn; fg = Color.white; break;
                case Kind.Success: bg = Success; fg = Color.white; break;
                case Kind.Danger: bg = Danger; fg = Color.white; break;
                case Kind.Surface: bg = Surface; fg = Ink; break;
                default: bg = SurfaceAlt; fg = Ink; break;
            }
            img.color = bg; Sliced(img, r);
            var label = t.Find("Label"); if (label != null) { var tm = Tx(label); Style(tm, labelSize > 0 ? labelSize : tm.fontSize, fg, true); }
            if (kind == Kind.Surface) Shadow(t, r, 20, 8, A(ShadowNavy, 0.10f));
            else if (glow && kind != Kind.Soft) Shadow(t, r, 24, 12, A(bg, 0.34f));
        }

        // ═════════ 배경 ═════════
        static void StyleBackground(Transform canvas)
        {
            var bg = Find(canvas, "Background"); if (Miss(bg, "Background")) return;
            Im(bg).color = Bg;
            var b1 = Deco(bg, "Deco_Blob1"); Circle(b1); b1.color = A(Primary, 0.07f); Place((RectTransform)b1.transform, 1, 1, 0.5f, 0.5f, 140, -40, 820, 820);
            var b2 = Deco(bg, "Deco_Blob2"); Circle(b2); b2.color = A(Accent, 0.11f); Place((RectTransform)b2.transform, 0, 0, 0.5f, 0.5f, -120, 260, 700, 700);
        }

        // ═════════ 로비 ═════════
        static void StyleLobby(Transform canvas)
        {
            var lobby = Find(canvas, "LobbyPanel"); if (Miss(lobby, "LobbyPanel")) return;

            Style(Tx(Find(lobby, "Nickname")), 44, Ink, true);
            Button(Find(lobby, "SignIn"), Kind.Primary, RButton, glow: false, labelSize: 28);
            Button(Find(lobby, "Settings"), Kind.Soft, RButton, glow: false, labelSize: 28);
            Circle(Im(Find(lobby, "TierBadge")));
            Style(Tx(Find(lobby, "TierText")), 32, InkSub, true);

            var lvl = Find(lobby, "LevelText");
            if (lvl != null)
            {
                Style(Tx(lvl), 40, Primary, true); Tx(lvl).alignment = TextAlignmentOptions.Center;
                var r = Rt(lvl); r.sizeDelta = new Vector2(150, 60); Chip(lvl, "Deco_LevelChip", PrimarySoft, 12, 4);
            }
            StyleExpBar(Find(lobby, "ExpBar"));
            Style(Tx(Find(lobby, "ExpText")), 28, InkSub, false);

            var title = Tx(Find(lobby, "Title"));
            if (title != null)
            {
                Style(title, 128, Color.white, true, 20f);
                title.enableVertexGradient = true; title.colorGradient = new VertexGradient(Hex("#6F8CFF"), Hex("#6F8CFF"), PrimaryDeep, PrimaryDeep);
            }
            Style(Tx(Find(lobby, "Subtitle")), 32, InkSub, false, 6f);

            // 오늘의 도전 카드: 진한 파랑 + 반투명 원 장식 + 그림자
            var card = Find(lobby, "DailyCard");
            if (card != null)
            {
                var img = Im(card); img.color = PrimaryDeep; Sliced(img, RCard);
                Shadow(card, RCard, 28, 14, A(PrimaryDeep, 0.38f));
                var c1 = Deco(card, "Deco_Circle1", 0); Circle(c1); c1.color = A(Color.white, 0.10f); Place((RectTransform)c1.transform, 1, 0.5f, 0.5f, 0.5f, -150, 10, 200, 200);
                var c2 = Deco(card, "Deco_Circle2", 1); Circle(c2); c2.color = A(Color.white, 0.07f); Place((RectTransform)c2.transform, 1, 0.5f, 0.5f, 0.5f, -285, -40, 110, 110);
                Style(Tx(Find(card, "Info")), 46, Color.white, true);
                Style(Tx(Find(card, "Streak")), 40, Accent, true);
                Style(Tx(Find(card, "Desc")), 30, Hex("#C9D6FF"), false);
                foreach (var n in new[] { "DoneMark", "Pulse" }) { var tg = Find(card, n); Sliced(Im(tg), RBoard); Style(Tx(Find(tg, "Label")), 28, n == "Pulse" ? Ink : Color.white, true); }
            }

            Button(Find(lobby, "Resume"), Kind.Surface, RCard, labelSize: 40);
            Button(Find(lobby, "NewGame"), Kind.Primary, RCard, glow: true, labelSize: 56);

            // 하단 네비게이션: 흰색 플로팅 바 + 아이콘 자리(원) + 라벨
            var navs = lobby.GetComponentsInChildren<UnityEngine.UI.Button>(true).Where(b => b.name.StartsWith("Nav_")).OrderBy(b => b.transform.GetSiblingIndex()).ToList();
            if (navs.Count > 0)
            {
                var parent = navs[0].transform.parent;
                var bar = Deco(parent, "Deco_NavBar"); PlaceBefore(bar.transform, navs[0].transform); Sliced(bar, RCard); bar.color = Surface;
                Place((RectTransform)bar.transform, 0.5f, 0, 0.5f, 0, 0, 30, 1000, 150);
                Shadow(bar.transform, RCard, 28, 12, A(ShadowNavy, 0.12f));
                Color[] tint = { PrimarySoft, AccentSoft, SuccessSoft, WarnSoft, DangerSoft };
                for (int i = 0; i < navs.Count; i++)
                {
                    var b = navs[i]; Im(b.transform).color = new Color(1, 1, 1, 0);          // 투명(터치 영역은 유지)
                    var label = b.transform.Find("Label") as RectTransform;
                    if (label != null) { label.offsetMax = new Vector2(label.offsetMax.x, -64); label.offsetMin = new Vector2(label.offsetMin.x, 4); Style(Tx(label), 26, Ink, true); }
                    var ic = Deco(b.transform, "Deco_Icon", 0);
                    if (ic.sprite == null || ic.sprite.name == "circle_256") { Circle(ic); ic.color = tint[i % tint.Length]; }      // 사용자가 아이콘 스프라이트를 넣었으면 그대로 둔다
                    Place((RectTransform)ic.transform, 0.5f, 1, 0.5f, 1, 0, -14, 52, 52);
                }
            }
        }

        static void StyleExpBar(Transform bar)
        {
            if (bar == null) return;
            var track = Im(bar); if (track != null) { track.color = Hex("#E3E8F5"); Sliced(track, RTiny + 2); }
            var fill = Find(bar, "Fill"); if (fill != null) { Im(fill).color = Primary; Sliced(Im(fill), RTiny + 2); }
            var r = Rt(bar); if (r != null) r.sizeDelta = new Vector2(r.sizeDelta.x, 28);
        }

        // ═════════ 게임 ═════════
        static void StyleGame(Transform canvas)
        {
            var game = Find(canvas, "GamePanel"); if (Miss(game, "GamePanel")) return;

            // HUD: 일시정지 / 난이도 칩 / 하트 / 타이머 칩
            Button(Find(game, "Pause"), Kind.Soft, RButton, glow: false, labelSize: 40);
            var diff = Find(game, "Difficulty");
            if (diff != null)
            {
                var r = Rt(diff); Place(r, 0, 1, 0, 1, 140, -43, 170, 64);
                Style(Tx(diff), 34, Primary, true); Tx(diff).alignment = TextAlignmentOptions.Center; Chip(diff, "Deco_DiffChip", PrimarySoft, 0, 0);
            }
            var timer = Find(game, "Timer");
            if (timer != null)
            {
                var r = Rt(timer); Place(r, 1, 1, 1, 1, 0, -43, 210, 64);
                Style(Tx(timer), 40, Ink, true); Tx(timer).alignment = TextAlignmentOptions.Center; Chip(timer, "Deco_TimerChip", SurfaceAlt, 0, 0);
            }
            for (int i = 1; i <= 3; i++) Circle(Im(Find(game, "Heart_" + i)));
            var un = Find(game, "Unlimited"); if (un != null) { Sliced(Im(un), RBoard); Style(Tx(Find(un, "Label")), 28, Ink, true); }
            var hud = Find(game, "Hud")?.GetComponent<HudView>();
            if (hud != null) { Wire.Col(hud, "heartFull", Danger); Wire.Col(hud, "heartLost", Hex("#D5DAE6")); }

            // 보드: 둥근 흰 프레임 + 그림자, 격자는 8만큼 안쪽으로
            var board = Find(game, "Board");
            if (board != null)
            {
                Im(board).color = Surface; Sliced(Im(board), RBoard); Shadow(board, RBoard, 32, 14, A(ShadowNavy, 0.13f));
                var grid = Rt(Find(board, "Grid")); if (grid != null) { grid.offsetMin = new Vector2(8, 8); grid.offsetMax = new Vector2(-8, -8); }
                var cover = Find(board, "PauseCover"); if (cover != null) { Sliced(Im(cover), RBoard); Style(Tx(Find(cover, "Label")), 70, InkSub, true); }
                var bv = board.GetComponent<BoardView>(); if (bv != null) { Wire.Flt(bv, "thinLine", 1.5f); Wire.Flt(bv, "thickLine", 4f); }
            }

            // 힌트 말풍선
            var bubble = Find(game, "Bubble");
            if (bubble != null)
            {
                Im(bubble).color = HintBg; Sliced(Im(bubble), RButton); Shadow(bubble, RButton, 24, 8, A(Accent, 0.28f));
                Style(Tx(Find(bubble, "Message")), 30, Ink, false);
                Button(Find(bubble, "Reveal"), Kind.Warn, RBoard, glow: false, labelSize: 30);
                Button(Find(bubble, "Close"), Kind.Soft, RSmall, glow: false, labelSize: 26);
            }

            Button(Find(game, "AutoCompleteButton"), Kind.Success, RCard, glow: true, labelSize: 42);

            // 툴바
            foreach (var n in new[] { "Undo", "Erase", "Note", "Hint", "AutoNotes" })
            {
                var b = Find(game, n); Button(b, Kind.Surface, RButton, labelSize: 28);
                foreach (var s in new[] { "State", "Count" }) Style(Tx(Find(b, s)), 28, Primary, true);
                foreach (var s in new[] { "AdIcon", "RevealMark" }) { var tg = Find(b, s); if (tg != null) { Sliced(Im(tg), RSmall); } }
            }

            // 키패드
            for (int i = 1; i <= 9; i++)
            {
                var k = Find(game, "Key_" + i); if (k == null) continue;
                Button(k, Kind.Surface, RButton, labelSize: 70);
                Tx(k.Find("Label")).color = Primary;                                         // 숫자는 포인트 색
                Style(Tx(Find(k, "Remain")), 24, InkSub, true);
                var mark = Im(Find(k, "ActiveMark")); if (mark != null) { mark.color = Primary; Sliced(mark, RTiny); }
            }
        }

        // ═════════ 팝업 ═════════
        static void StylePopups(Transform canvas)
        {
            var layer = Find(canvas, "PopupLayer"); if (Miss(layer, "PopupLayer")) return;
            for (int i = 0; i < layer.childCount; i++)
            {
                var popup = layer.GetChild(i);
                Im(popup).color = Dim;                                                              // 딤
                var win = popup.Find("Window"); if (win == null) { Log.Add("Window 없음: " + popup.name); continue; }
                Im(win).color = Surface; Sliced(Im(win), RCard); Shadow(win, RCard, 36, 18, A(ShadowNavy, 0.20f));
                Style(Tx(win.Find("Title")), 54, Ink, true);

                foreach (var b in win.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                {
                    var img = Im(b.transform); if (img == null) continue; var c = img.color;
                    Kind? k = Near(c, Primary) ? Kind.Primary : Near(c, Warn) ? Kind.Warn : Near(c, Success) ? Kind.Success :
                              Near(c, Danger) ? Kind.Danger : Near(c, SurfaceAlt) ? Kind.Soft : (Kind?)null;
                    if (k.HasValue) Button(b.transform, k.Value, glow: k != Kind.Primary || true);
                }
                foreach (var tg in win.GetComponentsInChildren<Toggle>(true))
                {
                    Sliced(Im(tg.transform), RBoard); var ck = tg.transform.Find("Check"); if (ck != null) { Im(ck).color = Primary; Sliced(Im(ck), RSmall); }
                }
                foreach (var img in win.GetComponentsInChildren<Image>(true))
                {
                    if (img.name.StartsWith("Star_")) Sliced(img, RSmall);
                    else if (img.name == "AdIcon") { Sliced(img, RSmall); img.color = Accent; Style(Tx(img.transform.Find("Label")), 28, Ink, true); }
                    else if (img.name.StartsWith("Visual_")) Sliced(img, RCard);
                    else if (img.name == "ExpBar") StyleExpBar(img.transform);
                }
            }
        }

        static void StyleOverlays(Transform canvas)
        {
            var toast = Find(canvas, "ToastLayer");
            if (toast != null) { Im(toast).color = ToastBg; Sliced(Im(toast), RButton); }
            var blocker = Find(canvas, "BlockerLayer"); if (blocker != null) Im(blocker).color = A(Ink, 0.35f);
            Circle(Im(Find(canvas, "Spinner")));
        }

        // ═════════ 프리팹 ═════════
        /// <summary>셀: 메모(3×3) 글자 크기/굵기/여백, 값 글자 크기. 메모 색은 런타임에 ThemeData.textNote 로 정해진다.</summary>
        static void StyleCell(Transform root)
        {
            var notes = Find(root, "Notes");
            if (notes != null)
            {
                var t = Tx(notes); Style(t, NotesFontSize, InkSub, true); t.lineSpacing = NotesLineSpacing; t.alignment = TextAlignmentOptions.Center; t.enableAutoSizing = false;
                var r = Rt(notes); r.offsetMin = new Vector2(NotesInset, NotesInset); r.offsetMax = new Vector2(-NotesInset, -NotesInset);
            }
            Style(Tx(Find(root, "Value")), ValueFontSize, Ink, true);
        }

        static void StyleThemeItem(Transform root)
        {
            Sliced(Im(root), RButton);
            var pv = Find(root, "Preview"); Sliced(Im(pv), RButton);
            Sliced(Im(Find(root, "Accent")), RSmall); Sliced(Im(Find(root, "Locked")), RButton);
            Style(Tx(Find(root, "Title")), 42, Ink, true); Style(Tx(Find(root, "Status")), 30, InkSub, false);
            var eq = Find(root, "Equipped"); if (eq != null) { Sliced(Im(eq), RBoard); Im(eq).color = Success; }
            Button(Find(root, "AdTrial"), Kind.Warn, RBoard, glow: false, labelSize: 30);
        }

        static void StyleCalendarDay(Transform root)
        {
            var st = Find(root, "Stamp"); if (st != null) { Circle(Im(st)); Im(st).color = SuccessSoft; }
            var td = Find(root, "TodayMark"); if (td != null) { Sliced(Im(td), RTiny); Im(td).color = Primary; }
            Style(Tx(Find(root, "Day")), 38, Ink, true);
        }
    }
}
