using UnityEngine;

namespace ZhongshengZhiMen
{
    /// <summary>
    /// Procedural AAA Action-RPG Audio Synthesizer generating crisp AudioClips in memory:
    /// Sword whooshes, metallic hit impacts, crits, Perfect Dodge bass-drop slow-mo,
    /// Domain expansion harmonic chords, healing chimes, and wind unfurl!
    /// </summary>
    public class AAAAudioEngine : MonoBehaviour
    {
        public static AAAAudioEngine Instance { get; private set; }
        public bool muted = false;
        public float masterVolume = 0.85f;
        public float sfxVolume = 0.90f;
        public float ambientVolume = 0.60f;

        private AudioSource _sfx;
        private AudioSource _ambience;
        private AudioClip[] _slashClips;
        private AudioClip _hitClip;
        private AudioClip _critClip;
        private AudioClip _dodgeClip;
        private AudioClip _skillClip;
        private AudioClip _domainClip;
        private AudioClip _chimeClip;
        private AudioClip _roarClip;
        private AudioClip _splashClip;
        private AudioClip _swimClip;
        private AudioClip _ambientWindClip;
        private AudioClip _stepGrassClip;
        private AudioClip _stepStoneClip;
        private AudioClip _stepSnowClip;
        private AudioClip _jumpClip;
        private AudioClip _landClip;
        private AudioClip _gliderClip;
        private AudioClip _gatherClip;
        private AudioClip _levelUpClip;
        private AudioClip _uiClickClip;
        private AudioClip _parryClangClip;
        private AudioClip _guardBreakClip;
        private AudioClip _reactionClip;
        private AudioClip _heavyChargeClip;

        private void Awake()
        {
            Instance = this;
            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx.spatialBlend = 0f;
            _sfx.playOnAwake = false;

            _ambience = gameObject.AddComponent<AudioSource>();
            _ambience.spatialBlend = 0f;
            _ambience.loop = true;
            _ambience.playOnAwake = false;

            _slashClips = new[]
            {
                BuildWhoosh(0.18f, 680f, 180f, 0.28f),
                BuildWhoosh(0.18f, 780f, 220f, 0.28f),
                BuildWhoosh(0.22f, 920f, 260f, 0.32f),
                BuildWhoosh(0.32f, 520f, 110f, 0.40f)
            };
            _hitClip = BuildImpact(0.12f, 160f, 55f, 0.35f);
            _critClip = BuildImpact(0.22f, 440f, 90f, 0.42f);
            _dodgeClip = BuildBassDrop(0.45f, 240f, 42f, 0.45f);
            _skillClip = BuildChord(0.38f, new[] { 330f, 495f, 660f }, 0.28f);
            _domainClip = BuildChord(0.85f, new[] { 164.8f, 246.9f, 329.6f, 493.9f, 659.2f }, 0.35f);
            _chimeClip = BuildChord(0.55f, new[] { 523.2f, 659.2f, 783.9f, 1046.5f }, 0.25f);
            _roarClip = BuildBassDrop(0.75f, 125f, 36f, 0.46f);
            _splashClip = BuildWaterSplash(0.52f, 0.38f);
            _swimClip = BuildWaterSplash(0.26f, 0.18f);
            _ambientWindClip = BuildGuomanAmbientPad(8.0f, 0.12f);
            _stepGrassClip = BuildFootstep(0.085f, 340f, 120f, 0.20f, 0.65f, 11);
            _stepStoneClip = BuildFootstep(0.070f, 220f, 95f, 0.24f, 0.25f, 23);
            _stepSnowClip = BuildFootstep(0.110f, 520f, 240f, 0.20f, 0.85f, 37);
            _jumpClip = BuildWhoosh(0.14f, 220f, 520f, 0.22f);
            _landClip = BuildImpact(0.10f, 145f, 48f, 0.24f);
            _gliderClip = BuildWhoosh(0.30f, 340f, 760f, 0.26f);
            _gatherClip = BuildChord(0.24f, new[] { 587.3f, 880.0f }, 0.22f);
            _levelUpClip = BuildChord(0.95f, new[] { 293.7f, 440.0f, 587.3f, 880.0f, 1174.7f }, 0.32f);
            _uiClickClip = BuildImpact(0.045f, 760f, 480f, 0.14f);
            _parryClangClip = BuildChord(0.28f, new[] { 1174.7f, 1760.0f, 2349.3f, 3136.0f }, 0.42f);
            _guardBreakClip = BuildBassDrop(0.42f, 360f, 68f, 0.48f);
            _reactionClip = BuildChord(0.46f, new[] { 440.0f, 659.2f, 880.0f, 1318.5f }, 0.36f);
            _heavyChargeClip = BuildWhoosh(0.24f, 320f, 980f, 0.32f);

            _ambience.clip = _ambientWindClip;
            _ambience.volume = masterVolume * ambientVolume * 0.45f;
            _ambience.Play();
        }

