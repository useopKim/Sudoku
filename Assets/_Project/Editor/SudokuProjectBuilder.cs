using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Sudoku.Game;
using Sudoku.Services;
using Sudoku.UI;
using static Sudoku.EditorTools.UiKit;

namespace Sudoku.EditorTools
{
    /// <summary>
    /// 메뉴 한 번으로 테마/밸런스 에셋, 프리팹 3종, Boot/Main 씬을 생성하고 모든 [SerializeField]를 연결한다.
    /// 다시 실행하면 같은 경로의 에셋/씬을 덮어쓴다(수동 편집한 씬은 백업 후 실행할 것).
    /// </summary>
    public static class SudokuProjectBuilder
    {
        const string Root = "Assets/_Project";
        public const string CellPrefabPath = Root + "/Prefabs/SudokuCell.prefab";
        public const string ThemeItemPrefabPath = Root + "/Prefabs/ThemeItem.prefab";
        public const string CalendarDayPrefabPath = Root + "/Prefabs/CalendarDay.prefab";
        public const string BootScenePath = Root + "/Scenes/Boot.unity";
        public const string MainScenePath = Root + "/Scenes/Main.unity";

        public sealed class Report
        {
            public List<string> Issues = new List<string>();
            public int Themes, Prefabs, Scenes;
            public bool Ok => Issues.Count == 0;
        }

        [MenuItem("Sudoku/1. Build All (에셋 + 프리팹 + 씬)")]
        public static void BuildAllMenu() => BuildAll(interactive: true);

        [MenuItem("Sudoku/2. Validate Current Scene (연결 점검)")]
        public static void ValidateMenu()
        {
            var issues = UiValidator.Run(UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects());
            if (issues.Count == 0) { Debug.Log("[Sudoku] 연결 점검 통과"); EditorUtility.DisplayDialog("Sudoku", "미연결 필드가 없습니다.", "확인"); }
            else { foreach (var i in issues) Debug.LogWarning("[Sudoku] " + i); EditorUtility.DisplayDialog("Sudoku", issues.Count + "개의 미연결 항목이 있습니다. Console을 확인하세요.", "확인"); }
        }

