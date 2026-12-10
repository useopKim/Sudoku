using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Sudoku.Game;

namespace Sudoku.UI
{
    /// <summary>패널/팝업 전환. GameFlow.StateChanged를 구독해 화면을 자동 전환한다.</summary>
    public sealed class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [SerializeField] PanelBase[] panels;      // Lobby, Game, Stats, Settings ...
        [SerializeField] PopupBase[] popups;      // Difficulty, Pause, Revive, Result, LevelUp, Confirm ...

        readonly Dictionary<Type, PanelBase> _map = new Dictionary<Type, PanelBase>();
        readonly List<PopupBase> _popupStack = new List<PopupBase>();
        PanelBase _current;
        GameFlow _flow;

        void Awake()
        {
            Instance = this;
            foreach (var p in panels) _map[p.GetType()] = p;
            foreach (var p in popups) _map[p.GetType()] = p;
            if (GameContext.Current == null) { SceneManager.LoadScene("Boot"); return; }   // Main 씬 단독 실행 시 Boot부터
        }

        void Start()
        {
            if (GameContext.Current == null) return;
            _flow = GameContext.Current.Flow;
            _flow.StateChanged += OnFlowState;
            OnFlowState(_flow.State);
        }

        void OnDestroy() { if (_flow != null) _flow.StateChanged -= OnFlowState; if (Instance == this) Instance = null; }

        void Update()
        {
            if (!Input.GetKeyDown(KeyCode.Escape)) return;      // Android 뒤로가기
            for (int i = _popupStack.Count - 1; i >= 0; i--)
                if (_popupStack[i].IsVisible) { _popupStack[i].OnBack(); return; }
            if (_current != null && _current.OnBack()) return;
        }

        public T Get<T>() where T : PanelBase => (T)_map[typeof(T)];

        public void ShowPanel<T>() where T : PanelBase
        {
            var next = Get<T>();
            if (_current == next) return;
            _current?.Hide(); _current = next; next.Show();
        }

        public T ShowPopup<T>() where T : PopupBase
        {
            var p = Get<T>();
            if (!_popupStack.Contains(p)) _popupStack.Add(p);
            p.Show(); return p;
        }

        public void ClosePopup<T>() where T : PopupBase { var p = Get<T>(); p.Close(); _popupStack.Remove(p); }

        public void CloseAllPopups()
        {
            foreach (var p in _popupStack) p.Close();
            _popupStack.Clear();
        }

        void OnFlowState(FlowState s)
        {
            switch (s)
            {
                case FlowState.Lobby:
                    CloseAllPopups(); ShowPanel<LobbyPanel>();
                    if (!GameContext.Current.Progress.tutorialDone && _map.ContainsKey(typeof(TutorialPopup))) ShowPopup<TutorialPopup>();   // 첫 실행
                    break;
                case FlowState.Playing: CloseAllPopups(); ShowPanel<GamePanel>(); break;
                case FlowState.Paused: ShowPopup<PausePopup>(); break;
                case FlowState.GameOver: ShowPopup<RevivePopup>(); break;
                case FlowState.Result: CloseAllPopups(); ShowPopup<ResultPopup>(); break;
            }
        }
    }
}
