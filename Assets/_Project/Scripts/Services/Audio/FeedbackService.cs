using System;
using UnityEngine;
using Sudoku.Game;

namespace Sudoku.Services
{
    /// <summary>효과음 + 햅틱. 효과음은 Resources/Audio/sfx_{이름 소문자} 클립을 자동 로드(없으면 무시).</summary>
    public sealed class FeedbackService : MonoBehaviour, IFeedbackService
    {
        AudioSource _src; AudioClip[] _clips; bool _sfx = true, _haptic = true;

#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidJavaObject _vibrator;     // AndroidManifest에 VIBRATE 권한 필요
#endif

        void Awake()
        {
            _src = gameObject.AddComponent<AudioSource>(); _src.playOnAwake = false;
            var names = Enum.GetNames(typeof(Sfx)); _clips = new AudioClip[names.Length];
            for (int i = 0; i < names.Length; i++) _clips[i] = Resources.Load<AudioClip>("Audio/sfx_" + names[i].ToLowerInvariant());
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var act = unity.GetStatic<AndroidJavaObject>("currentActivity"))
                    _vibrator = act.Call<AndroidJavaObject>("getSystemService", "vibrator");
            }
            catch (Exception e) { Debug.LogWarning("[Haptic] " + e.Message); }
#endif
        }

        public void ApplySettings(SettingsData s) { _sfx = s.sfx; _haptic = s.haptic; }

        public void Play(Sfx sfx)
        {
            if (!_sfx) return;
            var c = _clips[(int)sfx]; if (c != null) _src.PlayOneShot(c);
        }

        public void Vibrate(int ms)
        {
            if (!_haptic) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try { _vibrator?.Call("vibrate", (long)ms); } catch { }
#endif
        }
    }
}
