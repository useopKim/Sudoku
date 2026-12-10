using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Sudoku.UI;
using static Sudoku.EditorTools.UiKit;

namespace Sudoku.EditorTools
{
    internal static class PopupBuilder
    {
        /// <summary>전체 화면 딤 + 중앙 창. 딤은 레이캐스트를 막아 뒤 화면 터치를 차단한다.</summary>
        static RectTransform Frame(Transform parent, string name, float w, float h, string title, out RectTransform window)
        {
            var root = Stretch(Rect(name, parent));
            Img(root, Dim, raycast: true);
            window = Center(Rect("Window", root), 0, 0, w, h);
            Img(window, Card, rounded: true, raycast: true);
            if (!string.IsNullOrEmpty(title))
            {
                var t = Txt(window, "Title", title, 54, Ink, TextAlignmentOptions.Center, true); TopCenter(Rt(t), 36, w - 80, 90);
            }
            return root;
        }

        static Button Close(RectTransform window, float w, string label = "닫기")
        {
            var b = Btn(window, "Close", label, Muted, Ink, 38); BottomCenter(Rt(b), 36, w - 120, 100);
            return b;
        }

        // ───────── 난이도 선택 ─────────
        public static DifficultyPopup Difficulty(Transform parent)
        {
            var root = Frame(parent, "DifficultyPopup", 900, 1180, "새 게임", out var win);
            var p = root.gameObject.AddComponent<DifficultyPopup>();
            Color[] colors = { Success, Primary, Warn, Danger };
            var btns = new Button[4]; var labels = new TextMeshProUGUI[4];
            for (int i = 0; i < 4; i++)
            {
                btns[i] = Btn(win, "Diff_" + i, "", colors[i], Color.white, 40, out labels[i]); TopCenter(Rt(btns[i]), 170 + i * 200, 780, 180);
            }
            var close = Close(win, 900);
            Wire.Arr(p, "buttons", btns); Wire.Arr(p, "labels", labels); Wire.Obj(p, "close", close);
            return p;
        }

        // ───────── 일시정지 ─────────
        public static PausePopup Pause(Transform parent)
        {
            var root = Frame(parent, "PausePopup", 800, 860, "일시정지", out var win);
            var p = root.gameObject.AddComponent<PausePopup>();
            var resume = Btn(win, "Resume", "계속하기", Primary, Color.white, 44); TopCenter(Rt(resume), 160, 640, 120);
            var newGame = Btn(win, "NewGame", "새 게임", Muted, Ink, 40); TopCenter(Rt(newGame), 310, 640, 120);
            var lobby = Btn(win, "Lobby", "메인으로", Muted, Ink, 40); TopCenter(Rt(lobby), 460, 640, 120);
            var settings = Btn(win, "Settings", "설정", Muted, Ink, 40); TopCenter(Rt(settings), 610, 640, 120);
            Wire.Obj(p, "resume", resume); Wire.Obj(p, "newGame", newGame); Wire.Obj(p, "lobby", lobby); Wire.Obj(p, "settings", settings);
            return p;
        }

        // ───────── 부활 ─────────
        public static RevivePopup Revive(Transform parent)
        {
            var root = Frame(parent, "RevivePopup", 820, 640, "하트를 모두 잃었어요", out var win);
            var p = root.gameObject.AddComponent<RevivePopup>();
            var body = Txt(win, "Body", "광고를 보면 하트 1개로 이어서 풀 수 있어요.\n(한 판에 한 번)", 30, InkSub); TopCenter(Rt(body), 150, 700, 130);
            var revive = Btn(win, "Revive", "광고 보고 부활", Primary, Color.white, 42); TopCenter(Rt(revive), 320, 660, 120);
            var giveUp = Btn(win, "GiveUp", "포기하기", Muted, Ink, 38); TopCenter(Rt(giveUp), 460, 660, 100);
            Wire.Obj(p, "revive", revive); Wire.Obj(p, "giveUp", giveUp);
            return p;
        }