        public static Report BuildAll(bool interactive)
        {
            var report = new Report();
            if (interactive && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return report;   // 열려 있는 씬의 미저장 변경 보호
            Init();
            EnsureFolders();

            // 작업용 빈 씬 (프리팹 제작 중 사용자의 씬을 건드리지 않기 위함)
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var themes = BuildThemes(); report.Themes = themes.Length;
            var balance = BuildBalance();
            var cell = BuildCellPrefab(); var themeItem = BuildThemeItemPrefab(); var day = BuildCalendarDayPrefab(); report.Prefabs = 3;
            report.Issues.AddRange(UiValidator.Run(new[] { cell.gameObject, themeItem.gameObject, day.gameObject }));

            report.Issues.AddRange(BuildMainScene(themes, cell, themeItem, day)); report.Scenes++;
            report.Issues.AddRange(BuildBootScene(balance)); report.Scenes++;
            SetBuildSettings();

            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            string msg = report.Ok ? "생성 완료: 테마 5, 프리팹 3, 씬 2 (연결 점검 통과)\nBoot 씬을 열고 Play 하세요."
                                   : "생성 완료, 단 미연결 항목 " + report.Issues.Count + "개:\n" + string.Join("\n", report.Issues.Take(10));
            Debug.Log("[Sudoku] " + msg);
            if (interactive) EditorUtility.DisplayDialog("Sudoku Builder", msg, "확인");
            return report;
        }

        // ───────── 폴더 ─────────
        static void EnsureFolders()
        {
            foreach (var f in new[] { "Scenes", "Prefabs", "Themes", "Data", "Fonts", "Resources" })
                if (!AssetDatabase.IsValidFolder(Root + "/" + f)) AssetDatabase.CreateFolder(Root, f);
        }

        // ───────── 테마 / 밸런스 에셋 ─────────
        static ThemeData[] BuildThemes()
        {
            ThemeData Make(string id, string bg, string sel, string region, string same, string err, string hintT, string hintU,
                           string given, string user, string hint, string error, string note, string thin, string thick)
            {
                var t = ScriptableObject.CreateInstance<ThemeData>();
                t.id = id; t.bg = Hex(bg); t.bgSelected = Hex(sel); t.bgRegion = Hex(region); t.bgSameNumber = Hex(same); t.bgError = Hex(err);
                t.bgHintTarget = Hex(hintT); t.bgHintUnit = Hex(hintU);
                t.textGiven = Hex(given); t.textUser = Hex(user); t.textHint = Hex(hint); t.textError = Hex(error); t.textNote = Hex(note);
                t.lineThin = Hex(thin); t.lineThick = Hex(thick);
                string path = Root + "/Themes/Theme_" + id + ".asset";
                AssetDatabase.CreateAsset(t, path); AssetDatabase.SaveAssets();
                return AssetDatabase.LoadAssetAtPath<ThemeData>(path) ?? t;      // 디스크에 저장된 에셋 참조로 연결(씬 직렬화 안정화)
            }
            return new[]
            {
                Make("light",  "#FFFFFF", "#A6CCFF", "#E6EDFA", "#C7E0FF", "#FFD1D1", "#FFEB8C", "#FFF8D1", "#1A1B1F", "#1A59D9", "#D99E0D", "#D92626", "#8A8FA0CC", "#BFC4CF", "#333847"),
                Make("dark",   "#232833", "#3C5A99", "#2C3340", "#34476B", "#5A2A30", "#6B5A1F", "#3E3920", "#E8ECF4", "#7FB0FF", "#F2B134", "#FF7A80", "#9AA3B5CC", "#4A5263", "#AEB6C8"),
                Make("pastel", "#FFF8F5", "#FFD6E0", "#FFEAF0", "#E1ECFF", "#FFC9C9", "#FFE9A8", "#FFF3D1", "#4A3F55", "#7A5CC8", "#E59A2E", "#E0505A", "#A998B8CC", "#EBD5DC", "#9C8AA8"),
                Make("wood",   "#F3E2C7", "#E0B77A", "#EAD3AE", "#DDBA8A", "#EBB4A8", "#F5D77A", "#F7E6B5", "#4A2F17", "#1F5E8C", "#B8741A", "#B3261E", "#7A5A38CC", "#C9AE82", "#6B4A26"),
                Make("hanji",  "#F7F1E3", "#D8E4D0", "#EFE8D5", "#E3DFC0", "#EBC4BC", "#F1DC95", "#F6EBC2", "#2B2B2B", "#7A1F1F", "#A8761B", "#B3261E", "#8A8270CC", "#BFB49A", "#3A3226"),
            };
        }

        static BalanceConfigAsset BuildBalance()
        {
            var b = ScriptableObject.CreateInstance<BalanceConfigAsset>();
            const string path = Root + "/Data/BalanceConfig.asset";
            AssetDatabase.CreateAsset(b, path); AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<BalanceConfigAsset>(path) ?? b;
        }

        // ───────── 프리팹 ─────────
        static T SavePrefab<T>(GameObject root, string path) where T : Component
        {
            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved.GetComponent<T>();
        }

        static CellView BuildCellPrefab()
        {
            var rt = Rect("SudokuCell", null); rt.sizeDelta = new Vector2(1000f / 9f, 1000f / 9f);
            var bg = Img(rt, Color.white, raycast: true);
            var view = rt.gameObject.AddComponent<CellView>();
            var value = Txt(rt, "Value", "", 58, Ink, TextAlignmentOptions.Center, true);
            var notes = Txt(rt, "Notes", "", 21, InkSub, TextAlignmentOptions.Center); Stretch(Rt(notes), 4, 4, 4, 4);   // 3×3 메모(rich text, mspace)
            Wire.Obj(view, "bg", bg); Wire.Obj(view, "value", value); Wire.Obj(view, "notes", notes);
            return SavePrefab<CellView>(rt.gameObject, CellPrefabPath);
        }

        static ThemeItemView BuildThemeItemPrefab()
        {
            var rt = Rect("ThemeItem", null); rt.sizeDelta = new Vector2(940, 190);
            var card = Img(rt, Muted, rounded: true, raycast: true);
            var select = rt.gameObject.AddComponent<Button>(); select.targetGraphic = card;
            var le = rt.gameObject.AddComponent<LayoutElement>(); le.preferredHeight = 190;
            var view = rt.gameObject.AddComponent<ThemeItemView>();

            var preview = LeftMiddle(Rect("Preview", rt), 30, 0, 130, 130); var previewBg = Img(preview, Color.white, rounded: true);
            var accent = Center(Rect("Accent", preview), 0, 0, 64, 64); var previewAccent = Img(accent, Primary, rounded: true);
            var locked = Stretch(Rect("Locked", preview)); Img(locked, Dim, rounded: true); Txt(locked, "Label", "잠김", 32, Color.white, TextAlignmentOptions.Center, true);

            var title = Txt(rt, "Title", "", 42, Ink, TextAlignmentOptions.Left, true); LeftMiddle(Rt(title), 190, 36, 480, 60);
            var status = Txt(rt, "Status", "", 30, InkSub, TextAlignmentOptions.Left); LeftMiddle(Rt(status), 190, -30, 480, 50);
            var equipped = Tag(rt, "Equipped", "사용 중", Success, Color.white, 26); TopRight(Rt(equipped.transform), 20, 16, 140, 44);
            var ad = Btn(rt, "AdTrial", "AD 체험", Warn, Color.white, 30); RightMiddle(Rt(ad), 24, -20, 200, 90);

            Wire.Obj(view, "select", select); Wire.Obj(view, "adTrial", ad); Wire.Obj(view, "title", title); Wire.Obj(view, "status", status);
            Wire.Obj(view, "previewBg", previewBg); Wire.Obj(view, "previewAccent", previewAccent);
            Wire.Obj(view, "lockedOverlay", locked.gameObject); Wire.Obj(view, "equippedMark", equipped);
            return SavePrefab<ThemeItemView>(rt.gameObject, ThemeItemPrefabPath);
        }

        static CalendarDayView BuildCalendarDayPrefab()
        {
            var rt = Rect("CalendarDay", null); rt.sizeDelta = new Vector2(128, 120);
            var view = rt.gameObject.AddComponent<CalendarDayView>();
            var stampRt = Center(Rect("Stamp", rt), 0, 0, 86, 86); Img(stampRt, Hex("#CFE9DA"), rounded: true);      // 클리어 스탬프(숫자 뒤)
            var day = Txt(rt, "Day", "", 38, Ink, TextAlignmentOptions.Center, true);
            var today = BottomCenter(Rect("TodayMark", rt), 8, 60, 8); Img(today, Primary, rounded: true);
            Wire.Obj(view, "day", day); Wire.Obj(view, "stamp", stampRt.gameObject); Wire.Obj(view, "todayMark", today.gameObject);
            return SavePrefab<CalendarDayView>(rt.gameObject, CalendarDayPrefabPath);
        }

        // ───────── Main 씬 ─────────
        static IEnumerable<string> BuildMainScene(ThemeData[] themes, CellView cell, ThemeItemView themeItem, CalendarDayView day)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            var camera = cam.GetComponent<Camera>(); camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Bg;
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));     // 구 Input 사용: Player Settings > Active Input Handling = Both 권장

