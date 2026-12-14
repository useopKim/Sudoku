using System;
using UnityEngine;

namespace Sudoku.EditorTools
{
    /// <summary>
    /// 디자인 토큰(색/크기/둥근 정도/메모 숫자 크기) 한 곳 모음.
    /// 디자인을 바꾸고 싶으면 이 파일의 값만 고치고 메뉴 `Sudoku > 3. Apply Style` 을 실행한다 (씬의 연결은 유지됨).
    /// </summary>
    public static class UiStyle
    {
        public static Color Hex(string h)
        {
            int Part(int i) => Convert.ToInt32(h.Substring(1 + i * 2, 2), 16);
            return new Color(Part(0) / 255f, Part(1) / 255f, Part(2) / 255f, h.Length >= 9 ? Part(3) / 255f : 1f);
        }

        // ───────── 색 ─────────
        public static readonly Color
            Bg = Hex("#F4F6FB"), Surface = Hex("#FFFFFF"), SurfaceAlt = Hex("#EDF0F8"),
            Ink = Hex("#12162B"), InkSub = Hex("#667085"),
            Primary = Hex("#4C6FFF"), PrimaryDeep = Hex("#2F49D1"), PrimarySoft = Hex("#E8EDFF"),
            Accent = Hex("#FFB547"), AccentSoft = Hex("#FFF3DC"),
            Success = Hex("#1FB784"), SuccessSoft = Hex("#DDF6EC"),
            Danger = Hex("#F2495A"), DangerSoft = Hex("#FFE4E7"),
            Warn = Hex("#FF8A3D"), WarnSoft = Hex("#FFEBDD"),
            Line = Hex("#E3E7F1"), HintBg = Hex("#FFF6DB"),
            Dim = new Color(0.07f, 0.09f, 0.17f, 0.55f), ToastBg = new Color(0.07f, 0.09f, 0.17f, 0.94f),
            ShadowNavy = new Color(0.10f, 0.14f, 0.35f, 1f);          // 그림자 기본색(알파는 사용처에서)

        /// <summary>이전 빌더 팔레트. 이미 만들어진 씬/프리팹의 색을 새 팔레트로 옮길 때만 사용한다.</summary>
        public static class Legacy
        {
            public static readonly Color Bg = Hex("#F3F5F9"), Card = Hex("#FFFFFF"), Primary = Hex("#3B6FE0"), PrimaryDark = Hex("#2C55B3"),
                Ink = Hex("#1F2430"), InkSub = Hex("#6B7385"), Accent = Hex("#F2B134"), Danger = Hex("#E5484D"), Success = Hex("#2FA96B"),
                Warn = Hex("#F08A24"), Line = Hex("#D5DAE3"), Muted = Hex("#E7EAF1"), HintBg = Hex("#FFF4CC");
            public static readonly Color Dim = new Color(0f, 0f, 0f, 0.6f);
        }

        // ───────── 둥근 정도(반지름, 캔버스 단위) ─────────
        public const int RTiny = 12, RSmall = 16, RBoard = 24, RButton = 32, RCard = 44, RPill = 64;

        // ───────── 메모(후보) 숫자 — "메모가 잘 안 보일 때" 조정하는 값 ─────────
        /// <summary>셀(≈111 단위) 안에 3×3으로 들어가는 메모 글자 크기. 21 → 28. 더 키우면 3줄 높이가 셀을 넘는다(30 이하 권장).</summary>
        public const float NotesFontSize = 28f;
        /// <summary>메모 줄 간격(TMP lineSpacing). 글자를 키웠는데 3줄이 넘치면 -8 ~ -16 으로 낮춘다.</summary>
        public const float NotesLineSpacing = -4f;
        /// <summary>메모 텍스트 영역의 셀 가장자리 여백.</summary>
        public const float NotesInset = 3f;
        public const float ValueFontSize = 60f;

        // ───────── 테마 팔레트 (보드 색) ─────────
        public struct ThemePalette
        {
            public string Id, Bg, Selected, Region, SameNumber, Error, HintTarget, HintUnit, Given, User, Hint, ErrorText, Note, Thin, Thick;
        }

        /// <summary>textNote(메모 색)는 알파 100%의 진한 톤으로 둔다 (이전: 알파 80% 연한 회색 → 가독성 저하).</summary>
        public static readonly ThemePalette[] Themes =
        {
            new ThemePalette { Id = "light",  Bg = "#FFFFFF", Selected = "#CFDBFF", Region = "#EEF2FF", SameNumber = "#DCE5FF", Error = "#FFD9DD", HintTarget = "#FFE9A3", HintUnit = "#FFF6D6",
                               Given = "#12162B", User = "#3558F0", Hint = "#E08A00", ErrorText = "#E5384B", Note = "#4B5563", Thin = "#D9DEEA", Thick = "#2A3150" },
            new ThemePalette { Id = "dark",   Bg = "#1E2333", Selected = "#3A4F8F", Region = "#272D40", SameNumber = "#30406B", Error = "#5C2A33", HintTarget = "#6B5A1F", HintUnit = "#3A3520",
                               Given = "#EEF1FA", User = "#8FB1FF", Hint = "#FFC24D", ErrorText = "#FF7A86", Note = "#B6BED2", Thin = "#3E4660", Thick = "#A9B3CC" },
            new ThemePalette { Id = "pastel", Bg = "#FFF9F6", Selected = "#FFD9E4", Region = "#FFEDF2", SameNumber = "#E2EDFF", Error = "#FFCDD2", HintTarget = "#FFE8A8", HintUnit = "#FFF3D1",
                               Given = "#4A3F55", User = "#7A5CC8", Hint = "#E59A2E", ErrorText = "#E0505A", Note = "#7C6B8C", Thin = "#EBD7DE", Thick = "#9C8AA8" },
            new ThemePalette { Id = "wood",   Bg = "#F5E6CC", Selected = "#E3BC82", Region = "#ECD6B1", SameNumber = "#E0BF92", Error = "#EDB7AB", HintTarget = "#F6DA85", HintUnit = "#F8E9BD",
                               Given = "#4A2F17", User = "#1F5E8C", Hint = "#B8741A", ErrorText = "#B3261E", Note = "#6B4F32", Thin = "#CDB48A", Thick = "#6B4A26" },
            new ThemePalette { Id = "hanji",  Bg = "#F8F2E5", Selected = "#D9E5D1", Region = "#F0E9D7", SameNumber = "#E4E0C3", Error = "#EDC6BE", HintTarget = "#F2DE9A", HintUnit = "#F7ECC5",
                               Given = "#2B2B2B", User = "#8A2323", Hint = "#A8761B", ErrorText = "#B3261E", Note = "#6E6654", Thin = "#C4B99F", Thick = "#3A3226" },
        };

        public static void Apply(Sudoku.UI.ThemeData t, ThemePalette p)
        {
            t.id = p.Id; t.bg = Hex(p.Bg); t.bgSelected = Hex(p.Selected); t.bgRegion = Hex(p.Region); t.bgSameNumber = Hex(p.SameNumber); t.bgError = Hex(p.Error);
            t.bgHintTarget = Hex(p.HintTarget); t.bgHintUnit = Hex(p.HintUnit);
            t.textGiven = Hex(p.Given); t.textUser = Hex(p.User); t.textHint = Hex(p.Hint); t.textError = Hex(p.ErrorText); t.textNote = Hex(p.Note);
            t.lineThin = Hex(p.Thin); t.lineThick = Hex(p.Thick);
        }
    }
}
