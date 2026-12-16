using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sudoku.UI
{
    /// <summary>
    /// 로컬라이제이션. Resources/Localization/{lang}.json  →  {"entries":[{"key":"..","value":".."}]}
    /// 지원 언어: ko / en / ja / zh(간체). 키가 없으면 ko 는 [코드 기본 문구 → 영어], 그 외 언어는 [영어 → 코드 기본 문구] 순으로 대체한다.
    /// </summary>
    public static class Loc
    {
        [Serializable] class Entry { public string key, value; }
        [Serializable] class Table { public List<Entry> entries = new List<Entry>(); }

        public static readonly string[] Languages = { "ko", "en", "ja", "zh" };

        static readonly Dictionary<string, string> _map = new Dictionary<string, string>();
        static readonly Dictionary<string, string> _en = new Dictionary<string, string>();
        public static string Language { get; private set; } = "";

        /// <summary>언어가 바뀌면 호출된다. LocalizedText 와 동적 문구를 가진 화면이 구독해 즉시 갱신한다.</summary>
        public static event Action Changed;

        /// <summary>언어 선택 버튼에 표시하는 이름(각 언어의 자국어 표기, 번역하지 않음).</summary>
        public static string NativeName(string code)
        {
            switch (code) { case "ko": return "한국어"; case "en": return "English"; case "ja": return "日本語"; case "zh": return "中文"; default: return code; }
        }

        /// <summary>기기 시스템 언어 → 지원 언어. 중국어(번체 포함)는 간체(zh)로 표시한다.</summary>
        public static string Detect()
        {
            switch (Application.systemLanguage)
            {
                case SystemLanguage.Korean: return "ko";
                case SystemLanguage.Japanese: return "ja";
                case SystemLanguage.Chinese: case SystemLanguage.ChineseSimplified: case SystemLanguage.ChineseTraditional: return "zh";
                default: return "en";
            }
        }

        public static void Load(string lang)
        {
            if (Array.IndexOf(Languages, lang) < 0) lang = "en";
            Fill(_map, lang);
            if (_en.Count == 0 || lang == "en") Fill(_en, "en");
            Language = lang;
            Changed?.Invoke();
        }

        static void Fill(Dictionary<string, string> dict, string lang)
        {
            dict.Clear();
            var ta = Resources.Load<TextAsset>("Localization/" + lang);
            if (ta == null) return;
            var t = JsonUtility.FromJson<Table>(ta.text);
            foreach (var e in t.entries) dict[e.key] = e.value;
        }

        /// <summary>첫 사용 시 저장된 언어로, 저장된 값이 없으면 시스템 언어로 자동 로드.</summary>
        static void EnsureLoaded()
        {
            if (Language.Length > 0) return;
            var ctx = Sudoku.Game.GameContext.Current;
            string saved = ctx != null ? ctx.Settings.language : null;
            Load(string.IsNullOrEmpty(saved) ? Detect() : saved);
        }

        public static string T(string key, string fallback = null)
        {
            EnsureLoaded();
            if (_map.TryGetValue(key, out var v)) return v;
            if (Language == "ko") { if (fallback != null) return fallback; if (_en.TryGetValue(key, out var e0)) return e0; }
            else { if (_en.TryGetValue(key, out var e1)) return e1; if (fallback != null) return fallback; }
            return key;
        }

        public static string F(string key, params object[] args) => string.Format(T(key), args);

        /// <summary>키가 없으면 fallback 문구로 포맷. 포맷 오류 시 원문 반환.</summary>
        public static string Fmt(string key, string fallback, params object[] args)
        {
            string f = T(key, fallback);
            try { return string.Format(f, args); } catch (FormatException) { return f; }
        }
    }
}
