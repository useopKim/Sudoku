using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Sudoku.UI
{
    /// <summary>간단 로컬라이제이션. Resources/Localization/{lang}.json  →  {"entries":[{"key":"..","value":".."}]}</summary>
    public static class Loc
    {
        [Serializable] class Entry { public string key, value; }
        [Serializable] class Table { public List<Entry> entries = new List<Entry>(); }

        static readonly Dictionary<string, string> _map = new Dictionary<string, string>();
        public static string Language { get; private set; } = "";

        public static void Load(string lang)
        {
            _map.Clear(); Language = lang;
            var ta = Resources.Load<TextAsset>("Localization/" + lang);
            if (ta == null) return;
            var t = JsonUtility.FromJson<Table>(ta.text);
            foreach (var e in t.entries) _map[e.key] = e.value;
        }

        /// <summary>첫 사용 시 설정 언어(없으면 ko)로 자동 로드. 설정에서 언어를 바꾸면 Load()를 다시 호출.</summary>
        static void EnsureLoaded()
        {
            if (Language.Length > 0) return;
            var ctx = Sudoku.Game.GameContext.Current;
            Load(ctx != null && !string.IsNullOrEmpty(ctx.Settings.language) ? ctx.Settings.language : "ko");
        }

        public static string T(string key, string fallback = null) { EnsureLoaded(); return _map.TryGetValue(key, out var v) ? v : (fallback ?? key); }
        public static string F(string key, params object[] args) => string.Format(T(key), args);

        /// <summary>키가 없으면 fallback 문구로 포맷. 포맷 오류 시 원문 반환.</summary>
        public static string Fmt(string key, string fallback, params object[] args)
        {
            string f = T(key, fallback);
            try { return string.Format(f, args); } catch (FormatException) { return f; }
        }
    }

    /// <summary>TMP 텍스트에 부착하면 key로 현지화 문구를 채운다.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class LocalizedText : MonoBehaviour
    {
        [SerializeField] string key;
        void OnEnable() { var t = GetComponent<TMP_Text>(); t.text = Loc.T(key, t.text); }
    }
}
