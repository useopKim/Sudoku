using System.Linq;
using NUnit.Framework;
using Sudoku.EditorTools;
using Sudoku.Game;

namespace Sudoku.Tests
{
    /// <summary>디자인 토큰/스프라이트 생성 로직 점검 (Editor 전용 어셈블리 참조).</summary>
    public class StyleTests
    {
        [Test] public void RoundRect_CornerTransparent_CenterOpaque_Symmetric()
        {
            int r = 28, size = r * 2 + 2; var a = UiSprites.RoundRect(size, r);
            Assert.Less(a[0], 0.05f, "모서리 픽셀은 투명해야 함");
            Assert.Greater(a[(size / 2) * size + size / 2], 0.99f, "중앙은 불투명");
            for (int y = 0; y < size; y++) for (int x = 0; x < size / 2; x++)
                Assert.AreEqual(a[y * size + x], a[y * size + (size - 1 - x)], 0.001f, "좌우 대칭");
        }

        [Test] public void ShadowAlpha_FallsOffFromCenterToEdge()
        {
            int r = 24, blur = 20, size = (r + blur) * 2 + 2; var a = UiSprites.ShadowAlpha(size, r, blur);
            int mid = size / 2; byte center = a[mid * size + mid], edge = a[mid * size + 0];
            Assert.Greater(center, 200); Assert.Less(edge, 6, "가장자리는 거의 투명(잘림 없이 번짐이 끝남)");
            for (int x = mid; x < size - 1; x++) Assert.GreaterOrEqual(a[mid * size + x], a[mid * size + x + 1], "바깥으로 갈수록 단조 감소");
        }

        [Test] public void ThemePalettes_MatchThemeRules_AndNotesAreOpaque()
        {
            CollectionAssert.AreEquivalent(ThemeRules.Table.Select(t => t.id).ToArray(), UiStyle.Themes.Select(t => t.Id).ToArray());
            foreach (var p in UiStyle.Themes) Assert.AreEqual(1f, UiStyle.Hex(p.Note).a, 0.001f, p.Id + ": 메모 색은 불투명(가독성)");
        }

        [Test] public void NotesText_FitsInCell()
        {
            float cell = 1000f / 9f, inner = cell - 2 * UiStyle.NotesInset;
            float width = 5 * 0.6f * UiStyle.NotesFontSize;                                   // "1 2 3" = 문자 5개 × mspace 0.6em
            float height = 3 * (1.25f * UiStyle.NotesFontSize + UiStyle.NotesLineSpacing);     // 3줄 × (줄 높이 ≈ 1.25em + 줄 간격)
            Assert.LessOrEqual(width, inner, "메모 3열 폭이 셀을 넘음");
            Assert.LessOrEqual(height, inner, "메모 3줄 높이가 셀을 넘음 → NotesFontSize를 낮추거나 NotesLineSpacing을 더 음수로");
        }
    }
}
