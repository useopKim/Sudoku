using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using Sudoku.Core;
using Sudoku.EditorTools;
using Sudoku.Game;

namespace Sudoku.Tests
{
    /// <summary>다국어 문구 파일(ko/en/ja/zh)과 코드가 쓰는 키의 일관성 점검.</summary>
    public class LocalizationTests
    {
        public class Entry { public string key, value; }
        public class Table { public List<Entry> entries = new List<Entry>(); }

        static readonly string[] Langs = { "ko", "en", "ja", "zh" };
        static string Root => Path.Combine(Application.dataPath, "_Project");

        static Dictionary<string, string> Load(string lang)
        {
            var t = JsonUtility.FromJson<Table>(File.ReadAllText(Path.Combine(Root, "Resources/Localization", lang + ".json")));
            return t.entries.ToDictionary(e => e.key, e => e.value);
        }

        [Test] public void AllLanguages_SameKeys_NoEmptyValues_SamePlaceholders()
        {
            var ko = Load("ko");
            foreach (var l in Langs.Skip(1))
            {
                var d = Load(l);
                CollectionAssert.AreEquivalent(ko.Keys.ToArray(), d.Keys.ToArray());
                foreach (var kv in d)
                {
                    Assert.IsFalse(string.IsNullOrWhiteSpace(kv.Value), l + ":" + kv.Key + " 비어 있음");
                    var a = Regex.Matches(ko[kv.Key], @"\{\d+\}").Cast<Match>().Select(m => m.Value).OrderBy(x => x).ToArray();
                    var b = Regex.Matches(kv.Value, @"\{\d+\}").Cast<Match>().Select(m => m.Value).OrderBy(x => x).ToArray();
                    CollectionAssert.AreEqual(a, b, l + ":" + kv.Key + " 자리표시자({0}) 불일치");
                }
            }
        }

        [Test] public void KeysUsedInCode_ExistInEveryLanguage()
        {
            var rx = new Regex(@"Loc\.(?:T|Fmt|F)\(\s*""([a-z0-9_]+)""");
            var used = new HashSet<string>();
            foreach (var f in Directory.GetFiles(Path.Combine(Root, "Scripts"), "*.cs", SearchOption.AllDirectories))
                foreach (Match m in rx.Matches(File.ReadAllText(f))) if (!m.Groups[1].Value.EndsWith("_")) used.Add(m.Groups[1].Value);   // "diff_" + 변수 같은 접두어 제외
            foreach (var l in Langs)
            {
                var d = Load(l); var missing = used.Where(k => !d.ContainsKey(k)).ToArray();
                Assert.IsEmpty(missing, l + ": 코드가 쓰는데 없는 키 → " + string.Join(", ", missing));
            }
        }

        [Test] public void DynamicKeyFamilies_Exist()
        {
            var need = new List<string>();
            need.AddRange(Enum.GetNames(typeof(Difficulty)).Select(n => "diff_" + n.ToLowerInvariant()));
            need.AddRange(Enum.GetNames(typeof(Tier)).Select(n => "tier_" + n.ToLowerInvariant()));
            need.AddRange(ThemeRules.Table.Select(t => "theme_" + t.id));
            need.AddRange(Enum.GetNames(typeof(Technique)).Where(n => n != "None").Select(n => "tech_" + n.ToLowerInvariant()));
            for (int i = 1; i <= 5; i++) { need.Add("tut_" + i + "_title"); need.Add("tut_" + i + "_body"); }
            for (int i = 0; i < 7; i++) need.Add("wd_" + i);
            foreach (var l in Langs) { var d = Load(l); var miss = need.Where(k => !d.ContainsKey(k)).ToArray(); Assert.IsEmpty(miss, l + ": " + string.Join(", ", miss)); }
        }

        [Test] public void LabelMapping_KeysExist_AndKoreanLiteralMatchesKoJson()
        {
            var ko = Load("ko");
            foreach (var kv in LanguageSetup.Labels)
            {
                Assert.IsTrue(ko.ContainsKey(kv.Value), "ko.json 에 키 없음: " + kv.Value);
                Assert.AreEqual(kv.Key, ko[kv.Value], "씬 문구와 ko.json 값이 다름: " + kv.Value);
            }
            foreach (var l in Langs.Skip(1)) { var d = Load(l); foreach (var key in LanguageSetup.Labels.Values) Assert.IsTrue(d.ContainsKey(key), l + ": " + key); }
        }
    }
}
