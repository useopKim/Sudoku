using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Sudoku.UI;
using static Sudoku.EditorTools.UiKit;

namespace Sudoku.EditorTools
{
    internal static class GameScreenBuilder
    {
        /// <summary>
        /// 세로 1080×1920 기준 레이아웃 (ContentRoot 기준 좌표):
        /// 상단 HUD(0~160) / 하단 툴바·키패드(0~350) 고정, 그 사이 Middle 영역 중앙에 BoardGroup(보드 1000 + 말풍선 + 자동 완성 = 1290).
        /// ContentRoot의 하단 inset을 배너 높이만큼 올려 배너와 겹치지 않게 한다.
        /// </summary>
        public static GamePanel Build(RectTransform parent, Canvas canvas, CellView cellPrefab, ThemeData defaultTheme)
        {
            var rt = Stretch(Rect("GamePanel", parent));
            var panel = rt.gameObject.AddComponent<GamePanel>();
            var content = Column(rt, "ContentRoot");      // 폭 1080 중앙 컬럼. 하단 inset(offsetMin.y)이 배너 높이만큼 올라간다

            var hud = BuildHud(content);

            // 중앙 영역: HUD 아래 ~ 툴바 위. 보드+힌트 말풍선+자동 완성을 한 묶음으로 세로 중앙에 둔다
            // (세로로 아주 긴 화면에서 위/아래로 몰리지 않고, 1920 기준에서는 기존 배치와 동일)
            var middle = Stretch(Rect("Middle", content), 0, 350, 0, 170);
            var group = Center(Rect("BoardGroup", middle), 0, 0, 1000, 1290);

            var board = BuildBoard(group, cellPrefab, defaultTheme, out var pauseCover);
            var bubble = BuildHintBubble(group);

            var auto = Btn(group, "AutoCompleteButton", "자동 완성", Success, Color.white, 42);
            TopCenter(Rt(auto), 1195, 520, 90);
            var autoComp = auto.gameObject.AddComponent<AutoCompleteButton>();

            var toolbar = BuildToolbar(content);
            var keypad = BuildKeypad(content);

            Wire.Obj(panel, "board", board); Wire.Obj(panel, "keypad", keypad); Wire.Obj(panel, "toolbar", toolbar); Wire.Obj(panel, "hud", hud);
            Wire.Obj(panel, "autoComplete", autoComp); Wire.Obj(panel, "hintBubble", bubble); Wire.Obj(panel, "pauseCover", pauseCover);
            Wire.Obj(panel, "contentRoot", content); Wire.Obj(panel, "canvas", canvas);
            return panel;
        }

        static HudView BuildHud(RectTransform content)
        {
            var rt = TopStretch(Rect("Hud", content), 10, 150, 30);
            var hud = rt.gameObject.AddComponent<HudView>();

            var pause = Btn(rt, "Pause", "II", Muted, Ink, 40); TopLeft(Rt(pause), 0, 30, 110, 90);
            var diff = Txt(rt, "Difficulty", "보통", 40, Ink, TextAlignmentOptions.Left, true); TopLeft(Rt(diff), 140, 30, 300, 90);
            var hearts = new Image[3];
            for (int i = 0; i < 3; i++) hearts[i] = Img(TopLeft(Rect("Heart_" + (i + 1), rt), 470 + i * 70, 47, 56, 56), Danger, rounded: true);
            var infinite = Tag(rt, "Unlimited", "무제한", Muted, Ink, 30); TopLeft(Rt(infinite.transform), 470, 47, 190, 56); infinite.SetActive(false);
            var timer = Txt(rt, "Timer", "00:00", 48, Ink, TextAlignmentOptions.Right, true); TopRight(Rt(timer), 0, 30, 240, 90);

            Wire.Obj(hud, "pause", pause); Wire.Obj(hud, "difficulty", diff); Wire.Obj(hud, "timer", timer);
            Wire.Arr(hud, "hearts", hearts); Wire.Obj(hud, "infinite", infinite);
            return hud;
        }

        static BoardView BuildBoard(RectTransform content, CellView cellPrefab, ThemeData theme, out GameObject pauseCover)
        {
            var rt = TopCenter(Rect("Board", content), 0, 1000, 1000);
            Img(rt, Card);
            var view = rt.gameObject.AddComponent<BoardView>();

            var grid = Stretch(Rect("Grid", rt));
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(1000f / 9f, 1000f / 9f); gl.spacing = Vector2.zero;
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 9;

            var cover = Stretch(Rect("PauseCover", rt));
            Img(cover, Card, raycast: true);
            Txt(cover, "Label", "일시정지", 70, InkSub, TextAlignmentOptions.Center, true);
            cover.gameObject.SetActive(false);

            Wire.Obj(view, "grid", grid); Wire.Obj(view, "cellPrefab", cellPrefab); Wire.Obj(view, "theme", theme);
            pauseCover = cover.gameObject;
            return view;
        }

