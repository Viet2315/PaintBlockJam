using PaintBlockJam.Data;
using UnityEngine;

namespace PaintBlockJam.Core
{
    /// <summary>
    /// Âm thanh Puzzle tổng hợp (6 kênh SFX độc lập + nhạc nền Marimba Lo-Fi êm tai, 22.05 kHz Mono):
    /// - Tiếng trượt khối gỗ, tiếng phết sơn đổi màu, tiếng khối thoát cổng tăng pitch combo,
    ///   tiếng tan băng, tiếng búa đập, đóng băng đồng hồ, click UI & chiến thắng!
    /// </summary>
    public class PaintBlockAudio : MonoBehaviour
    {
        public static PaintBlockAudio Instance { get; private set; }

        [Range(0f, 1f)] public float masterVolume = 0.8f;
        [Range(0f, 1f)] public float bgmVolume = 0.28f;
        public bool isMuted;

        private const int SampleRate = 22050;
        private AudioSource[] _sfxPool;
        private int _voiceIdx;
        private AudioSource _bgmSource;

        private AudioClip _slideClip;
        private AudioClip _paintClip;
        private AudioClip _exitClip;
        private AudioClip _iceCrackClip;
        private AudioClip _hammerClip;
        private AudioClip _freezeClip;
        private AudioClip _undoClip;
        private AudioClip _clickClip;
        private AudioClip _tickWarnClip;
        private AudioClip _winClip;
        private AudioClip _loseClip;
        private AudioClip _bgmClip;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            isMuted = PuzzleProgressStore.Data.isMuted;

            _sfxPool = new AudioSource[6];
            for (int i = 0; i < _sfxPool.Length; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                _sfxPool[i] = src;
            }

            _bgmSource = gameObject.AddComponent<AudioSource>();
            _bgmSource.playOnAwake = false;
            _bgmSource.loop = true;
            _bgmSource.spatialBlend = 0f;

            GenerateClips();
            _bgmSource.clip = _bgmClip;
            SyncBgm();
        }

        public void ToggleMute()
        {
            isMuted = !isMuted;
            PuzzleProgressStore.Data.isMuted = isMuted;
            PuzzleProgressStore.Save();
            SyncBgm();
        }

        private void SyncBgm()
        {
            if (_bgmSource == null) return;
            if (isMuted)
            {
                _bgmSource.volume = 0f;
                if (_bgmSource.isPlaying) _bgmSource.Pause();
            }
            else
            {
                _bgmSource.volume = masterVolume * bgmVolume;
                if (!_bgmSource.isPlaying) _bgmSource.Play();
            }
        }

        public void PlaySlide() => Play(_slideClip, 0.45f, Random.Range(0.94f, 1.08f));
        public void PlayPaintSplash() => Play(_paintClip, 0.88f, Random.Range(0.96f, 1.08f));
        public void PlayBlockExit(int combo) => Play(_exitClip, 0.92f, Mathf.Min(1.45f, 0.96f + combo * 0.08f));
        public void PlayIceCrack() => Play(_iceCrackClip, 0.85f, Random.Range(0.95f, 1.08f));
        public void PlayHammer() => Play(_hammerClip, 0.95f, 1f);
        public void PlayFreeze() => Play(_freezeClip, 0.88f, 1f);
        public void PlayUndo() => Play(_undoClip, 0.72f, 1f);
        public void PlayClick() => Play(_clickClip, 0.55f, Random.Range(0.96f, 1.05f));
        public void PlayTimeWarn() => Play(_tickWarnClip, 0.65f, 1f);
        public void PlayWin() => Play(_winClip, 0.98f, 1f);
        public void PlayLose() => Play(_loseClip, 0.88f, 1f);

        private void Play(AudioClip clip, float vol, float pitch)
        {
            if (isMuted || clip == null || _sfxPool == null) return;
            var v = _sfxPool[_voiceIdx];
            _voiceIdx = (_voiceIdx + 1) % _sfxPool.Length;
            v.Stop();
            v.clip = clip;
            v.pitch = pitch;
            v.volume = masterVolume * vol;
            v.Play();
        }

        private void GenerateClips()
        {
            _slideClip = BuildSweep("SFX_Slide", 190f, 270f, 0.055f, 0.32f);
            _paintClip = BuildArp("SFX_Paint", new[] { 440f, 659.25f, 880f }, 0.032f, 0.22f, 0.42f);
            _exitClip = BuildArp("SFX_Exit", new[] { 587.33f, 880f, 1174.66f }, 0.042f, 0.28f, 0.44f);
            _iceCrackClip = BuildNoiseBurst("SFX_Ice", 0.16f, 1650f, 0.45f);
            _hammerClip = BuildNoiseBurst("SFX_Hammer", 0.20f, 260f, 0.55f);
            _freezeClip = BuildArp("SFX_Freeze", new[] { 1046.5f, 1318.5f, 1568f, 2093f }, 0.045f, 0.36f, 0.35f);
            _undoClip = BuildSweep("SFX_Undo", 560f, 320f, 0.11f, 0.35f);
            _clickClip = BuildSweep("SFX_Click", 980f, 640f, 0.03f, 0.30f);
            _tickWarnClip = BuildArp("SFX_Tick", new[] { 920f }, 0.01f, 0.09f, 0.36f);
            _winClip = BuildArp("SFX_Win", new[] { 523.25f, 659.25f, 783.99f, 1046.50f, 1318.51f }, 0.085f, 0.72f, 0.46f);
            _loseClip = BuildArp("SFX_Lose", new[] { 392f, 349.23f, 311.13f, 261.63f }, 0.11f, 0.58f, 0.40f);
            _bgmClip = BuildCozyMarimbaBgm();
        }

