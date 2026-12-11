using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>Persistent audio hub: ambience, music with fades, pooled one-shots and the instability rumble.</summary>
    public class AudioManager : MonoBehaviour
    {
        const int SfxVoices = 8;
        const float MusicBaseVolume = 0.55f;
        const float AmbienceBaseVolume = 0.5f;
        const float RumbleBaseVolume = 0.8f;
        const float MusicFadeSpeed = 1.2f;

        static AudioManager instance;

        public static AudioManager Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("AudioManager");
                    instance = go.AddComponent<AudioManager>();
                }
                return instance;
            }
        }

        AudioSource ambience;
        AudioSource music;
        AudioSource rumble;
        AudioSource[] voices;
        int nextVoice;
        AudioClip pendingMusic;
        bool musicSwitchPending;
        float rumbleLevel;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            var _ = Instance;
        }

        void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);

            ambience = CreateSource("Ambience", true);
            music = CreateSource("Music", true);
            rumble = CreateSource("Rumble", true);
            voices = new AudioSource[SfxVoices];
            for (int i = 0; i < SfxVoices; i++) voices[i] = CreateSource("Sfx" + i, false);

            var lib = AudioLibrary.Instance;
            if (lib != null)
            {
                rumble.clip = lib.rumble;
                rumble.volume = 0f;
                if (rumble.clip != null) rumble.Play();
            }
            GameSettings.Changed += ApplyVolumes;
            ApplyVolumes();
        }

        void OnDestroy()
        {
            if (instance == this) GameSettings.Changed -= ApplyVolumes;
        }

        AudioSource CreateSource(string sourceName, bool loop)
        {
            var go = new GameObject(sourceName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;
            return src;
        }

        void ApplyVolumes()
        {
            if (ambience != null) ambience.volume = GameSettings.MasterVolume * GameSettings.SfxVolume * AmbienceBaseVolume;
        }

        void Update()
        {
            // Music: fade the old track out, swap the clip, fade the new one in.
            float musicTarget = GameSettings.MasterVolume * GameSettings.MusicVolume * MusicBaseVolume;
            if (musicSwitchPending)
            {
                music.volume = Mathf.MoveTowards(music.volume, 0f, MusicFadeSpeed * Time.unscaledDeltaTime);
                if (music.volume <= 0.001f)
                {
                    music.clip = pendingMusic;
                    if (pendingMusic != null) music.Play(); else music.Stop();
                    musicSwitchPending = false;
                }
            }
            else
            {
                music.volume = Mathf.MoveTowards(music.volume, musicTarget, MusicFadeSpeed * Time.unscaledDeltaTime);
            }

            // Environmental instability: any sink that is over-pressured makes the whole ruin groan.
            float rumbleTarget = FlowSink.OverCount > 0 ? 1f : 0f;
            rumbleLevel = Mathf.MoveTowards(rumbleLevel, rumbleTarget, 1.5f * Time.unscaledDeltaTime);
            rumble.volume = rumbleLevel * RumbleBaseVolume * GameSettings.MasterVolume * GameSettings.SfxVolume;
        }

        public void PlayAmbience(AudioClip clip)
        {
            if (clip == null) { ambience.Stop(); ambience.clip = null; return; }
            if (ambience.clip == clip && ambience.isPlaying) return;
            ambience.clip = clip;
            ambience.Play();
            ApplyVolumes();
        }

        public void PlayMusic(AudioClip clip)
        {
            if (clip == music.clip && !musicSwitchPending) return;
            pendingMusic = clip;
            musicSwitchPending = true;
        }

        public void PlayOneShot(AudioClip clip, float volume = 1f, float pitchJitter = 0.05f)
        {
            if (clip == null) return;
            var voice = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            voice.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            voice.volume = Mathf.Clamp01(volume) * GameSettings.MasterVolume * GameSettings.SfxVolume;
            voice.clip = clip;
            voice.Play();
        }

        /// <summary>Safe convenience wrapper; does nothing when the library or clip is missing.</summary>
        public static void Play(Sfx sfx, float volume = 1f, float pitchJitter = 0.05f)
        {
            var lib = AudioLibrary.Instance;
            if (lib == null) return;
            Instance.PlayOneShot(lib.Get(sfx), volume, pitchJitter);
        }
    }
}