            var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;   // 캔버스가 항상 1080×1920 이상 → 좁은 화면(폴드 커버)에서도 좌우가 잘리지 않음
            var canvasRt = (RectTransform)canvasGo.transform;

            Img(Stretch(Rect("Background", canvasRt)), Bg);                                        // 노치 영역까지 배경색
            var safe = Stretch(Rect("SafeAreaRoot", canvasRt)); safe.gameObject.AddComponent<SafeAreaFitter>();

            var lobby = LobbyScreenBuilder.Build(safe);
            var game = GameScreenBuilder.Build(safe, canvas, cell, themes[0]);

            // 팝업 (SafeArea 밖, 전체 화면 딤)
            var layer = Stretch(Rect("PopupLayer", canvasRt));
            var popups = new PopupBase[]
            {
                PopupBuilder.Difficulty(layer), PopupBuilder.Pause(layer), PopupBuilder.Revive(layer), PopupBuilder.Result(layer),
                PopupBuilder.LevelUp(layer), PopupBuilder.Confirm(layer), PopupBuilder.Settings(layer), PopupBuilder.Stats(layer),
                PopupBuilder.Theme(layer, themeItem), PopupBuilder.Calendar(layer, day), PopupBuilder.Tutorial(layer),
            };

            BuildToast(canvasRt); BuildBlocker(canvasRt);

            var tmGo = new GameObject("ThemeManager"); var tm = tmGo.AddComponent<ThemeManager>(); Wire.Arr(tm, "themes", themes);
            var uiGo = new GameObject("UIManager"); var ui = uiGo.AddComponent<UIManager>();
            Wire.Arr(ui, "panels", lobby, game); Wire.Arr(ui, "popups", popups);

            var issues = UiValidator.Run(scene.GetRootGameObjects());
            EditorSceneManager.SaveScene(scene, MainScenePath);
            return issues;
        }

        static void BuildToast(RectTransform canvasRt)
        {
            var rt = BottomCenter(Rect("ToastLayer", canvasRt), 300, 900, 110);
            Img(rt, new Color(0.1f, 0.12f, 0.16f, 0.92f), rounded: true);
            var toast = rt.gameObject.AddComponent<Toast>();
            var label = Txt(rt, "Label", "", 34, Color.white); Stretch(Rt(label), 24, 8, 24, 8);
            Wire.Obj(toast, "label", label);
        }

        static void BuildBlocker(RectTransform canvasRt)
        {
            var rt = Stretch(Rect("BlockerLayer", canvasRt)); Img(rt, new Color(0, 0, 0, 0.35f), raycast: true);
            var blocker = rt.gameObject.AddComponent<Blocker>();
            var spin = Center(Rect("Spinner", rt), 0, 0, 90, 90); Img(spin, Color.white, rounded: true);
            Txt(spin, "Label", "...", 40, Ink, TextAlignmentOptions.Center, true);
            Wire.Obj(blocker, "spinner", spin);
        }

        // ───────── Boot 씬 ─────────
        static IEnumerable<string> BuildBootScene(BalanceConfigAsset balance)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            var camera = cam.GetComponent<Camera>(); camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Bg;

            var go = new GameObject("Bootstrap"); var boot = go.AddComponent<Bootstrap>();
            Wire.Obj(boot, "balanceAsset", balance); Wire.Str(boot, "mainScene", "Main");

            var issues = UiValidator.Run(scene.GetRootGameObjects());
            EditorSceneManager.SaveScene(scene, BootScenePath);
            return issues;
        }

        static void SetBuildSettings()
        {
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(BootScenePath, true), new EditorBuildSettingsScene(MainScenePath, true) };
        }

        static void Init() => UiKit.Init();
    }
}
