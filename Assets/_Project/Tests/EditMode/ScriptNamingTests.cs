using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Sudoku.Tests
{
    /// <summary>
    /// MonoBehaviour / ScriptableObject 는 "클래스 이름 = 파일 이름" 이어야 씬/프리팹이 스크립트를 찾는다.
    /// 어긋나면 실행 시 "The referenced script (Unknown) on this Behaviour is missing!" 경고가 난다.
    /// </summary>
    public class ScriptNamingTests
    {
        [Test] public void MonoBehaviourAndScriptableObject_FileNameMatchesClassName()
        {
            string root = Path.Combine(Application.dataPath, "_Project/Scripts");
            if (!Directory.Exists(root)) { Assert.Ignore("스크립트 폴더를 찾지 못함: " + root); return; }
            var rx = new Regex(@"(?m)^\s*(?:public |internal )?(?:sealed )?(abstract )?class (\w+)\s*:\s*([\w\.<>, ]+)");
            var bad = new System.Collections.Generic.List<string>();
            foreach (var file in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories))
                foreach (Match m in rx.Matches(File.ReadAllText(file)))
                {
                    bool unityType = Regex.IsMatch(m.Groups[3].Value, @"\b(MonoBehaviour|PanelBase|PopupBase|ScriptableObject)\b");
                    if (unityType && !m.Groups[1].Success && m.Groups[2].Value + ".cs" != Path.GetFileName(file)) bad.Add(Path.GetFileName(file) + " → " + m.Groups[2].Value);
                }
            Assert.IsEmpty(bad, "파일 이름과 다른 컴포넌트 클래스: " + string.Join(", ", bad));
        }
    }
}
