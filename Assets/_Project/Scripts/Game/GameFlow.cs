using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using Sudoku.Core;

namespace Sudoku.Game
{
    public enum FlowState { Boot, Lobby, Playing, Paused, GameOver, Result }
    public enum HintOutcome { Applied, Previewed, NoHint, AdNotReady, AdCancelled }
    public enum AutoNotesOutcome { Applied, AlreadyUsed, AdNotReady, AdCancelled }

    public sealed class ResultInfo
    {
        public bool Victory;
        public GameResult Result;
        public int Stars, ExpGained;
        public LevelInfo Before, After;
        public bool TierUp => After.Tier > Before.Tier;
        public bool LevelUp => After.Level > Before.Level;
        public bool Doubled;
        public System.Collections.Generic.List<string> NewThemes = new System.Collections.Generic.List<string>();   // 이번 판으로 해금된 테마
    }

    /// <summary>화면/상태 전환 + 한 판의 생명주기(저장, 결과 계산, 광고 연동). Bootstrap이 AddComponent 한다.</summary>
    public sealed class GameFlow : MonoBehaviour
    {
        GameContext _ctx;
        float _dirtyTimer; bool _dirty; float _lastCloudSave = -999f;

        public FlowState State { get; private set; } = FlowState.Boot;
        public GameSession Session { get; private set; }
        public ResultInfo LastResult { get; private set; }

        public event Action<FlowState> StateChanged;
        public event Action<GameSession> SessionStarted;
        public event Action<ResultInfo> ResultReady;
        public event Action<bool> Loading;                    // true = 퍼즐 생성 중 (Blocker 표시)

        public void Init(GameContext ctx)
        {
            _ctx = ctx; ctx.Flow = this;
            ctx.Games.SignInChanged += OnSignInChanged;
            SetState(FlowState.Lobby);
            ctx.Pool.WarmupAll();
        }

        public bool HasSnapshot => _ctx.Save.Exists(GameContext.SnapshotFile);
        public bool IsDailyCleared => _ctx.Progress.dailyClearedDates.Contains(DailyChallenge.TodayKey(DateTime.UtcNow));

        // ───────── 시작 ─────────
        public async void StartNewGame(Difficulty d)
        {
            Loading?.Invoke(true);
            try
            {
                var p = await _ctx.Pool.TakeAsync(d);
                _ctx.Progress.stats[(int)d].played++;
                Begin(new GameSession(p, "normal", _ctx.Balance, FreeHints()), "normal");
            }
            catch (Exception e) { Debug.LogException(e); }
            finally { Loading?.Invoke(false); }
        }

        public async void StartDaily()
        {
            if (IsDailyCleared) return;
            var date = DailyChallenge.TodayDate(DateTime.UtcNow);
            Loading?.Invoke(true);
            try
            {
                var p = await System.Threading.Tasks.Task.Run(() => DailyChallenge.Generate(date));
                Begin(new GameSession(p, DailyChallenge.ModeFor(date), _ctx.Balance, FreeHints()), "daily");
            }
            catch (Exception e) { Debug.LogException(e); }
            finally { Loading?.Invoke(false); }
        }

        public bool Resume()
        {
            var snap = _ctx.Save.Load<GameSnapshot>(GameContext.SnapshotFile);
            if (string.IsNullOrEmpty(snap.puzzle) || snap.generatorVersion <= 0) { _ctx.Save.Delete(GameContext.SnapshotFile); return false; }
            try
            {
                if (DailyChallenge.IsDailyMode(snap.mode) && snap.mode != DailyChallenge.ModeFor(DailyChallenge.TodayDate(DateTime.UtcNow)))
                { _ctx.Save.Delete(GameContext.SnapshotFile); return false; }     // 지난 날짜의 오늘의 도전은 이어하기 불가
                Begin(GameSession.FromSnapshot(snap, _ctx.Balance), snap.mode, resumed: true);
                return true;
            }
            catch (Exception e) { Debug.LogException(e); _ctx.Save.Delete(GameContext.SnapshotFile); return false; }   // 복원 실패 → 크래시 루프 방지
        }

        int FreeHints() => _ctx.Balance.FreeHintsPerGame +
            (ExpCalculator.FromTotal(_ctx.Progress.totalExp).Tier >= Tier.Platinum ? _ctx.Balance.PlatinumBonusHints : 0);