        private AudioClip BuildSweep(string n, float f0, float f1, float dur, float gain)
        {
            int len = Mathf.CeilToInt(SampleRate * dur);
            float[] d = new float[len];
            float ph = 0f;
            for (int i = 0; i < len; i++)
            {
                float p = i / (float)len;
                ph += 2f * Mathf.PI * Mathf.Lerp(f0, f1, p) / SampleRate;
                d[i] = Mathf.Sin(ph) * Mathf.Sin(p * Mathf.PI) * gain;
            }
            FadeEdges(d);
            return MakeClip(n, d);
        }

        private AudioClip BuildArp(string n, float[] notes, float step, float dur, float gain)
        {
            int len = Mathf.CeilToInt(SampleRate * dur);
            float[] d = new float[len];
            for (int k = 0; k < notes.Length; k++)
            {
                int st = Mathf.FloorToInt(k * step * SampleRate);
                float f = notes[k];
                for (int i = st; i < len; i++)
                {
                    float t = (i - st) / (float)SampleRate;
                    float env = Mathf.Clamp01(t / 0.005f) * Mathf.Exp(-t * 9.5f);
                    d[i] += (Mathf.Sin(2f * Mathf.PI * f * t) * 0.78f + Mathf.Sin(4f * Mathf.PI * f * t) * 0.22f) * env * gain * 0.6f;
                }
            }
            Clamp(d);
            FadeEdges(d);
            return MakeClip(n, d);
        }

        private AudioClip BuildNoiseBurst(string n, float dur, float toneFreq, float gain)
        {
            int len = Mathf.CeilToInt(SampleRate * dur);
            float[] d = new float[len];
            var rng = new System.Random(108);
            for (int i = 0; i < len; i++)
            {
                float p = i / (float)len;
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-p * 8f);
                float tone = Mathf.Sin(2f * Mathf.PI * toneFreq * (1f - p * 0.4f) * t);
                float noise = (float)rng.NextDouble() * 2f - 1f;
                d[i] = (tone * 0.65f + noise * 0.35f) * env * gain;
            }
            Clamp(d);
            FadeEdges(d);
            return MakeClip(n, d);
        }

        private AudioClip BuildCozyMarimbaBgm()
        {
            // Nhạc nền Marimba Puzzle nhẹ nhàng 102 BPM (32 bước nốt móc đơn ~9.4s loop mượt)
            float stepSec = 60f / 102f * 0.5f;
            const int steps = 32;
            int len = Mathf.RoundToInt(steps * stepSec * SampleRate);
            float[] d = new float[len];

            float[] notes =
            {
                523.25f, 0f, 659.25f, 783.99f,  659.25f, 0f, 587.33f, 0f,
                440.00f, 0f, 523.25f, 659.25f,  587.33f, 0f, 493.88f, 0f,
                349.23f, 0f, 440.00f, 523.25f,  659.25f, 0f, 587.33f, 523.25f,
                392.00f, 0f, 493.88f, 587.33f,  523.25f, 0f, 0f,      0f
            };
            float[] bass =
            {
                130.81f, 0f, 0f, 0f, 196.00f, 0f, 0f, 0f,
                110.00f, 0f, 0f, 0f, 164.81f, 0f, 0f, 0f,
                174.61f, 0f, 0f, 0f, 130.81f, 0f, 0f, 0f,
                196.00f, 0f, 0f, 0f, 130.81f, 0f, 0f, 0f
            };

            for (int s = 0; s < steps; s++)
            {
                int st = Mathf.FloorToInt(s * stepSec * SampleRate);
                int ed = Mathf.Min(len, Mathf.FloorToInt((s + 1) * stepSec * SampleRate) + Mathf.RoundToInt(0.18f * SampleRate));
                float nf = notes[s];
                float bf = bass[s];
                for (int i = st; i < ed; i++)
                {
                    float t = (i - st) / (float)SampleRate;
                    float att = Mathf.Clamp01(t / 0.006f);
                    float v = 0f;
                    if (nf > 1f) v += Mathf.Sin(2f * Mathf.PI * nf * t) * att * Mathf.Exp(-t * 7.5f) * 0.24f;
                    if (bf > 1f) v += Mathf.Sin(2f * Mathf.PI * bf * t) * att * Mathf.Exp(-t * 4.5f) * 0.26f;
                    d[i % len] += v;
                }
            }
            Clamp(d);
            return MakeClip("BGM_PuzzleMarimba", d);
        }

        private static void FadeEdges(float[] d)
        {
            int n = Mathf.Min(d.Length / 4, Mathf.RoundToInt(SampleRate * 0.005f));
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)n;
                d[i] *= k;
                d[d.Length - 1 - i] *= k;
            }
        }

        private static void Clamp(float[] d)
        {
            for (int i = 0; i < d.Length; i++) d[i] = Mathf.Clamp(d[i], -0.92f, 0.92f);
        }

        private static AudioClip MakeClip(string n, float[] d)
        {
            var c = AudioClip.Create(n, d.Length, 1, SampleRate, false);
            c.SetData(d, 0);
            return c;
        }
    }
}