        public void ApplyVolumes(float master, float sfx, float ambient)
        {
            masterVolume = Mathf.Clamp01(master);
            sfxVolume = Mathf.Clamp01(sfx);
            ambientVolume = Mathf.Clamp01(ambient);
            if (_ambience != null) _ambience.volume = muted ? 0f : masterVolume * ambientVolume * 0.45f;
        }

        public void PlaySlash(int comboIndex) => Play(_slashClips[Mathf.Clamp(comboIndex, 0, _slashClips.Length - 1)], 0.8f);
        public void PlayHit(bool crit) => Play(crit ? _critClip : _hitClip, crit ? 0.9f : 0.7f);
        public void PlayPerfectDodge() => Play(_dodgeClip, 0.95f);
        public void PlaySkill() => Play(_skillClip, 0.85f);
        public void PlayDomain() => Play(_domainClip, 0.95f);
        public void PlayChime() => Play(_chimeClip, 0.85f);
        public void PlayBossRoar() => Play(_roarClip, 0.95f);
        public void PlayWaterSplash() => Play(_splashClip, 0.85f);
        public void PlaySwimStroke() => Play(_swimClip, 0.55f);
        public void PlayFootstep(int surfaceType)
        {
            var clip = surfaceType == 1 ? _stepStoneClip : surfaceType == 2 ? _stepSnowClip : _stepGrassClip;
            if (muted || clip == null || _sfx == null) return;
            float prev = _sfx.pitch;
            _sfx.pitch = Random.Range(0.92f, 1.09f);
            _sfx.PlayOneShot(clip, 0.58f * masterVolume * sfxVolume);
            _sfx.pitch = prev;
        }
        public void PlayJump() => Play(_jumpClip, 0.65f);
        public void PlayLand() => Play(_landClip, 0.68f);
        public void PlayGliderOpen() => Play(_gliderClip, 0.78f);
        public void PlayGather() => Play(_gatherClip, 0.72f);
        public void PlayLevelUp() => Play(_levelUpClip, 0.90f);
        public void PlayUiClick() => Play(_uiClickClip, 0.55f);
        public void PlayParryClang() => Play(_parryClangClip, 0.95f);
        public void PlayGuardBreak() => Play(_guardBreakClip, 0.92f);
        public void PlayReactionBurst() => Play(_reactionClip, 0.88f);
        public void PlayHeavyCharge() => Play(_heavyChargeClip, 0.78f);
        public void PlayTelegraphChime(bool heavyOrBoss) => Play(heavyOrBoss ? _guardBreakClip : _parryClangClip, heavyOrBoss ? 0.52f : 0.38f);

        private void Play(AudioClip clip, float vol)
        {
            if (muted || clip == null || _sfx == null) return;
            _sfx.PlayOneShot(clip, vol * masterVolume * sfxVolume);
        }