        // ───────── 결과 ─────────
        public static ResultPopup Result(Transform parent)
        {
            var root = Frame(parent, "ResultPopup", 900, 1280, "", out var win);
            var p = root.gameObject.AddComponent<ResultPopup>();
            var title = Txt(win, "Title", "클리어!", 78, Primary, TextAlignmentOptions.Center, true); TopCenter(Rt(title), 40, 800, 110);

            var stars = new GameObject[3];
            for (int i = 0; i < 3; i++) { var s = Rect("Star_" + (i + 1), win); TopCenter(s, 170, 100, 100); s.anchoredPosition = new Vector2((i - 1) * 130, -170); Img(s, Accent, rounded: true); stars[i] = s.gameObject; }

            var stats = Txt(win, "Stats", "", 34, InkSub); TopCenter(Rt(stats), 300, 800, 60);

            var expArea = TopCenter(Rect("ExpArea", win), 390, 800, 280);
            var expGain = Txt(expArea, "ExpGain", "+0 EXP", 64, Ink, TextAlignmentOptions.Center, true); TopCenter(Rt(expGain), 0, 800, 90);
            var levelText = Txt(expArea, "Level", "Lv.1", 42, InkSub, TextAlignmentOptions.Center, true); TopCenter(Rt(levelText), 110, 800, 60);
            var expBar = Bar(expArea, "ExpBar", Muted, Primary); TopCenter(Rt(expBar), 190, 700, 34);

            var dbl = Btn(win, "DoubleExp", "EXP 2배 받기", Warn, Color.white, 42); TopCenter(Rt(dbl), 700, 700, 130);
            var ad = Tag(dbl.transform, "AdIcon", "AD", Accent, Ink, 28); TopRight(Rt(ad.transform), 16, 12, 80, 44);

            var newGame = Btn(win, "NewGame", "새 게임", Primary, Color.white, 40); BottomLeft(Rt(newGame), 60, 60, 380, 130);
            var lobby = Btn(win, "Lobby", "메인으로", Muted, Ink, 40); BottomRight(Rt(lobby), 60, 60, 380, 130);

            Wire.Obj(p, "title", title); Wire.Obj(p, "stats", stats); Wire.Obj(p, "expGain", expGain); Wire.Obj(p, "levelText", levelText);
            Wire.Arr(p, "stars", stars); Wire.Obj(p, "expArea", expArea.gameObject); Wire.Obj(p, "expBar", expBar);
            Wire.Obj(p, "doubleExp", dbl); Wire.Obj(p, "newGame", newGame); Wire.Obj(p, "lobby", lobby); Wire.Obj(p, "doubleAdIcon", ad);
            return p;
        }

        public static LevelUpPopup LevelUp(Transform parent)
        {
            var root = Frame(parent, "LevelUpPopup", 800, 620, "", out var win);
            var p = root.gameObject.AddComponent<LevelUpPopup>();
            var title = Txt(win, "Title", "레벨 업!", 78, Accent, TextAlignmentOptions.Center, true); TopCenter(Rt(title), 50, 700, 110);
            var body = Txt(win, "Body", "", 40, Ink); TopCenter(Rt(body), 190, 700, 200);
            var ok = Btn(win, "Ok", "확인", Primary, Color.white, 42); BottomCenter(Rt(ok), 50, 600, 120);
            Wire.Obj(p, "title", title); Wire.Obj(p, "body", body); Wire.Obj(p, "ok", ok);
            return p;
        }

        public static ConfirmPopup Confirm(Transform parent)
        {
            var root = Frame(parent, "ConfirmPopup", 800, 540, "", out var win);
            var p = root.gameObject.AddComponent<ConfirmPopup>();
            var title = Txt(win, "Title", "확인", 52, Ink, TextAlignmentOptions.Center, true); TopCenter(Rt(title), 40, 700, 80);
            var msg = Txt(win, "Message", "", 36, InkSub); TopCenter(Rt(msg), 140, 700, 170);
            var yes = Btn(win, "Yes", "확인", Primary, Color.white, 40); BottomLeft(Rt(yes), 50, 50, 330, 110);
            var no = Btn(win, "No", "취소", Muted, Ink, 40); BottomRight(Rt(no), 50, 50, 330, 110);
            Wire.Obj(p, "title", title); Wire.Obj(p, "message", msg); Wire.Obj(p, "yes", yes); Wire.Obj(p, "no", no);
            return p;
        }

