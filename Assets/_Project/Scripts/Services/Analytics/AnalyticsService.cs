using System.Text;
using UnityEngine;
using Sudoku.Game;
#if SUDOKU_FIREBASE
using Firebase.Analytics;
#endif

namespace Sudoku.Services
{
    /// <summary>Firebase Analytics 래퍼. SUDOKU_FIREBASE 심볼이 없으면 콘솔 로그로 대체.</summary>
    public sealed class AnalyticsService : IAnalyticsService
    {
        public void Log(string name, params (string key, object value)[] args)
        {
#if SUDOKU_FIREBASE
            var ps = new Parameter[args.Length];
            for (int i = 0; i < args.Length; i++)
            {
                object v = args[i].value;
                ps[i] = v is int n ? new Parameter(args[i].key, n)
                      : v is long l ? new Parameter(args[i].key, l)
                      : v is float f ? new Parameter(args[i].key, (double)f)
                      : v is double d ? new Parameter(args[i].key, d)
                      : v is bool b ? new Parameter(args[i].key, b ? 1L : 0L)
                      : new Parameter(args[i].key, v?.ToString() ?? "");
            }
            FirebaseAnalytics.LogEvent(name, ps);
#else
            var sb = new StringBuilder("[Analytics] ").Append(name);
            foreach (var a in args) sb.Append(' ').Append(a.key).Append('=').Append(a.value);
            Debug.Log(sb.ToString());
#endif
        }
    }
}
