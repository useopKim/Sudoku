using System;
using System.Collections.Generic;
using UnityEngine;
using Sudoku.Game;

namespace Sudoku.UI
{
    /// <summary>보드 테마 적용 관리. 장착 테마는 진행 데이터에 저장, 광고 체험(Trial)은 앱 실행 동안만 유효.</summary>
    public sealed class ThemeManager : MonoBehaviour
    {
        public static ThemeManager Instance { get; private set; }

        [SerializeField] ThemeData[] themes;              // id: light, dark, pastel, wood, hanji (ThemeRules.Table과 일치)

        ThemeData _current;
        public ThemeData Current => _current;
        public string TrialId { get; private set; }
        public IReadOnlyList<ThemeData> All => themes;
        public event Action<ThemeData> ThemeChanged;

        void Awake()
        {
            Instance = this;
            var ctx = GameContext.Current;
            Apply(ctx != null ? ctx.Progress.equippedTheme : "light");
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public ThemeData Get(string id)
        {
            foreach (var t in themes) if (t != null && t.id == id) return t;
            return null;
        }

        public void Apply(string id)
        {
            var t = Get(id) ?? (themes.Length > 0 ? themes[0] : null);
            if (t == null || _current == t) return;
            _current = t; ThemeChanged?.Invoke(t);
        }

        /// <summary>해금 테마 장착(저장).</summary>
        public void Equip(string id)
        {
            var ctx = GameContext.Current;
            if (!ThemeRules.IsUnlocked(ctx.Progress, id)) return;
            TrialId = null; ctx.Flow.EquipTheme(id); Apply(id);
        }

        /// <summary>미해금 테마 체험(저장 안 함, 앱 재실행 시 원래 테마로 복귀).</summary>
        public void Trial(string id) { TrialId = id; Apply(id); }
    }
}