        // ───────── 설정 ─────────
        public static SettingsPopup Settings(Transform parent)
        {
            var root = Frame(parent, "SettingsPopup", 940, 1400, "설정", out var win);
            var p = root.gameObject.AddComponent<SettingsPopup>();
            (string field, string label)[] rows =
            {
                ("sfx", "효과음"), ("haptic", "진동"), ("highlightRegion", "같은 줄/칸 강조"), ("highlightSameNumber", "같은 숫자 강조"),
                ("autoRemoveNotes", "정답 입력 시 메모 자동 삭제"), ("mistakeLimit", "실수 3회 제한"), ("numberFirst", "숫자 먼저 입력 모드"),
                ("colorBlind", "색약 모드"), ("twoStepHint", "2단계 힌트 (위치 안내 후 정답)")
            };
            for (int i = 0; i < rows.Length; i++)
            {
                var row = TopCenter(Rect("Row_" + rows[i].field, win), 150 + i * 96, 840, 84);
                var lbl = Txt(row, "Label", rows[i].label, 36, Ink, TextAlignmentOptions.Left); Stretch(Rt(lbl), 10, 0, 140, 0);
                var tg = Check(row, "Toggle"); RightMiddle(Rt(tg), 10, 0, 76, 76);
                Wire.Obj(p, rows[i].field, tg);
            }
            var privacy = Btn(win, "PrivacyOptions", "개인정보/광고 설정", Muted, Ink, 30); BottomLeft(Rt(privacy), 50, 190, 400, 100);
            var removeAds = Btn(win, "RemoveAds", "광고 제거", Warn, Color.white, 34); BottomRight(Rt(removeAds), 50, 190, 400, 100);
            var tutorial = Btn(win, "Tutorial", "튜토리얼 다시 보기", Muted, Ink, 30); BottomLeft(Rt(tutorial), 50, 50, 400, 100);
            var close = Btn(win, "Close", "닫기", Primary, Color.white, 38); BottomRight(Rt(close), 50, 50, 400, 100);
            Wire.Obj(p, "privacyOptions", privacy); Wire.Obj(p, "removeAds", removeAds); Wire.Obj(p, "tutorial", tutorial); Wire.Obj(p, "close", close);
            return p;
        }

        public static StatsPopup Stats(Transform parent)
        {
            var root = Frame(parent, "StatsPopup", 940, 1000, "통계", out var win);
            var p = root.gameObject.AddComponent<StatsPopup>();
            var body = Txt(win, "Body", "", 36, Ink, TextAlignmentOptions.TopLeft); Stretch(Rt(body), 50, 170, 50, 150);
            var close = Close(win, 940);
            Wire.Obj(p, "body", body); Wire.Obj(p, "close", close);
            return p;
        }

        // ───────── 테마 ─────────
        public static ThemePopup Theme(Transform parent, ThemeItemView itemPrefab)
        {
            var root = Frame(parent, "ThemePopup", 980, 1440, "테마", out var win);
            var p = root.gameObject.AddComponent<ThemePopup>();
            var content = Stretch(Rect("Content", win), 20, 160, 20, 140);
            var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 20; vlg.childControlWidth = true; vlg.childControlHeight = true; vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;
            vlg.childAlignment = TextAnchor.UpperCenter; vlg.padding = new RectOffset(0, 0, 0, 0);
            var close = Close(win, 980);
            Wire.Obj(p, "content", content); Wire.Obj(p, "itemPrefab", itemPrefab); Wire.Obj(p, "close", close);
            return p;
        }

