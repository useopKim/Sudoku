using Sudoku.UI;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static Sudoku.EditorTools.UiStyle;

namespace Sudoku.EditorTools
{
    /// <summary>
    /// 이미 만들어진 씬/프리팹에 다국어(ko/en/ja/zh)를 입힌다. 오브젝트를 만들거나 지우지 않고 기존 연결을 바꾸지 않는다.
    ///  1) 씬에 한국어로 적힌 고정 문구에 LocalizedText(키)를 붙이고, 긴 번역에 대비해 글자 자동 축소를 켠다.
    ///  2) 설정 팝업에 언어 선택 줄(LanguageRow)을 추가하고 SettingsPopup.languageButtons 에 연결한다.
    ///  3) 한글 폰트에 일본어/중국어 폰트를 대체(Fallback)로 연결한다(폰트 에셋이 있을 때).
    /// 여러 번 실행해도 안전하다(이미 있는 것은 건너뜀).
    /// </summary>
    public static class LanguageSetup
    {
        /// <summary>씬에 적혀 있는 한국어 고정 문구 → 현지화 키. (런타임에 코드가 바꾸는 문구는 포함하지 않음)</summary>
        public static readonly Dictionary<string, string> Labels = new Dictionary<string, string>
        {
            { "닫기", "common_close" }, { "확인", "common_ok" }, { "취소", "common_cancel" }, { "설정", "settings" }, { "새 게임", "new_game" },
            { "메인으로", "to_main" }, { "계속하기", "resume_game" }, { "정답 보기", "hint_reveal" },
            { "로그인", "sign_in" }, { "매일 한 판, 두뇌 운동", "tagline" }, { "매일 새로운 퍼즐, 연속 도전 보너스", "daily_desc" }, { "완료", "done" },
            { "새 게임 시작", "start_new_game" }, { "이어하기", "resume" },
            { "업적", "nav_achievements" }, { "순위", "nav_leaderboard" }, { "테마", "nav_theme" }, { "달력", "nav_calendar" }, { "통계", "nav_stats" },
            { "무제한", "unlimited" }, { "일시정지", "paused" }, { "자동 완성", "auto_complete" },
            { "되돌리기", "tb_undo" }, { "지우개", "tb_erase" }, { "메모", "tb_note" }, { "힌트", "tb_hint" }, { "자동 메모", "tb_auto_notes" }, { "정답", "tb_answer" },
            { "하트를 모두 잃었어요", "revive_title" }, { "광고를 보면 하트 1개로 이어서 풀 수 있어요.\n(한 판에 한 번)", "revive_body" },
            { "광고 보고 부활", "revive_ad" }, { "포기하기", "give_up" }, { "EXP 2배 받기", "exp_double" },
            { "효과음", "set_sfx" }, { "진동", "set_haptic" }, { "같은 줄/칸 강조", "set_hl_region" }, { "같은 숫자 강조", "set_hl_same" },
            { "정답 입력 시 메모 자동 삭제", "set_auto_remove_notes" }, { "실수 3회 제한", "set_mistake_limit" }, { "숫자 먼저 입력 모드", "set_number_first" },
            { "색약 모드", "set_color_blind" }, { "2단계 힌트 (위치 안내 후 정답)", "set_two_step_hint" },
            { "개인정보/광고 설정", "set_privacy" }, { "광고 제거", "set_remove_ads" }, { "튜토리얼 다시 보기", "set_tutorial" }, { "언어", "set_language" },
            { "건너뛰기", "tut_skip" }, { "잠김", "theme_locked_label" }, { "AD 체험", "theme_ad_trial" }, { "사용 중", "theme_equipped" },
        };

        /// <summary>코드가 런타임에 문구를 직접 바꾸는 항목(팝업이름/오브젝트이름). 키를 붙이면 언어 변경 시 값이 덮어써질 수 있어 제외.</summary>
        static readonly HashSet<string> SkipPaths = new HashSet<string> { "ResultPopup/Title", "LevelUpPopup/Title", "ConfirmPopup/Title" };

        public sealed class Report { public int Bound, AlreadyBound, Skipped; public bool LanguageRowAdded, LanguageRowWired; public readonly List<string> Log = new List<string>(); }

        // ═════════ 메뉴 ═════════
        [MenuItem("Sudoku/4. Add Languages (연결 유지: 언어 선택 + 문구 현지화)")]
        public static void Menu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            if (!roots.Any(g => g.name == "Canvas") && File.Exists(SudokuProjectBuilder.MainScenePath))
            { scene = EditorSceneManager.OpenScene(SudokuProjectBuilder.MainScenePath); roots = scene.GetRootGameObjects(); }

            SudokuProjectBuilder.Backup(SudokuProjectBuilder.MainScenePath, "before_lang");
            var r = ApplyToRoots(roots);
            ApplyToPrefabs();
            string fonts = SetupFontFallbacks();
            var issues = UiValidator.Run(roots);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();