        static HintBubble BuildHintBubble(RectTransform content)
        {
            var host = TopCenter(Rect("HintBubble", content), 1015, 980, 165);
            var hb = host.gameObject.AddComponent<HintBubble>();
            var bubble = Stretch(Rect("Bubble", host)); Img(bubble, HintBg, rounded: true, raycast: true);

            var msg = Txt(bubble, "Message", "", 32, Ink, TextAlignmentOptions.Left); Stretch(Rt(msg), 28, 16, 200, 16);
            var reveal = Btn(bubble, "Reveal", "정답 보기", Warn, Color.white, 30); RightMiddle(Rt(reveal), 20, -30, 170, 80);
            var close = Btn(bubble, "Close", "닫기", Muted, Ink, 26); TopRight(Rt(close), 20, 10, 110, 52);

            Wire.Obj(hb, "root", bubble.gameObject); Wire.Obj(hb, "message", msg); Wire.Obj(hb, "reveal", reveal); Wire.Obj(hb, "close", close);
            return hb;
        }

        static ToolbarView BuildToolbar(RectTransform content)
        {
            var rt = BottomCenter(Rect("Toolbar", content), 190, 1000, 140);
            var tb = rt.gameObject.AddComponent<ToolbarView>();
            string[] names = { "Undo", "Erase", "Note", "Hint", "AutoNotes" };
            string[] labels = { "되돌리기", "지우개", "메모", "힌트", "자동 메모" };
            var btn = new Button[5];
            for (int i = 0; i < 5; i++) { btn[i] = Btn(rt, names[i], labels[i], Card, Ink, 30); BottomLeft(Rt(btn[i]), i * 202, 0, 192, 140); }

            // 메모: ON/OFF 표시
            var noteState = Txt(btn[2].transform, "State", "OFF", 28, Primary, TextAlignmentOptions.Top, true); Stretch(Rt(noteState), 0, 0, 0, 10);
            // 힌트: 잔여 개수 / [AD] / 안내 중 [정답]
            var hintCount = Txt(btn[3].transform, "Count", "1", 28, Primary, TextAlignmentOptions.Top, true); Stretch(Rt(hintCount), 0, 0, 0, 10);
            var hintAd = Tag(btn[3].transform, "AdIcon", "AD", Accent, Ink, 26); TopRight(Rt(hintAd.transform), 8, 8, 64, 36); hintAd.SetActive(false);
            var hintReveal = Tag(btn[3].transform, "RevealMark", "정답", Warn, Color.white, 24); TopRight(Rt(hintReveal.transform), 8, 8, 80, 36); hintReveal.SetActive(false);
            var notesAd = Tag(btn[4].transform, "AdIcon", "AD", Accent, Ink, 26); TopRight(Rt(notesAd.transform), 8, 8, 64, 36);

            Wire.Obj(tb, "undo", btn[0]); Wire.Obj(tb, "erase", btn[1]); Wire.Obj(tb, "note", btn[2]); Wire.Obj(tb, "hint", btn[3]); Wire.Obj(tb, "autoNotes", btn[4]);
            Wire.Obj(tb, "noteState", noteState); Wire.Obj(tb, "hintCount", hintCount);
            Wire.Obj(tb, "hintAdIcon", hintAd); Wire.Obj(tb, "hintRevealMark", hintReveal); Wire.Obj(tb, "autoNotesAdIcon", notesAd);
            return tb;
        }

        static KeypadView BuildKeypad(RectTransform content)
        {
            var rt = BottomCenter(Rect("Keypad", content), 20, 1000, 150);
            var kp = rt.gameObject.AddComponent<KeypadView>();
            var buttons = new Button[9]; var remain = new TextMeshProUGUI[9]; var marks = new Image[9];
            for (int i = 0; i < 9; i++)
            {
                buttons[i] = Btn(rt, "Key_" + (i + 1), (i + 1).ToString(), Card, Primary, 70); BottomLeft(Rt(buttons[i]), i * 112, 0, 104, 150);
                remain[i] = Txt(buttons[i].transform, "Remain", "9", 26, InkSub, TextAlignmentOptions.TopRight); Stretch(Rt(remain[i]), 0, 0, 10, 6);
                var mark = BottomCenter(Rect("ActiveMark", buttons[i].transform), 8, 70, 8); marks[i] = Img(mark, Primary, rounded: true); marks[i].enabled = false;
            }
            Wire.Arr(kp, "buttons", buttons); Wire.Arr(kp, "remainLabels", remain); Wire.Arr(kp, "activeMarks", marks);
            return kp;
        }
    }
}
