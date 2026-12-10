using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Sudoku.UI;
using static Sudoku.EditorTools.UiKit;

namespace Sudoku.EditorTools
{
    internal static class LobbyScreenBuilder
    {
        public static LobbyPanel Build(RectTransform parent)
        {
            var rt = Stretch(Rect("LobbyPanel", parent));
            var panel = rt.gameObject.AddComponent<LobbyPanel>();

            // ── 상단 바: 닉네임 / 등급 / 레벨 / 경험치 ──
            var nickname = Txt(rt, "Nickname", "게스트", 40, Ink, TextAlignmentOptions.Left, true); TopLeft(Rt(nickname), 40, 30, 520, 60);
            var signIn = Btn(rt, "SignIn", "로그인", Primary, Color.white, 30); TopRight(Rt(signIn), 40, 28, 260, 64);
            var badge = Img(TopLeft(Rect("TierBadge", rt), 40, 112, 56, 56), Hex("#B5703C"), rounded: true);
            var tierText = Txt(rt, "TierText", "브론즈", 34, InkSub, TextAlignmentOptions.Left, true); TopLeft(Rt(tierText), 112, 108, 260, 64);
            var levelText = Txt(rt, "LevelText", "Lv.1", 44, Ink, TextAlignmentOptions.Left, true); TopLeft(Rt(levelText), 380, 104, 220, 70);
            var settings = Btn(rt, "Settings", "설정", Muted, Ink, 30); TopRight(Rt(settings), 40, 106, 200, 64);
            var expBar = Bar(rt, "ExpBar", Muted, Primary); TopCenter(Rt(expBar), 195, 1000, 26);
            var expText = Txt(rt, "ExpText", "0 / 102", 28, InkSub, TextAlignmentOptions.Right); TopCenter(Rt(expText), 228, 1000, 40);

            // ── 타이틀 ──
            var title = Txt(rt, "Title", "SUDOKU", 130, Primary, TextAlignmentOptions.Center, true); TopCenter(Rt(title), 330, 900, 170);
            var sub = Txt(rt, "Subtitle", "매일 한 판, 두뇌 운동", 34, InkSub); TopCenter(Rt(sub), 500, 900, 60);

            // ── 오늘의 도전 카드 ──
            var cardRt = TopCenter(Rect("DailyCard", rt), 600, 900, 210);
            var cardImg = Img(cardRt, PrimaryDark, rounded: true, raycast: true);
            var cardBtn = cardRt.gameObject.AddComponent<Button>(); cardBtn.targetGraphic = cardImg;
            var daily = cardRt.gameObject.AddComponent<DailyCard>();
            var info = Txt(cardRt, "Info", "오늘의 도전", 44, Color.white, TextAlignmentOptions.Left, true); TopLeft(Rt(info), 40, 28, 620, 70);
            var streak = Txt(cardRt, "Streak", "", 40, Accent, TextAlignmentOptions.Right, true); TopRight(Rt(streak), 40, 28, 200, 70);
            var cardSub = Txt(cardRt, "Desc", "매일 새로운 퍼즐, 연속 도전 보너스", 30, Hex("#DCE6FF"), TextAlignmentOptions.Left); TopLeft(Rt(cardSub), 40, 120, 640, 50);
            var done = Tag(cardRt, "DoneMark", "완료", Success, Color.white, 30); BottomRight(Rt(done.transform), 30, 24, 140, 56);
            var pulse = Tag(cardRt, "Pulse", "NEW", Accent, Ink, 28); BottomRight(Rt(pulse.transform), 30, 24, 120, 56);
            Wire.Obj(daily, "info", info); Wire.Obj(daily, "streak", streak); Wire.Obj(daily, "doneMark", done); Wire.Obj(daily, "pulse", pulse);

            // ── 이어하기 / 새 게임 ──
            var resume = Btn(rt, "Resume", "이어하기", Card, Ink, 38, out var resumeLabel); TopCenter(Rt(resume), 850, 900, 130);
            var newGame = Btn(rt, "NewGame", "새 게임 시작", Primary, Color.white, 54); TopCenter(Rt(newGame), 1010, 900, 170);

            // ── 하단 네비게이션 (업적 / 순위 / 테마 / 달력 / 통계) ──
            string[] labels = { "업적", "순위", "테마", "달력", "통계" };
            var nav = new Button[5];
            for (int i = 0; i < 5; i++) { nav[i] = Btn(rt, "Nav_" + labels[i], labels[i], Card, Ink, 32); BottomLeft(Rt(nav[i]), 70 + i * 190, 40, 180, 120); }

            Wire.Obj(panel, "nickname", nickname); Wire.Obj(panel, "levelText", levelText); Wire.Obj(panel, "tierText", tierText); Wire.Obj(panel, "expText", expText);
            Wire.Obj(panel, "expBar", expBar); Wire.Obj(panel, "tierBadge", badge);
            Wire.Colors(panel, "tierColors", Hex("#B5703C"), Hex("#A8B2C1"), Hex("#F2B134"), Hex("#5BC8D8"), Hex("#8E7BFF"));
            Wire.Obj(panel, "daily", daily); Wire.Obj(panel, "resume", resume); Wire.Obj(panel, "newGame", newGame); Wire.Obj(panel, "resumeLabel", resumeLabel);
            Wire.Obj(panel, "settings", settings); Wire.Obj(panel, "signIn", signIn);
            Wire.Obj(panel, "achievements", nav[0]); Wire.Obj(panel, "leaderboard", nav[1]); Wire.Obj(panel, "theme", nav[2]);
            Wire.Obj(panel, "calendar", nav[3]); Wire.Obj(panel, "stats", nav[4]);
            return panel;
        }
    }
}