        void Begin(GameSession s, string mode, bool resumed = false)
        {
            DetachSession();
            Session = s;
            var st = _ctx.Settings;
            s.AutoRemoveNotes = st.autoRemoveNotes;
            if (!st.mistakeLimit) s.MaxMistakes = 0;
            s.CellChanged += _ => _dirty = true;
            s.StateChanged += OnSessionState;
            s.UnitCompleted += _ => _ctx.Feedback.Play(Sfx.UnitDone);
            s.MistakeMade += _ => { _ctx.Feedback.Play(Sfx.Wrong); _ctx.Feedback.Vibrate(40); };
            SaveSnapshot(); SaveProgress();
            _ctx.Analytics.Log("game_start", ("difficulty", s.Difficulty.ToString()), ("mode", mode), ("resumed", resumed));
            SetState(FlowState.Playing);
            if (s.State == SessionState.GameOver) SetState(FlowState.GameOver);     // 하트 소진 상태로 저장된 판
            else if (resumed) s.Pause();                                            // 이어하기는 일시정지 상태로 시작(보드 가림)
            SessionStarted?.Invoke(s);
        }

        void DetachSession() { if (Session != null) Session.StateChanged -= OnSessionState; }

        // ───────── 매 프레임 / 앱 생명주기 ─────────
        void Update()
        {
            if (Session == null) return;
            Session.Tick(Time.unscaledDeltaTime);
            if (_dirty && (_dirtyTimer += Time.unscaledDeltaTime) >= 0.5f) { _dirty = false; _dirtyTimer = 0; SaveSnapshot(); }   // 0.5s 디바운스
        }

        void OnApplicationPause(bool paused)
        {
            if (_ctx == null || !paused) return;
            if (Session != null && Session.State == SessionState.AutoCompleting) FinishAutoCompleteInstantly();
            if (Session != null && Session.State == SessionState.Playing) { Session.Pause(); }
            SaveSnapshot(); SaveProgress();
        }

        void OnApplicationQuit() { if (_ctx != null) { SaveSnapshot(); SaveProgress(); } }

        void SaveSnapshot()
        {
            if (Session == null || State == FlowState.Result || Session.State == SessionState.Completed) return;   // 결과 확정 후 스냅샷 부활 방지
            _ctx.Save.Save(GameContext.SnapshotFile, Session.ToSnapshot());
        }

        public void SaveProgress() { _ctx.Progress.Touch(); _ctx.Save.Save(GameContext.ProgressFile, _ctx.Progress); }

        // ───────── 세션 상태 ─────────
        void OnSessionState(SessionState s)
        {
            switch (s)
            {
                case SessionState.Paused: SetState(FlowState.Paused); SaveSnapshot(); break;
                case SessionState.Playing: SetState(FlowState.Playing); break;
                case SessionState.GameOver: SetState(FlowState.GameOver); SaveSnapshot(); break;
                case SessionState.Completed: CompleteGame(); break;
            }
        }

        public void PauseGame() => Session?.Pause();
        public void ResumeGame() => Session?.Resume();

        // ───────── 힌트 (1단계: 위치·기법 안내 → 2단계: 정답 입력) ─────────
        public void RequestHint(int selected, Action<HintOutcome> done)
        {
            var s = Session;
            if (s == null || s.State != SessionState.Playing) { done(HintOutcome.NoHint); return; }

            // 2단계: 이미 안내 중이면 같은 버튼으로 정답 공개 (추가 소모 없음)
            if (s.PendingHint.HasValue)
            {
                s.RevealPendingHint(); _ctx.Feedback.Play(Sfx.Hint);
                _ctx.Analytics.Log("hint_reveal");
                done(HintOutcome.Applied); return;
            }

            var hint = s.FindHint(selected);
            if (!hint.HasValue) { done(HintOutcome.NoHint); return; }
            var h = hint.Value;

            if (s.FreeHintsLeft > 0) { BeginHint(s, h, true, done); return; }

            if (_ctx.Ads.IsRewardedReady)
            {
                _ctx.Ads.ShowRewarded("hint", ok =>
                {
                    if (ok && Session == s && s.State == SessionState.Playing) BeginHint(s, h, false, done);
                    else done(HintOutcome.AdCancelled);
                });
                return;
            }
            // 광고 로드 실패 폴백: 일일 보너스 힌트 1회
            string today = DailyChallenge.TodayKey(DateTime.UtcNow);
            if (_ctx.Progress.bonusHintDate != today) { _ctx.Progress.bonusHintDate = today; SaveProgress(); BeginHint(s, h, false, done); }
            else done(HintOutcome.AdNotReady);
        }

