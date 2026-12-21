using System;
using UnityEngine;

namespace AshfallSurvivors
{
    public enum AshfallAudioCue { Ui, Weapon, Impact, EnemyDown, Pickup, LevelUp, PlayerHit, SurgeWarning, SurgeStart, BossArrival, Victory, Defeat }

    /// <summary>Runtime audio routing with procedural placeholder cues and a generated ambient bed.
    /// Replace generated clips with commissioned/licensed assets before release.</summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        const int SampleRate = 22050;
        const string MusicPref = "ashfall_music_volume";
        const string SfxPref = "ashfall_sfx_volume";
        static AudioDirector instance;
        readonly AudioClip[] cues = new AudioClip[Enum.GetValues(typeof(AshfallAudioCue)).Length];
        AudioSource musicSource;
        AudioSource[] sfxSources;
        int nextSource;
        readonly float[] lastCue = new float[Enum.GetValues(typeof(AshfallAudioCue)).Length];
        float musicVolume = 0.45f;
        float sfxVolume = 0.72f;

        public static AudioDirector Ensure()
        {
            if (instance != null) return instance;
            GameObject host = new GameObject("Ashfall Audio Director");
            return host.AddComponent<AudioDirector>();
        }

        public float MusicVolume => musicVolume;
        public float SfxVolume => sfxVolume;