        // ───────── 달력 ─────────
        public static CalendarPopup Calendar(Transform parent, CalendarDayView dayPrefab)
        {
            var root = Frame(parent, "CalendarPopup", 960, 1340, "", out var win);
            var p = root.gameObject.AddComponent<CalendarPopup>();
            var prev = Btn(win, "Prev", "<", Muted, Ink, 44); TopLeft(Rt(prev), 40, 36, 110, 84);
            var next = Btn(win, "Next", ">", Muted, Ink, 44); TopRight(Rt(next), 40, 36, 110, 84);
            var month = Txt(win, "Month", "2026.12", 54, Ink, TextAlignmentOptions.Center, true); TopCenter(Rt(month), 36, 600, 84);
            string[] wd = { "일", "월", "화", "수", "목", "금", "토" };
            for (int i = 0; i < 7; i++)
            {
                var w = Txt(win, "Weekday_" + i, wd[i], 30, i == 0 ? Danger : (i == 6 ? Primary : InkSub), TextAlignmentOptions.Center, true);
                TopLeft(Rt(w), 32 + i * 128, 150, 128, 50);
            }
            var grid = TopLeft(Rect("Grid", win), 32, 205, 896, 720);
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(128, 120); gl.spacing = Vector2.zero; gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 7;
            var progress = Txt(win, "Progress", "0 / 15", 38, InkSub, TextAlignmentOptions.Center, true); TopCenter(Rt(progress), 945, 800, 60);
            var claim = Btn(win, "Claim", "보상 받기", Warn, Color.white, 38, out var claimLabel); TopCenter(Rt(claim), 1020, 700, 110);
            var close = Btn(win, "Close", "닫기", Muted, Ink, 36); BottomCenter(Rt(close), 36, 700, 90);
            Wire.Obj(p, "monthTitle", month); Wire.Obj(p, "progress", progress); Wire.Obj(p, "claimLabel", claimLabel);
            Wire.Obj(p, "prev", prev); Wire.Obj(p, "next", next); Wire.Obj(p, "claim", claim); Wire.Obj(p, "close", close);
            Wire.Obj(p, "grid", grid); Wire.Obj(p, "dayPrefab", dayPrefab);
            return p;
        }

        // ───────── 튜토리얼 ─────────
        public static TutorialPopup Tutorial(Transform parent)
        {
            var root = Frame(parent, "TutorialPopup", 920, 1340, "", out var win);
            var p = root.gameObject.AddComponent<TutorialPopup>();
            var title = Txt(win, "Title", "", 62, Primary, TextAlignmentOptions.Center, true); TopCenter(Rt(title), 50, 800, 100);

            // 페이지별 일러스트 자리(교체용 플레이스홀더). 같은 위치에 겹쳐 두고 페이지마다 하나만 켠다.
            var visuals = new GameObject[5];
            for (int i = 0; i < 5; i++)
            {
                var v = TopCenter(Rect("Visual_" + (i + 1), win), 180, 760, 480); Img(v, Muted, rounded: true);
                Txt(v, "Placeholder", "일러스트 " + (i + 1), 40, InkSub); visuals[i] = v.gameObject; visuals[i].SetActive(i == 0);
            }
            var body = Txt(win, "Body", "", 36, Ink, TextAlignmentOptions.Top); TopCenter(Rt(body), 690, 800, 330);
            var page = Txt(win, "PageLabel", "1 / 5", 32, InkSub); TopCenter(Rt(page), 1030, 300, 50);
            var skip = Btn(win, "Skip", "건너뛰기", Muted, Ink, 34); BottomLeft(Rt(skip), 50, 50, 330, 120);
            var next = Btn(win, "Next", "다음", Primary, Color.white, 40, out var nextLabel); BottomRight(Rt(next), 50, 50, 460, 120);
            Wire.Obj(p, "title", title); Wire.Obj(p, "body", body); Wire.Obj(p, "pageLabel", page); Wire.Obj(p, "nextLabel", nextLabel);
            Wire.Arr(p, "pageVisuals", visuals); Wire.Obj(p, "next", next); Wire.Obj(p, "skip", skip);
            return p;
        }
    }
}