            foreach (var l in r.Log) Debug.LogWarning("[Sudoku] " + l);
            foreach (var i in issues) Debug.LogWarning("[Sudoku] " + i);
            string msg = $"문구 {r.Bound}개에 현지화 연결 (이미 연결됨 {r.AlreadyBound}, 제외 {r.Skipped})\n" +
                         (r.LanguageRowAdded ? "설정 팝업에 언어 선택 추가" : r.LanguageRowWired ? "언어 선택 연결 확인" : "언어 선택을 추가하지 못함 (Console 확인)") + "\n" +
                         "폰트: " + fonts + (issues.Count == 0 ? "\n연결 점검: 이상 없음" : "\n미연결 항목 " + issues.Count + "개 — Console 확인");
            Debug.Log("[Sudoku] " + msg);
            EditorUtility.DisplayDialog("Sudoku Languages", msg, "확인");
        }

        // ═════════ 씬/프리팹 ═════════
        public static Report ApplyToRoots(IEnumerable<GameObject> roots)
        {
            var r = new Report();
            var canvasGo = roots.FirstOrDefault(g => g.name == "Canvas");
            if (canvasGo == null) { r.Log.Add("Canvas 를 찾지 못함 (Main 씬에서 실행하세요)"); return r; }
            AddLanguageRow(canvasGo.transform, r);
            BindLabels(canvasGo.transform, r);
            return r;
        }

        public static void ApplyToPrefabs()
        {
            foreach (var path in new[] { SudokuProjectBuilder.ThemeItemPrefabPath })
            {
                var root = PrefabUtility.LoadPrefabContents(path); if (root == null) continue;
                try { BindLabels(root.transform, new Report()); PrefabUtility.SaveAsPrefabAsset(root, path); }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
        }

        static string PopupNameOf(Transform t)
        {
            for (var p = t; p != null && p.parent != null; p = p.parent) if (p.parent.name == "PopupLayer") return p.name;
            return "";
        }

        static void BindLabels(Transform root, Report r)
        {
            foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
            {
                string key = null;
                if (t.name.StartsWith("Weekday_") && int.TryParse(t.name.Substring(8), out int wd)) key = "wd_" + wd;
                else Labels.TryGetValue(t.text ?? "", out key);
                if (key == null) continue;
                if (SkipPaths.Contains(PopupNameOf(t.transform) + "/" + t.name)) { r.Skipped++; continue; }

                var lt = t.GetComponent<LocalizedText>();
                if (lt != null) { r.AlreadyBound++; continue; }
                lt = t.gameObject.AddComponent<LocalizedText>();
                Wire.Str(lt, "key", key);
                // 번역이 길어져도 칸을 넘지 않게: 현재 크기를 최대로 하고 55%까지 자동 축소
                t.enableAutoSizing = true; t.fontSizeMax = t.fontSize; t.fontSizeMin = Mathf.Round(t.fontSize * 0.55f);
                r.Bound++;
            }
            // 코드가 런타임에 채우는 문구(고정 라벨이 아니라 키가 붙지 않는 것)도 긴 번역에 대비해 자동 축소
            foreach (var (parent, name) in new[] { ("DailyCard", "Info"), ("DailyCard", "Streak"), ("Hud", "Difficulty"), ("Column", "TierText"), ("Column", "Nickname") })
            {
                var t = FindUnder(root, parent, name); var tm = t != null ? t.GetComponent<TMP_Text>() : null;
                if (tm != null && !tm.enableAutoSizing) { tm.enableAutoSizing = true; tm.fontSizeMax = tm.fontSize; tm.fontSizeMin = Mathf.Round(tm.fontSize * 0.55f); }
            }
            // 오늘의 도전 카드의 연속 일수("7-day streak")가 길어져도 한 줄로 보이도록 폭 확보
            var streak = Find(root, "Streak"); var sr = streak as RectTransform; if (sr != null && sr.sizeDelta.x < 380) sr.sizeDelta = new Vector2(380, sr.sizeDelta.y);
            // 제목(왼쪽)과 연속 일수(오른쪽)가 가로로 겹치지 않도록 제목 폭을 줄임 (카드 900 = 왼쪽 40 + 제목 430 + 사이 + 연속 380 + 오른쪽 40)
            var info = FindUnder(root, "DailyCard", "Info") as RectTransform; if (info != null && info.sizeDelta.x > 430) info.sizeDelta = new Vector2(430, info.sizeDelta.y);
        }

        /// <summary>이름이 parent 인 오브젝트 바로 아래의 name 자식(이름 중복 방지용).</summary>
        static Transform FindUnder(Transform root, string parent, string name)
        {
            var p = Find(root, parent); return p == null ? null : p.Find(name);
        }

        static Transform Find(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++) { var f = Find(root.GetChild(i), name); if (f != null) return f; }
            return null;
        }