        /// <summary>Synthesizes a serene looping Guoman pentatonic spirit-wind ambient pad for 《众生之门》!</summary>
        private static AudioClip BuildGuomanAmbientPad(float dur, float amp)
        {
            int sr = 16000;
            int len = Mathf.FloorToInt(sr * dur);
            float[] data = new float[len];
            // Soft D-pentatonic harmonics (D3, A3, D4, E4, F#4) + gentle mountain breeze
            float[] notes = { 146.83f, 220.0f, 293.66f, 329.63f, 369.99f };
            var rng = new System.Random(2026);
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float loopEnv = Mathf.Sin(t * Mathf.PI);
                float pad = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float slowLfo = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * (n + 1) * t);
                    pad += Mathf.Sin(2f * Mathf.PI * notes[n] * i / sr) * slowLfo;
                }
                pad /= notes.Length;
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (w - lp) * 0.045f;
                data[i] = (pad * 0.68f + lp * 0.32f) * (0.45f + 0.55f * loopEnv) * amp;
            }
            var clip = AudioClip.Create("zhongsheng_ambient", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildWhoosh(float dur, float f0, float f1, float amp)
        {
            int sr = 22050;
            int len = Mathf.FloorToInt(sr * dur);
            float[] data = new float[len];
            float phase = 0f;
            var rng = new System.Random(42);
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float env = Mathf.Sin(t * Mathf.PI) * (1f - t * 0.4f);
                float freq = Mathf.Lerp(f0, f1, t);
                phase += 2f * Mathf.PI * freq / sr;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.45f;
                data[i] = (Mathf.Sin(phase) * 0.55f + noise) * env * amp;
            }
            var clip = AudioClip.Create("whoosh", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildImpact(float dur, float f0, float f1, float amp)
        {
            int sr = 22050;
            int len = Mathf.FloorToInt(sr * dur);
            float[] data = new float[len];
            float phase = 0f;
            var rng = new System.Random(99);
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float env = Mathf.Pow(1f - t, 2.2f);
                float freq = Mathf.Lerp(f0, f1, t);
                phase += 2f * Mathf.PI * freq / sr;
                float punch = Mathf.Sin(phase) + Mathf.Sin(phase * 2.7f) * 0.35f;
                float crack = (float)(rng.NextDouble() * 2.0 - 1.0) * (1f - t) * 0.4f;
                data[i] = Mathf.Clamp((punch * 0.7f + crack) * env * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("impact", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildBassDrop(float dur, float f0, float f1, float amp)
        {
            int sr = 22050;
            int len = Mathf.FloorToInt(sr * dur);
            float[] data = new float[len];
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float env = Mathf.Sin(Mathf.Min(1f, t * 8f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - t, 1.4f);
                float freq = Mathf.Lerp(f0, f1, Mathf.Pow(t, 0.55f));
                phase += 2f * Mathf.PI * freq / sr;
                data[i] = Mathf.Sin(phase) * env * amp;
            }
            var clip = AudioClip.Create("bassdrop", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildChord(float dur, float[] freqs, float amp)
        {
            int sr = 22050;
            int len = Mathf.FloorToInt(sr * dur);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float env = Mathf.Min(1f, t * 14f) * Mathf.Pow(1f - t, 1.7f);
                float sum = 0f;
                for (int j = 0; j < freqs.Length; j++)
                {
                    sum += Mathf.Sin(2f * Mathf.PI * freqs[j] * i / sr);
                }
                data[i] = (sum / freqs.Length) * env * amp;
            }
            var clip = AudioClip.Create("chord", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildWaterSplash(float dur, float amp)
        {
            int sr = 22050;
            int len = Mathf.FloorToInt(sr * dur);
            float[] data = new float[len];
            var rng = new System.Random(137);
            float lp = 0f;
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float env = Mathf.Min(1f, t * 18f) * Mathf.Pow(1f - t, 1.55f);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                float cutoff = Mathf.Lerp(0.32f, 0.08f, t);
                lp += (white - lp) * cutoff;
                float bubbleFreq = Mathf.Lerp(320f, 110f, t) + Mathf.Sin(t * 48f) * 35f;
                phase += 2f * Mathf.PI * bubbleFreq / sr;
                float bubble = Mathf.Sin(phase) * 0.22f * (1f - t);
                data[i] = Mathf.Clamp((lp * 1.15f + bubble) * env * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("watersplash", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildFootstep(float dur, float f0, float f1, float amp, float noiseMix, int seed)
        {
            int sr = 22050;
            int len = Mathf.FloorToInt(sr * dur);
            float[] data = new float[len];
            var rng = new System.Random(seed);
            float lp = 0f, phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float env = Mathf.Sin(Mathf.Min(1f, t * 7f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - t, 2.1f);
                phase += 2f * Mathf.PI * Mathf.Lerp(f0, f1, t) / sr;
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (w - lp) * 0.25f;
                data[i] = Mathf.Clamp((Mathf.Sin(phase) * (1f - noiseMix) + lp * noiseMix) * env * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("footstep", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