        void BeginHint(GameSession s, Hint h, bool free, Action<HintOutcome> done)
        {
            bool twoStep = _ctx.Settings.twoStepHint;
            if (twoStep) s.StartHint(h, free); else s.ApplyHint(h, free);
            _ctx.Feedback.Play(Sfx.Hint);
            _ctx.Analytics.Log("hint_used", ("source", free ? "free" : "ad_or_bonus"), ("technique", h.Technique.ToString()), ("two_step", twoStep));
            done(twoStep ? HintOutcome.Previewed : HintOutcome.Applied);
        }

        // ───────── 자동 메모 (판당 1회, 보상형 광고) ─────────
        public void RequestAutoNotes(Action<AutoNotesOutcome> done)
        {
            var s = Session;
            if (s == null || s.State != SessionState.Playing) { done(AutoNotesOutcome.AdCancelled); return; }
            if (s.AutoNotesUsed) { done(AutoNotesOutcome.AlreadyUsed); return; }
            if (!_ctx.Ads.IsRewardedReady) { done(AutoNotesOutcome.AdNotReady); return; }
            _ctx.Ads.ShowRewarded("auto_notes", ok =>
            {
                if (ok && Session == s && s.FillAutoNotes()) { _ctx.Analytics.Log("auto_notes"); done(AutoNotesOutcome.Applied); }
                else done(AutoNotesOutcome.AdCancelled);
            });
        }

        // ───────── 부활 ─────────
        public void TryRevive(Action<bool> done)
        {
            var s = Session;
            if (s == null || s.State != SessionState.GameOver || s.ReviveUsed) { done(false); return; }
            _ctx.Ads.ShowRewarded("revive", ok => { done(ok && Session == s && s.TryRevive()); });
        }

        /// <summary>부활을 거절/불가 → 패배 결과 확정.</summary>
        public void DeclineRevive() { if (Session != null && Session.State == SessionState.GameOver) FinishDefeat(); }

        // ───────── 자동 완성 ─────────
        public void StartAutoComplete()
        {
            if (Session == null || !Session.CanAutoComplete) return;
            Session.BeginAutoComplete();
            StartCoroutine(AutoFillRoutine(Session));
        }

        IEnumerator AutoFillRoutine(GameSession s)
        {
            var wait = new WaitForSecondsRealtime(_ctx.Balance.AutoFillStepMs / 1000f);
            foreach (int i in AutoCompleteService.Plan(s.Board))
            {
                if (Session != s || s.State != SessionState.AutoCompleting) yield break;
                s.AutoFillStep(i); _ctx.Feedback.Play(Sfx.Place);
                yield return wait;
            }
        }

        void FinishAutoCompleteInstantly()
        {
            StopAllCoroutines();
            foreach (int i in AutoCompleteService.Plan(Session.Board)) Session.AutoFillStep(i);
        }

        // ───────── 결과 ─────────
        void CompleteGame()
        {
            var p = _ctx.Progress; var res = Session.BuildResult();
            var before = ExpCalculator.FromTotal(p.totalExp);
            UpdateStreak();
            int exp = ExpCalculator.Calc(res, _ctx.Balance, p.streakDays);
            p.totalExp += exp;
            var after = ExpCalculator.FromTotal(p.totalExp);

            var st = p.stats[(int)res.Difficulty]; int sec = (int)res.ElapsedSec;
            st.cleared++; st.totalTimeSec += sec; if (res.Mistakes == 0) st.noMistakeClears++;
            if (st.bestTimeSec == 0 || sec < st.bestTimeSec) st.bestTimeSec = sec;
            if (res.Daily) { string key = DailyChallenge.TodayKey(DateTime.UtcNow); if (!p.dailyClearedDates.Contains(key)) p.dailyClearedDates.Add(key); }

            var info = new ResultInfo { Victory = true, Result = res, Stars = ExpCalculator.Stars(res), ExpGained = exp, Before = before, After = after };
            info.NewThemes = ThemeRules.UnlockByLevel(p, after.Level);
            UnlockAchievements(res, info);
            FinalizeResult(info);
            _ctx.Feedback.Play(info.LevelUp ? Sfx.LevelUp : Sfx.Complete);
            _ctx.Analytics.Log("game_complete", ("difficulty", res.Difficulty.ToString()), ("time", sec), ("mistakes", res.Mistakes),
                ("hints", res.HintsUsed), ("exp", exp), ("auto_complete", res.AutoCompleted));
        }