        // ═════════ 언어 선택 줄 ═════════
        static void AddLanguageRow(Transform canvas, Report r)
        {
            var popupT = Find(canvas, "SettingsPopup");
            var popup = popupT != null ? popupT.GetComponent<SettingsPopup>() : null;
            var win = popupT != null ? popupT.Find("Window") as RectTransform : null;
            if (popup == null || win == null) { r.Log.Add("SettingsPopup/Window 를 찾지 못해 언어 선택을 추가하지 못함"); return; }

            var row = win.Find("LanguageRow") as RectTransform;
            if (row == null)
            {
                UiKit.Init();                                                       // 한글 폰트 로드 (TMP 리소스 확인)
                win.sizeDelta = new Vector2(win.sizeDelta.x, win.sizeDelta.y + 170);  // 아래쪽 버튼과의 사이에 줄을 넣을 공간
                var label = UiKit.Txt(win, "LanguageLabel", "언어", 36, Ink, TextAlignmentOptions.Left, true); UiKit.TopLeft(UiKit.Rt(label), 50, 1040, 400, 60);
                row = UiKit.TopCenter(UiKit.Rect("LanguageRow", win), 1105, 840, 84);
                for (int i = 0; i < Loc.Languages.Length; i++)
                {
                    var b = UiKit.Btn(row, "Lang_" + Loc.Languages[i], Loc.NativeName(Loc.Languages[i]), SurfaceAlt, Ink, 32);
                    UiKit.TopLeft(UiKit.Rt(b), i * 213, 0, 200, 84);
                    var img = b.GetComponent<Image>(); img.sprite = UiSprites.Round(RButton); img.type = Image.Type.Sliced;
                }
                r.LanguageRowAdded = true;
            }

            var buttons = Loc.Languages.Select(c => row.Find("Lang_" + c)?.GetComponent<Button>()).ToArray();
            if (buttons.Any(b => b == null)) { r.Log.Add("LanguageRow 의 버튼이 부족함"); return; }
            Wire.Arr(popup, "languageButtons", buttons);                            // 이 필드 하나만 연결
            r.LanguageRowWired = true;
        }

        // ═════════ 폰트 ═════════
        /// <summary>한글 폰트 에셋에 일본어/중국어 폰트를 대체로 연결. 폰트 에셋이 없으면 안내만 반환.</summary>
        public static string SetupFontFallbacks()
        {
            const string dir = "Assets/_Project/Fonts/";
            var main = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(dir + "KoreanFont SDF.asset");
            if (main == null) return "KoreanFont SDF.asset 이 없음 → 한글 폰트를 먼저 만드세요 (docs/11-localization.md §3)";
            var added = new List<string>(); var missing = new List<string>();
            foreach (var n in new[] { "JapanFont SDF.asset", "ChinaFont SDF.asset" })
            {
                var f = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(dir + n);
                if (f == null) { missing.Add(n); continue; }
                if (main.fallbackFontAssetTable == null) main.fallbackFontAssetTable = new List<TMP_FontAsset>();
                if (!main.fallbackFontAssetTable.Contains(f)) { main.fallbackFontAssetTable.Add(f); added.Add(n); }
            }
            EditorUtility.SetDirty(main);
            return (added.Count > 0 ? "대체 폰트 연결: " + string.Join(", ", added) : "대체 폰트 변경 없음") +
                   (missing.Count > 0 ? " / 없음: " + string.Join(", ", missing) + " (일본어·중국어 글자가 □로 보일 수 있음)" : "");
        }

        // ═════════ 폰트용 글자 집합 ═════════
        /// <summary>언어별 JSON 에 쓰인 글자 + 기본 ASCII 를 모아 txt 로 저장. Font Asset Creator 의 "Characters from File" 로 정적 아틀라스를 만들 때 사용.</summary>
        [MenuItem("Sudoku/5. Export Font Character Sets (언어별 글자 목록)")]
        public static void ExportCharacterSets()
        {
            const string dir = "Assets/_Project/Fonts";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/_Project", "Fonts");
            var report = new StringBuilder();
            foreach (var lang in Loc.Languages)
            {
                var ta = Resources.Load<TextAsset>("Localization/" + lang); if (ta == null) continue;
                var set = new SortedSet<char>();
                for (char c = ' '; c <= '~'; c++) set.Add(c);
                foreach (var e in JsonUtility.FromJson<Table>(ta.text).entries) foreach (var c in e.value) if (c != '\n') set.Add(c);
                File.WriteAllText(Path.Combine(Directory.GetCurrentDirectory(), dir, "CharacterSet_" + lang + ".txt"), new string(set.ToArray()), new UTF8Encoding(false));
                report.AppendLine($"{lang}: {set.Count}자");
            }
            AssetDatabase.Refresh();
            Debug.Log("[Sudoku] 글자 목록 저장 (Assets/_Project/Fonts/CharacterSet_*.txt)\n" + report);
            EditorUtility.DisplayDialog("Sudoku", "글자 목록을 저장했습니다.\n" + report, "확인");
        }

        [Serializable] class Entry { public string key, value; }
        [Serializable] class Table { public List<Entry> entries = new List<Entry>(); }
    }
}
