using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Sudoku.Game;

namespace Sudoku.UI
{
    /// <summary>첫 실행 튜토리얼(5페이지, 건너뛰기 가능). 문구 키: tut_{n}_title / tut_{n}_body, 없으면 아래 기본 문구.</summary>
    public sealed class TutorialPopup : PopupBase
    {
        static readonly string[,] Fallback =
        {
            { "스도쿠 규칙", "9×9 칸을 숫자 1~9로 채워요. 가로줄, 세로줄, 굵은 선으로 나뉜 3×3 칸마다 같은 숫자가 한 번씩만 들어가야 해요." },
            { "숫자 입력", "빈칸을 누르고 아래 숫자 키를 눌러요. 틀리면 하트가 줄어들고, 하트 3개를 모두 잃으면 게임이 끝나요." },
            { "메모 모드", "확실하지 않을 땐 ✏ 메모를 켜고 후보 숫자를 작게 적어 두세요. 정답을 넣으면 같은 줄의 메모는 자동으로 지워져요." },
            { "힌트", "💡 힌트를 누르면 먼저 어떤 칸을 어떻게 풀 수 있는지 알려 줘요. 한 번 더 누르면 정답을 넣어 줘요. 무료 힌트를 다 쓰면 광고를 보고 받을 수 있어요." },
            { "매일 도전", "오늘의 도전은 매일 같은 퍼즐이 열려요. 연속으로 도전하면 경험치 보너스를 받고, 달력에 스탬프가 쌓여요." },
        };

        [SerializeField] TMP_Text title, body, pageLabel, nextLabel;
        [SerializeField] GameObject[] pageVisuals;                 // 페이지별 일러스트(선택)
        [SerializeField] Button next, skip;

        int _page;
        int PageCount => Fallback.GetLength(0);

        protected override void Awake()
        {
            base.Awake();
            next.onClick.AddListener(() => { if (_page >= PageCount - 1) Finish(); else { _page++; Render(); } });
            skip.onClick.AddListener(Finish);
        }

        protected override void OnShown() { _page = 0; Render(); }

        void Render()
        {
            title.text = Loc.T("tut_" + (_page + 1) + "_title", Fallback[_page, 0]);
            body.text = Loc.T("tut_" + (_page + 1) + "_body", Fallback[_page, 1]);
            pageLabel.text = (_page + 1) + " / " + PageCount;
            nextLabel.text = _page >= PageCount - 1 ? Loc.T("tut_start", "시작하기") : Loc.T("tut_next", "다음");
            if (pageVisuals != null) for (int i = 0; i < pageVisuals.Length; i++) if (pageVisuals[i] != null) pageVisuals[i].SetActive(i == _page);
        }

        void Finish() { GameContext.Current.Flow.CompleteTutorial(); Close(); }
        public override bool OnBack() { Finish(); return true; }
    }
}
