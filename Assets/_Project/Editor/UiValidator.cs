using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Sudoku.EditorTools
{
    /// <summary>Sudoku.* 컴포넌트의 [SerializeField] 오브젝트 참조가 비어 있는지 검사한다 (빌더 결과 점검 / 수동 편집 후 점검 겸용).</summary>
    public static class UiValidator
    {
        public static List<string> Run(IEnumerable<GameObject> roots)
        {
            var issues = new List<string>();
            foreach (var r in roots) Walk(r.transform, r.name, issues);
            return issues;
        }

        static void Walk(Transform t, string path, List<string> issues)
        {
            foreach (var mb in t.gameObject.GetComponents<MonoBehaviour>())
            {
                if (mb == null) { issues.Add(path + ": 누락된 스크립트(Missing)"); continue; }
                var type = mb.GetType();
                if (type.Namespace == null || !type.Namespace.StartsWith("Sudoku")) continue;
                for (var tt = type; tt != null && tt != typeof(MonoBehaviour); tt = tt.BaseType)
                    foreach (var f in tt.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    {
                        if (!f.IsPublic && f.GetCustomAttribute<SerializeField>() == null) continue;
                        CheckField(mb, f, path + "/" + type.Name, issues);
                    }
            }
            for (int i = 0; i < t.childCount; i++) Walk(t.GetChild(i), path + "/" + t.GetChild(i).name, issues);
        }

        static bool IsNull(object o) => o == null || (o is UnityEngine.Object u && !u);

        static void CheckField(MonoBehaviour mb, FieldInfo f, string where, List<string> issues)
        {
            var ft = f.FieldType; object v = f.GetValue(mb);
            if (typeof(UnityEngine.Object).IsAssignableFrom(ft)) { if (IsNull(v)) issues.Add($"{where}.{f.Name} 미연결"); }
            else if (ft.IsArray && typeof(UnityEngine.Object).IsAssignableFrom(ft.GetElementType()))
            {
                var arr = (Array)v;
                if (arr == null || arr.Length == 0) { issues.Add($"{where}.{f.Name} 배열이 비어 있음"); return; }
                for (int i = 0; i < arr.Length; i++) if (IsNull(arr.GetValue(i))) issues.Add($"{where}.{f.Name}[{i}] 미연결");
            }
        }
    }
}