        void FinishDefeat()
        {
            var res = Session.BuildResult(); var lv = ExpCalculator.FromTotal(_ctx.Progress.totalExp);
            _ctx.Analytics.Log("game_over", ("difficulty", res.Difficulty.ToString()), ("filled_cells", Geo.Cells - Session.Board.EmptyCount));
            FinalizeResult(new ResultInfo { Victory = false, Result = res, Before = lv, After = lv });
        }

        void FinalizeResult(ResultInfo info)
        {
            LastResult = info;
            _ctx.Save.Delete(GameContext.SnapshotFile);
            SaveProgress();
            if (info.Victory) { SubmitScore(); SyncCloud(false); }
            _ctx.Ads.NotifyGameFinished();
            SetState(FlowState.Result);
            ResultReady?.Invoke(info);
        }

        /// <summary>결과 화면에서 EXP 2배 (보상형 광고).</summary>
        public void ClaimDoubleExp(Action<bool> done)
        {
            var r = LastResult;
            if (r == null || !r.Victory || r.Doubled) { done(false); return; }
            _ctx.Ads.ShowRewarded("exp_double", ok =>
            {
                if (!ok || r.Doubled) { done(false); return; }
                r.Doubled = true; _ctx.Progress.totalExp += r.ExpGained; r.ExpGained *= 2;
                r.After = ExpCalculator.FromTotal(_ctx.Progress.totalExp);
                r.NewThemes.AddRange(ThemeRules.UnlockByLevel(_ctx.Progress, r.After.Level));
                SaveProgress(); SubmitScore(); done(true);
            });
        }

        /// <summary>결과 화면을 떠날 때(새 게임/메인) 전면 광고 정책 확인 후 next 실행.</summary>
        public void LeaveResult(Action next)
        {
            if (!_ctx.Ads.TryShowInterstitial("result_exit", next)) next();
        }

        public void ExitToLobby()
        {
            if (Session != null && (Session.State == SessionState.Playing || Session.State == SessionState.Paused)) { SaveSnapshot(); }
            DetachSession(); Session = null;
            SetState(FlowState.Lobby);
        }

        /// <summary>진행 중 판을 포기(스냅샷 삭제).</summary>
        public void AbandonGame()
        {
            _ctx.Save.Delete(GameContext.SnapshotFile);
            DetachSession(); Session = null; SetState(FlowState.Lobby);
        }

        // ───────── 달력 보상 / 테마 / 튜토리얼 ─────────
        public bool ClaimMonthlyReward(int year, int month)
        {
            if (!DailyCalendar.Claim(_ctx.Progress, year, month)) return false;
            var after = ExpCalculator.FromTotal(_ctx.Progress.totalExp);
            ThemeRules.UnlockByLevel(_ctx.Progress, after.Level);
            SaveProgress(); SubmitScore();
            _ctx.Analytics.Log("monthly_reward", ("month", DailyCalendar.MonthKey(year, month)));
            return true;
        }

        public void EquipTheme(string id)
        {
            if (!ThemeRules.IsUnlocked(_ctx.Progress, id)) return;
            _ctx.Progress.equippedTheme = id; SaveProgress();
        }

        public void CompleteTutorial() { _ctx.Progress.tutorialDone = true; SaveProgress(); _ctx.Analytics.Log("tutorial_done"); }

