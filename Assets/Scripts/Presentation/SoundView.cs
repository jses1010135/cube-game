using System;
using CubeRhythm.Application;
using CubeRhythm.Contracts;
using UnityEngine;

namespace CubeRhythm.Presentation
{
    /// <summary>
    /// C-26、FR-14、DEC-73。收到 SoundCue 就播對應的音效，不影響規則。
    /// 音檔在 Resources/Audio，檔名與 SoundCue 相同。執行時建立，不必重建場景。
    /// </summary>
    public sealed class SoundView : MonoBehaviour
    {
        public const string PrefsKey = "cube_rhythm_sound";
        private const string ResourceFolder = "Audio/";

        private readonly AudioClip[] _clips = new AudioClip[Enum.GetValues(typeof(SoundCue)).Length];
        private GameSessionController _session;
        private AudioSource _source;

        public static bool IsOn
        {
            get => PlayerPrefs.GetInt(PrefsKey, 1) != 0;
            set
            {
                PlayerPrefs.SetInt(PrefsKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static string ButtonLabel()
        {
            return IsOn ? "音效：開" : "音效：關";
        }

        public static AudioClip Load(SoundCue cue)
        {
            return Resources.Load<AudioClip>(ResourceFolder + cue);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateAfterSceneLoad()
        {
            var session = FindAnyObjectByType<GameSessionController>();
            if (session != null)
            {
                session.gameObject.AddComponent<SoundView>();
            }
        }

        private void Awake()
        {
            _session = GetComponent<GameSessionController>();
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            for (int i = 0; i < _clips.Length; i++)
            {
                _clips[i] = Load((SoundCue)i);
            }
        }

        private void OnEnable()
        {
            _session.SoundCued += Play;
        }

        private void OnDisable()
        {
            _session.SoundCued -= Play;
        }

        private void Play(SoundCue cue)
        {
            AudioClip clip = _clips[(int)cue];
            if (IsOn && clip != null)
            {
                _source.PlayOneShot(clip);
            }
        }
    }
}
