// Scripting Define Symbols에 SUDOKU_GPGS 추가 + Google Play Games 플러그인 임포트 후 활성화.
// 플러그인에 asmdef가 있으면 Sudoku.Services.asmdef의 references에 해당 어셈블리를 추가해야 한다.
#if SUDOKU_GPGS
using System;
using System.Text;
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using GooglePlayGames.BasicApi.SavedGame;
using UnityEngine;
using Sudoku.Game;

namespace Sudoku.Services
{
    public sealed class GpgsService : IGameServices
    {
        public bool IsSignedIn => PlayGamesPlatform.Instance.IsAuthenticated();
        public string UserName => IsSignedIn ? PlayGamesPlatform.Instance.GetUserDisplayName() : "";
        public event Action SignInChanged;

        public void Init()
        {
            PlayGamesPlatform.Activate();
            PlayGamesPlatform.Instance.Authenticate(OnAuth);              // 자동 로그인 (실패해도 게스트로 진행)
        }

        void OnAuth(SignInStatus s) => SignInChanged?.Invoke();

        public void SignIn(Action<bool> done) =>
            PlayGamesPlatform.Instance.ManuallyAuthenticate(s => { OnAuth(s); done?.Invoke(s == SignInStatus.Success); });

        static string Ach(string key) => GpgsIds.Achievements.TryGetValue(key, out var id) ? id : null;
        static string Lb(string key) => GpgsIds.Leaderboards.TryGetValue(key, out var id) ? id : null;

        public void Unlock(string key) { var id = Ach(key); if (id != null) Social.ReportProgress(id, 100.0, _ => { }); }
        public void Increment(string key, int steps) { var id = Ach(key); if (id != null) PlayGamesPlatform.Instance.IncrementAchievement(id, steps, _ => { }); }
        public void SubmitScore(string key, long score) { var id = Lb(key); if (id != null) Social.ReportScore(score, id, _ => { }); }
        public void ShowAchievements() => Social.ShowAchievementsUI();
        public void ShowLeaderboard(string key) { var id = Lb(key); if (id != null) PlayGamesPlatform.Instance.ShowLeaderboardUI(id); }

        // ───────── Saved Games (충돌은 CloudMerge로 직접 병합) ─────────
        ISavedGameClient Client => PlayGamesPlatform.Instance.SavedGame;

        void Open(Action<ISavedGameMetadata> opened)
        {
            if (!IsSignedIn) { opened(null); return; }
            Client.OpenWithManualConflictResolution(GpgsIds.CloudFile, DataSource.ReadCacheOrNetwork, true,
                (resolver, original, originalData, unmerged, unmergedData) =>
                {
                    byte[] merged = originalData;
                    try
                    {
                        var a = JsonUtility.FromJson<UserProgressData>(Encoding.UTF8.GetString(originalData));
                        var b = JsonUtility.FromJson<UserProgressData>(Encoding.UTF8.GetString(unmergedData));
                        merged = Encoding.UTF8.GetBytes(JsonUtility.ToJson(CloudMerge.Merge(a, b)));
                    }
                    catch (Exception e) { Debug.LogWarning("[GPGS] 충돌 병합 실패: " + e.Message); }
                    resolver.ResolveConflict(original, new SavedGameMetadataUpdate.Builder().Build(), merged);
                },
                (status, meta) => opened(status == SavedGameRequestStatus.Success ? meta : null));
        }

        public void LoadCloud(Action<string> json) => Open(meta =>
        {
            if (meta == null) { json(null); return; }
            Client.ReadBinaryData(meta, (st, data) =>
                json(st == SavedGameRequestStatus.Success && data != null && data.Length > 0 ? Encoding.UTF8.GetString(data) : null));
        });

        public void SaveCloud(string json, string description, TimeSpan played, Action<bool> done) => Open(meta =>
        {
            if (meta == null) { done?.Invoke(false); return; }
            var update = new SavedGameMetadataUpdate.Builder().WithUpdatedDescription(description).WithUpdatedPlayedTime(played).Build();
            Client.CommitUpdate(meta, update, Encoding.UTF8.GetBytes(json), (st, _) => done?.Invoke(st == SavedGameRequestStatus.Success));
        });
    }
}
#endif
