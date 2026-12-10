using System;
using System.IO;
using UnityEngine;
using Sudoku.Game;

namespace Sudoku.Services
{
    /// <summary>JSON 로컬 저장. tmp 기록 → .bak 보존 → 교체 순서로 저장 중 크래시에도 직전 데이터를 복구한다.</summary>
    public sealed class LocalSaveService : ISaveService
    {
        readonly string _dir;
        public LocalSaveService(string dir = null) { _dir = dir ?? Application.persistentDataPath; }

        string P(string name) => Path.Combine(_dir, name + ".json");

        public bool Exists(string name) => File.Exists(P(name)) || File.Exists(P(name) + ".bak");

        public T Load<T>(string name) where T : class, new()
        {
            string main = P(name);
            foreach (string path in new[] { main, main + ".tmp", main + ".bak" })    // 손상 시 다음 후보로
            {
                try
                {
                    if (!File.Exists(path)) continue;
                    var obj = JsonUtility.FromJson<T>(File.ReadAllText(path));
                    if (obj != null) return obj;
                }
                catch (Exception e) { Debug.LogWarning($"[Save] {path} 읽기 실패: {e.Message}"); }
            }
            return new T();
        }

        public void Save<T>(string name, T data) where T : class
        {
            try
            {
                string path = P(name), tmp = path + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(data));
                if (File.Exists(path)) { File.Copy(path, path + ".bak", true); File.Delete(path); }
                File.Move(tmp, path);
            }
            catch (Exception e) { Debug.LogWarning($"[Save] {name} 저장 실패: {e.Message}"); }
        }

        public void Delete(string name)
        {
            string p = P(name);
            foreach (string f in new[] { p, p + ".bak", p + ".tmp" }) { try { if (File.Exists(f)) File.Delete(f); } catch { } }
        }
    }
}
