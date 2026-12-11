using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace HuluQiankun.Audio
{
    /// <summary>
    /// Engine-clean Daoist audio manager following audio-design / optimize-audio rules:
    /// - Logical Master / BGM / SFX buses with decibel volume controls persisted in PlayerPrefs.
    /// - Optional AudioMixer routing (falls back cleanly to linear dB gain when no mixer asset is bound).
    /// - Pooled SFX voices with ±4% pitch randomization and BGM ducking on burst/crit/resonance cues.
    /// - Lazy procedural pentatonic Daoist AudioClip fallback + Resources/Audio/ studio clip overrides.
    /// </summary>
    public sealed class HuliAudioManager : MonoBehaviour
    {
        private const string PrefMasterDb = "huli_vol_master_db";
        private const string PrefBgmDb = "huli_vol_bgm_db";
        private const string PrefSfxDb = "huli_vol_sfx_db";
        private const string PrefMuted = "huli_audio_muted";
        private const int SfxPoolSize = 8;
        private const int SampleRate = 22050;

        [Header("Optional AudioMixer Routing")]
        public AudioMixer MainMixer;
        public AudioMixerGroup BgmMixerGroup;
        public AudioMixerGroup SfxMixerGroup;

        public float MasterDb { get; private set; } = 0f;
        public float BgmDb { get; private set; } = -12f;
        public float SfxDb { get; private set; } = -3f;
        public bool IsMuted { get; private set; }

        private AudioSource _bgmSource;
        private AudioSource[] _sfxPool;
        private int _nextSfxVoice;
        private readonly Dictionary<string, AudioClip> _clipCache = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);

        private float _duckCurrentDb;
        private float _duckTargetDb;
        private float _duckHoldTimer;
        private bool _bgmStarted;

        private void Awake()
        {
            MasterDb = Mathf.Clamp(PlayerPrefs.GetFloat(PrefMasterDb, 0f), -40f, 0f);
            BgmDb = Mathf.Clamp(PlayerPrefs.GetFloat(PrefBgmDb, -12f), -40f, 0f);
            SfxDb = Mathf.Clamp(PlayerPrefs.GetFloat(PrefSfxDb, -3f), -40f, 0f);
            IsMuted = PlayerPrefs.GetInt(PrefMuted, 0) == 1;

            _bgmSource = gameObject.AddComponent<AudioSource>();
            _bgmSource.loop = true;
            _bgmSource.playOnAwake = false;
            if (BgmMixerGroup != null) _bgmSource.outputAudioMixerGroup = BgmMixerGroup;

            _sfxPool = new AudioSource[SfxPoolSize];
            for (int i = 0; i < SfxPoolSize; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                if (SfxMixerGroup != null) src.outputAudioMixerGroup = SfxMixerGroup;
                _sfxPool[i] = src;
            }

            ApplyBusVolumes();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_duckHoldTimer > 0f)
            {
                _duckHoldTimer -= dt;
                if (_duckHoldTimer <= 0f) _duckTargetDb = 0f;
            }

            if (Mathf.Abs(_duckCurrentDb - _duckTargetDb) > 0.05f)
            {
                float speed = _duckTargetDb < _duckCurrentDb ? 24f : 6f;
                _duckCurrentDb = Mathf.Lerp(_duckCurrentDb, _duckTargetDb, 1f - Mathf.Exp(-speed * dt));
                ApplyBusVolumes();
            }
        }

        public void EnsureBgmStarted()
        {
            if (_bgmStarted || _bgmSource == null) return;
            _bgmStarted = true;
            var clip = GetOrBuildClip("bgm_loop");
            if (clip != null)
            {
                _bgmSource.clip = clip;
                _bgmSource.Play();
                ApplyBusVolumes();
            }
        }

        public void SetBusVolumeDb(string bus, float db)
        {
            db = Mathf.Clamp(db, -40f, 0f);
            switch (bus)
            {
                case "master":
                    MasterDb = db;
                    PlayerPrefs.SetFloat(PrefMasterDb, db);
                    break;
                case "bgm":
                    BgmDb = db;
                    PlayerPrefs.SetFloat(PrefBgmDb, db);
                    break;
                case "sfx":
                    SfxDb = db;
                    PlayerPrefs.SetFloat(PrefSfxDb, db);
                    break;
            }
            ApplyBusVolumes();
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            PlayerPrefs.SetInt(PrefMuted, IsMuted ? 1 : 0);
            ApplyBusVolumes();
        }

        public void CycleVolumePreset()
        {
            if (IsMuted)
            {
                IsMuted = false;
                MasterDb = 0f;
            }
            else if (MasterDb > -3f)
            {
                MasterDb = -8f;
            }
            else if (MasterDb > -12f)
            {
                MasterDb = -16f;
            }
            else
            {
                IsMuted = true;
            }
            PlayerPrefs.SetInt(PrefMuted, IsMuted ? 1 : 0);
            PlayerPrefs.SetFloat(PrefMasterDb, MasterDb);
            ApplyBusVolumes();
        }

        public string GetStatusLabel()
        {
            if (IsMuted) return "🔇静音";
            if (MasterDb > -3f) return "🔊高(0dB)";
            if (MasterDb > -12f) return "🔉中(-8dB)";
            return "🔈低(-16dB)";
        }

        public void TriggerDucking(float duckDb = -6f, float holdSec = 0.45f)
        {
            _duckTargetDb = Mathf.Min(_duckTargetDb, Mathf.Clamp(duckDb, -18f, 0f));
            _duckHoldTimer = Mathf.Max(_duckHoldTimer, holdSec);
        }

        public void PlaySfx(string key, float volumeScale = 1f, bool duckBgm = false)
        {
            if (IsMuted || string.IsNullOrEmpty(key) || _sfxPool == null || _sfxPool.Length == 0) return;
            EnsureBgmStarted();
            var clip = GetOrBuildClip(key);
            if (clip == null) return;

            var src = _sfxPool[_nextSfxVoice];
            _nextSfxVoice = (_nextSfxVoice + 1) % _sfxPool.Length;
            src.pitch = UnityEngine.Random.Range(0.96f, 1.04f);
            float busGain = SfxMixerGroup != null ? 1f : DbToLinear(MasterDb + SfxDb);
            src.PlayOneShot(clip, Mathf.Clamp01(busGain * volumeScale));

            if (duckBgm)
            {
                TriggerDucking(-6f, 0.48f);
            }
        }

        private void ApplyBusVolumes()
        {
            float effectiveMaster = IsMuted ? -80f : MasterDb;
            float effectiveBgm = IsMuted ? -80f : (BgmDb + _duckCurrentDb);
            float effectiveSfx = IsMuted ? -80f : SfxDb;

            if (MainMixer != null)
            {
                MainMixer.SetFloat("MasterVol", effectiveMaster);
                MainMixer.SetFloat("BgmVol", effectiveBgm);
                MainMixer.SetFloat("SfxVol", effectiveSfx);
            }

            if (_bgmSource != null)
            {
                _bgmSource.volume = BgmMixerGroup != null
                    ? (IsMuted ? 0f : 1f)
                    : (IsMuted ? 0f : DbToLinear(MasterDb + BgmDb + _duckCurrentDb));
            }
        }

        public static float DbToLinear(float db)
        {
            return db <= -39.5f ? 0f : Mathf.Pow(10f, db / 20f);
        }

        private AudioClip GetOrBuildClip(string key)
        {
            if (_clipCache.TryGetValue(key, out var cached) && cached != null) return cached;

            // Studio drop-in override: place WAV/OGG under Assets/Resources/Audio/<key>
            var loaded = Resources.Load<AudioClip>("Audio/" + key);
            if (loaded != null)
            {
                _clipCache[key] = loaded;
                return loaded;
            }

            AudioClip generated = key switch
            {
                "ui_click" => BuildToneClip("sfx_ui_click", 0.065f, new[] { 880f, 1320f }, 0.24f, false),
                "attack" => BuildImpactClip("sfx_attack", 0.14f, 190f, 440f, 0.42f),
                "skill" => BuildArpeggioClip("sfx_skill", 0.28f, new[] { 587.33f, 783.99f, 1174.66f }, 0.36f),
                "crit" => BuildImpactClip("sfx_crit", 0.32f, 125f, 880f, 0.56f),
                "heal" => BuildArpeggioClip("sfx_heal", 0.34f, new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.30f),
                "shield" => BuildToneClip("sfx_shield", 0.28f, new[] { 293.66f, 440f, 587.33f }, 0.36f, false),
                "resonance" => BuildArpeggioClip("sfx_resonance", 0.52f, new[] { 293.66f, 440f, 587.33f, 659.25f, 880f }, 0.48f),
                "curio" => BuildArpeggioClip("sfx_curio", 0.30f, new[] { 659.25f, 880f, 1174.66f }, 0.34f),
                "victory" => BuildArpeggioClip("sfx_victory", 0.58f, new[] { 587.33f, 659.25f, 880f, 1174.66f }, 0.42f),
                "defeat" => BuildArpeggioClip("sfx_defeat", 0.48f, new[] { 440f, 392f, 329.63f, 293.66f }, 0.36f),
                "bgm_loop" => BuildDaoistAmbientLoop("bgm_courtyard_loop", 6.0f),
                _ => BuildToneClip("sfx_generic", 0.10f, new[] { 587.33f }, 0.25f, false)
            };

            _clipCache[key] = generated;
            return generated;
        }

        private static AudioClip BuildToneClip(string name, float duration, float[] freqs, float amp, bool softAttack)
        {
            int count = Mathf.Max(256, Mathf.CeilToInt(SampleRate * duration));
            var data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float u = i / (float)count;
                float env = softAttack ? Mathf.Sin(u * Mathf.PI) : Mathf.Exp(-u * 6.5f) * Mathf.Min(1f, i / 90f);
                float sample = 0f;
                for (int f = 0; f < freqs.Length; f++)
                {
                    sample += Mathf.Sin(2f * Mathf.PI * freqs[f] * t) / (f + 1f);
                }
                data[i] = Mathf.Clamp(sample * env * amp, -0.95f, 0.95f);
            }
            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildImpactClip(string name, float duration, float lowHz, float ringHz, float amp)
        {
            int count = Mathf.Max(256, Mathf.CeilToInt(SampleRate * duration));
            var data = new float[count];
            uint rng = 2463534242u;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float u = i / (float)count;
                rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
                float noise = ((rng & 0xFFFF) / 32768f - 1f) * Mathf.Exp(-u * 18f) * 0.45f;
                float sweepHz = Mathf.Lerp(lowHz * 1.9f, lowHz * 0.65f, u);
                float body = Mathf.Sin(2f * Mathf.PI * sweepHz * t) * Mathf.Exp(-u * 8.5f);
                float ring = Mathf.Sin(2f * Mathf.PI * ringHz * t) * Mathf.Exp(-u * 7.0f) * 0.38f;
                data[i] = Mathf.Clamp((body + ring + noise) * amp, -0.95f, 0.95f);
            }
            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildArpeggioClip(string name, float duration, float[] notes, float amp)
        {
            int count = Mathf.Max(512, Mathf.CeilToInt(SampleRate * duration));
            var data = new float[count];
            float step = duration / Mathf.Max(1, notes.Length);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float sample = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float local = t - n * step * 0.68f;
                    if (local < 0f) continue;
                    float env = Mathf.Exp(-local * 9.5f) * Mathf.Min(1f, local * 240f);
                    sample += (Mathf.Sin(2f * Mathf.PI * notes[n] * local) + 0.35f * Mathf.Sin(4f * Mathf.PI * notes[n] * local)) * env;
                }
                data[i] = Mathf.Clamp(sample * amp / Mathf.Sqrt(notes.Length), -0.95f, 0.95f);
            }
            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildDaoistAmbientLoop(string name, float duration)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            var data = new float[count];
            // D-major pentatonic guzheng/wind-chime motif (seamless loop)
            float[] motif = { 293.66f, 329.63f, 440.00f, 587.33f, 440.00f, 392.00f };
            float slot = duration / motif.Length;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float pad = (Mathf.Sin(2f * Mathf.PI * 146.83f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 220.0f * t) * 0.3f) * 0.08f;
                float pluck = 0f;
                for (int m = 0; m < motif.Length; m++)
                {
                    float local = t - m * slot;
                    if (local < 0f) local += duration;
                    if (local < 1.35f)
                    {
                        float env = Mathf.Exp(-local * 3.4f) * Mathf.Min(1f, local * 90f);
                        pluck += (Mathf.Sin(2f * Mathf.PI * motif[m] * local) + 0.25f * Mathf.Sin(4f * Mathf.PI * motif[m] * local)) * env * 0.14f;
                    }
                }
                data[i] = Mathf.Clamp(pad + pluck, -0.7f, 0.7f);
            }
            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
