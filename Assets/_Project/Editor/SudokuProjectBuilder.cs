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

        [MenuItem("Sudoku/1. Build All (처음 한 번만: 씬을 새로 만듭니다)")]
        public static void BuildAllMenu() => BuildAll(interactive: true);

        /// <summary>
        /// 연결(SerializeField)을 그대로 두고 겉모습만 바꾼다: 테마 팔레트, 프리팹(메모 글자 포함), 열려 있는 Main 씬의 색·둥근 모서리·그림자·글자.
        /// 몇 번을 실행해도 안전하다(장식 오브젝트는 Deco_/Shadow_ 이름으로 재사용).
        /// </summary>
        [MenuItem("Sudoku/3. Apply Style (연결 유지, 겉모습만 변경)")]
        public static void ApplyStyleMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            if (!roots.Any(g => g.name == "Canvas") && System.IO.File.Exists(MainScenePath))
            {
                scene = EditorSceneManager.OpenScene(MainScenePath); roots = scene.GetRootGameObjects();       // Main 씬이 아니면 Main 씬을 열어 적용
            }
            Backup(MainScenePath, "before_style");
            SudokuStyler.ApplyAll(roots);
            var issues = UiValidator.Run(roots);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            string msg = "스타일 적용 완료 (씬 연결은 변경하지 않음)." + (issues.Count == 0 ? "\n연결 점검: 이상 없음" : "\n미연결 항목 " + issues.Count + "개 — Console 확인")
                       + (SudokuStyler.Log.Count > 0 ? "\n건너뛴 항목 " + SudokuStyler.Log.Count + "개 — Console 확인" : "");
            foreach (var l in SudokuStyler.Log) Debug.LogWarning("[Sudoku] " + l);
            foreach (var i in issues) Debug.LogWarning("[Sudoku] " + i);
            Debug.Log("[Sudoku] " + msg);
            EditorUtility.DisplayDialog("Sudoku Style", msg, "확인");
        }

        /// <summary>덮어쓰기 전에 Scenes/Backup 으로 복사본을 남긴다.</summary>
        internal static void Backup(string assetPath, string tag)
        {
            if (!System.IO.File.Exists(assetPath)) return;
            string dir = Root + "/Scenes/Backup";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(Root + "/Scenes", "Backup");
            string name = System.IO.Path.GetFileNameWithoutExtension(assetPath) + "_" + tag + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".unity";
            AssetDatabase.CopyAsset(assetPath, dir + "/" + name);
        }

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
            bool exists = System.IO.File.Exists(MainScenePath) || System.IO.File.Exists(BootScenePath);
            if (interactive && exists && !EditorUtility.DisplayDialog("Sudoku Builder",
                "Boot/Main 씬이 이미 있습니다. 계속하면 씬이 새로 만들어져 직접 연결한 내용이 사라집니다 (기존 씬은 Scenes/Backup 에 복사).\n\n겉모습만 바꾸려면 '3. Apply Style' 을 사용하세요. 계속할까요?", "새로 만들기")) return report;
            Backup(MainScenePath, "before_build"); Backup(BootScenePath, "before_build");
            Init();
            EnsureFolders();

            // 작업용 빈 씬 (프리팹 제작 중 사용자의 씬을 건드리지 않기 위함)
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var themes = BuildThemes(); report.Themes = themes.Length;
            var balance = BuildBalance();
            var cell = BuildCellPrefab(); var themeItem = BuildThemeItemPrefab(); var day = BuildCalendarDayPrefab(); report.Prefabs = 3;
            SudokuStyler.StylePrefabs();                                         // 둥근 모서리/메모 글자 등 겉모습
            LanguageSetup.ApplyToPrefabs();                                       // 다국어 라벨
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
            var list = new List<ThemeData>();
            foreach (var p in UiStyle.Themes)
            {
                var t = ScriptableObject.CreateInstance<ThemeData>(); UiStyle.Apply(t, p);
                string path = Root + "/Themes/Theme_" + p.Id + ".asset";
                AssetDatabase.CreateAsset(t, path); AssetDatabase.SaveAssets();
                list.Add(AssetDatabase.LoadAssetAtPath<ThemeData>(path) ?? t);      // 디스크에 저장된 에셋 참조로 연결(씬 직렬화 안정화)
            }
            return list.ToArray();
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
            var value = Txt(rt, "Value", "", UiStyle.ValueFontSize, Ink, TextAlignmentOptions.Center, true);
            var notes = Txt(rt, "Notes", "", UiStyle.NotesFontSize, InkSub, TextAlignmentOptions.Center, true); Stretch(Rt(notes), UiStyle.NotesInset, UiStyle.NotesInset, UiStyle.NotesInset, UiStyle.NotesInset);   // 3×3 메모(rich text, mspace)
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

            SudokuStyler.StyleScene(scene.GetRootGameObjects());               // 구조는 위에서 만들고, 겉모습은 스타일러가 입힌다
            LanguageSetup.ApplyToRoots(scene.GetRootGameObjects());            // 언어 선택 줄 + 현지화 라벨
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