        // ───────── 스트릭 / 업적 / 클라우드 ─────────
        void UpdateStreak()
        {
            var p = _ctx.Progress; string today = DailyChallenge.TodayKey(DateTime.UtcNow);
            if (p.lastPlayDate == today) return;
            DateTime last, now = DailyChallenge.TodayDate(DateTime.UtcNow);
            bool consecutive = DateTime.TryParseExact(p.lastPlayDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out last) && (now - last).Days == 1;
            p.streakDays = consecutive ? p.streakDays + 1 : 1; p.lastPlayDate = today;
            if (p.streakDays == 7 || p.streakDays == 30) Increment(Ach.Streak, 1);
        }

        void UnlockAchievements(GameResult r, ResultInfo info)
        {
            var p = _ctx.Progress;
            if (p.TotalCleared == 1) Unlock(Ach.FirstClear);
            if (r.Mistakes == 0 && r.HintsUsed == 0) Unlock(Ach.Perfectionist);
            if (r.Difficulty == Difficulty.Normal && r.ElapsedSec <= 180) Unlock(Ach.SpeedRunner);
            if (r.Difficulty == Difficulty.Expert) Unlock(Ach.ExpertClear);
            if (info.TierUp)
            {
                if (info.After.Tier >= Tier.Silver) Unlock(Ach.TierSilver);
                if (info.After.Tier >= Tier.Gold) Unlock(Ach.TierGold);
                if (info.After.Tier >= Tier.Platinum) Unlock(Ach.TierPlatinum);
                if (info.After.Tier >= Tier.Diamond) Unlock(Ach.TierDiamond);
            }
            Increment(Ach.Lover, 1);
            if (r.Daily) Increment(Ach.DailyHero, 1);
        }

        void Unlock(string key)
        {
            var p = _ctx.Progress; if (p.unlockedAchievements.Contains(key)) return;
            p.unlockedAchievements.Add(key);
            if (_ctx.Games.IsSignedIn) _ctx.Games.Unlock(key); else p.pending.achievements.Add(key);
        }

        void Increment(string key, int steps)
        {
            if (_ctx.Games.IsSignedIn) { _ctx.Games.Increment(key, steps); return; }
            var op = _ctx.Progress.pending.increments.Find(o => o.id == key);
            if (op == null) _ctx.Progress.pending.increments.Add(new IncrementOp { id = key, steps = steps }); else op.steps += steps;
        }

        void SubmitScore()
        {
            long score = _ctx.Progress.totalExp;
            if (_ctx.Games.IsSignedIn) { _ctx.Games.SubmitScore(Lb.TotalExp, score); _ctx.Progress.pending.lastScore = -1; }
            else _ctx.Progress.pending.lastScore = score;
        }

        void OnSignInChanged()
        {
            if (!_ctx.Games.IsSignedIn) return;
            var pend = _ctx.Progress.pending;                         // 오프라인 큐 플러시 (모두 멱등)
            foreach (var a in pend.achievements) _ctx.Games.Unlock(a);
            foreach (var o in pend.increments) _ctx.Games.Increment(o.id, o.steps);
            if (pend.lastScore >= 0) _ctx.Games.SubmitScore(Lb.TotalExp, pend.lastScore);
            pend.achievements.Clear(); pend.increments.Clear(); pend.lastScore = -1;

            _ctx.Games.LoadCloud(json =>                                // 로그인 직후 1회 병합
            {
                if (!string.IsNullOrEmpty(json))
                {
                    try { _ctx.Progress = CloudMerge.Merge(_ctx.Progress, JsonUtility.FromJson<UserProgressData>(json)); }
                    catch (Exception e) { Debug.LogException(e); }
                }
                SaveProgress(); SyncCloud(true);
            });
        }

        void SyncCloud(bool force)
        {
            if (!_ctx.Games.IsSignedIn) return;
            if (!force && Time.realtimeSinceStartup - _lastCloudSave < 30f) return;     // 최소 30초 간격
            _lastCloudSave = Time.realtimeSinceStartup;
            var li = ExpCalculator.FromTotal(_ctx.Progress.totalExp);
            _ctx.Games.SaveCloud(JsonUtility.ToJson(_ctx.Progress), $"Lv.{li.Level} {li.Tier}", TimeSpan.FromSeconds(TotalPlaySeconds()), _ => { });
        }

        long TotalPlaySeconds() { long t = 0; foreach (var s in _ctx.Progress.stats) t += s.totalTimeSec; return t; }

        void SetState(FlowState s) { if (State == s) return; State = s; StateChanged?.Invoke(s); }
    }
}