        void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            DontDestroyOnLoad(gameObject);
            musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicPref, musicVolume));
            sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxPref, sfxVolume));
            BuildSources();
            BuildCues();
            BuildAmbientBed();
        }

        void BuildSources()
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false; musicSource.loop = true; musicSource.spatialBlend = 0f;
            musicSource.volume = musicVolume;
            sfxSources = new AudioSource[10];
            for (int i = 0; i < sfxSources.Length; i++)
            {
                sfxSources[i] = gameObject.AddComponent<AudioSource>();
                sfxSources[i].playOnAwake = false; sfxSources[i].loop = false; sfxSources[i].spatialBlend = 0f;
                sfxSources[i].volume = sfxVolume;
            }
        }

        void BuildCues()
        {
            foreach (AshfallAudioCue cue in Enum.GetValues(typeof(AshfallAudioCue)))
                cues[(int)cue] = CreateCue(cue);
        }

        void BuildAmbientBed()
        {
            const int seconds = 16;
            int count = SampleRate * seconds;
            float[] samples = new float[count * 2];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float fade = Mathf.Min(1f, Mathf.Min(t / 1.4f, (seconds - t) / 1.4f));
                float swell = 0.72f + 0.28f * Mathf.Sin(t * 0.19f);
                float left = Mathf.Sin(t * Mathf.PI * 2f * 55f) * 0.12f
                           + Mathf.Sin(t * Mathf.PI * 2f * 82.41f + 0.2f) * 0.045f
                           + Mathf.Sin(t * Mathf.PI * 2f * 110f + Mathf.Sin(t * 0.33f) * 0.1f) * 0.035f;
                float right = Mathf.Sin(t * Mathf.PI * 2f * 55f + 0.08f) * 0.12f
                            + Mathf.Sin(t * Mathf.PI * 2f * 73.42f + 0.35f) * 0.045f
                            + Mathf.Sin(t * Mathf.PI * 2f * 110f + Mathf.Sin(t * 0.29f) * 0.1f) * 0.035f;
                float air = (Mathf.Sin(t * 0.71f) * Mathf.Sin(t * 0.17f) + Mathf.Sin(t * 0.39f)) * 0.012f;
                float beat = t % 2f;
                float drum = Mathf.Sin(2f * Mathf.PI * (48f * beat + 1.4f * (1f - Mathf.Exp(-30f * beat)))) * Mathf.Exp(-5f * beat) * .12f;
                float note = t < 4 ? 220 : t < 8 ? 261.63f : t < 12 ? 196f : 164.81f;
                float chime = Mathf.Sin(6.283185f * note * beat) * Mathf.Exp(-2.4f * beat) * Mathf.Min(1,beat*65) * .046f;
                samples[i * 2] = (left + air + drum + chime) * fade * swell;
                samples[i * 2 + 1] = (right - air + drum + chime*.67f) * fade * swell;
            }
            AudioClip bed = AudioClip.Create("Ashfall — procedural ambient placeholder", count, 2, SampleRate, false);
            bed.SetData(samples, 0);
            musicSource.clip = bed;
            musicSource.volume = musicVolume;
            musicSource.Play();
        }

        static AudioClip CreateCue(AshfallAudioCue cue)
        {
            float duration = cue == AshfallAudioCue.BossArrival ? 1.8f : (cue == AshfallAudioCue.SurgeStart || cue == AshfallAudioCue.Victory || cue == AshfallAudioCue.Defeat ? 1.15f : 0.24f);
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float root = cue switch
            {
                AshfallAudioCue.Ui => 660f,
                AshfallAudioCue.Weapon => 420f,
                AshfallAudioCue.Impact => 130f,
                AshfallAudioCue.EnemyDown => 95f,
                AshfallAudioCue.Pickup => 520f,
                AshfallAudioCue.LevelUp => 440f,
                AshfallAudioCue.PlayerHit => 78f,
                AshfallAudioCue.SurgeWarning => 110f,
                AshfallAudioCue.SurgeStart => 82f,
                AshfallAudioCue.BossArrival => 48f,
                AshfallAudioCue.Victory => 392f,
                _ => 70f
            };
            uint seed = (uint)((int)cue + 1) * 747796405u + 2891336453u;
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float normalized = t / duration;
                float envelope = Mathf.Pow(Mathf.Clamp01(1f - normalized), cue == AshfallAudioCue.BossArrival || cue == AshfallAudioCue.SurgeStart ? 0.55f : 1.6f);
                float frequency = root;
                if (cue == AshfallAudioCue.Pickup || cue == AshfallAudioCue.LevelUp || cue == AshfallAudioCue.Victory)
                    frequency *= 1f + 0.55f * normalized;
                if (cue == AshfallAudioCue.PlayerHit || cue == AshfallAudioCue.Impact || cue == AshfallAudioCue.EnemyDown || cue == AshfallAudioCue.BossArrival)
                    frequency *= 1f - 0.62f * normalized;
                phase += Mathf.PI * 2f * frequency / SampleRate;
                seed = seed * 1664525u + 1013904223u;
                float noise = ((seed >> 8) / 8388607.5f - 1f);
                float tone = Mathf.Sin(phase);
                float body = (cue == AshfallAudioCue.Impact || cue == AshfallAudioCue.PlayerHit || cue == AshfallAudioCue.BossArrival || cue == AshfallAudioCue.SurgeStart)
                    ? tone * 0.62f + noise * 0.24f : tone * 0.75f + Mathf.Sin(phase * 2.01f) * 0.12f;
                data[i] = body * envelope * (cue == AshfallAudioCue.BossArrival || cue == AshfallAudioCue.SurgeStart ? 0.48f : 0.28f);
            }
            AudioClip clip = AudioClip.Create("Ashfall SFX — " + cue + " (procedural placeholder)", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public void Play(AshfallAudioCue cue, float pitch = 1f)
        {
            if (sfxSources == null || cues[(int)cue] == null || sfxVolume <= 0.001f) return;
            int index = (int)cue;
            float time = Time.unscaledTime;
            if(time < lastCue[index]) return;
            lastCue[index] = time + (cue == AshfallAudioCue.Impact ? .07f : .035f);
            // Reserve two channels for cues that must cut through a crowd.
            int channel = cue == AshfallAudioCue.BossArrival || cue == AshfallAudioCue.Victory || cue == AshfallAudioCue.Defeat ? 9 :
                cue == AshfallAudioCue.SurgeWarning || cue == AshfallAudioCue.SurgeStart || cue == AshfallAudioCue.LevelUp ? 8 : nextSource++ % 8;
            AudioSource source = sfxSources[channel];
            source.Stop(); source.clip = cues[(int)cue]; source.pitch = Mathf.Clamp(pitch, 0.65f, 1.5f); source.volume = sfxVolume; source.Play();
        }

        public void SetMusicVolume(float value)
        {
            musicVolume = Mathf.Clamp01(value);
            if (musicSource != null) musicSource.volume = musicVolume;
            PlayerPrefs.SetFloat(MusicPref, musicVolume); PlayerPrefs.Save();
        }

        public void SetSfxVolume(float value)
        {
            sfxVolume = Mathf.Clamp01(value);
            if (sfxSources != null) foreach (AudioSource source in sfxSources) source.volume = sfxVolume;
            PlayerPrefs.SetFloat(SfxPref, sfxVolume); PlayerPrefs.Save();
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}
