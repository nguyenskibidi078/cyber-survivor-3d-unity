using UnityEngine;

namespace CyberSurvivor
{
    /// <summary>
    /// Generates retro-cyber sound effects procedurally at runtime so no binary audio assets are needed.
    /// </summary>
    public sealed class ProceduralAudio : MonoBehaviour
    {
        public static ProceduralAudio Instance { get; private set; }

        private const int SampleRate = 44100;

        private AudioSource _source;
        private AudioClip _shotClip;
        private AudioClip _hitClip;
        private AudioClip _explosionClip;
        private AudioClip _xpClip;
        private AudioClip _levelUpClip;
        private AudioClip _dashClip;
        private AudioClip _lightningClip;
        private AudioClip _playerHitClip;
        private AudioClip _bossSpawnClip;
        private AudioClip _gameOverClip;

        private float _lastXpTime;
        private float _lastHitTime;
        private System.Random _rng;

        private void Awake()
        {
            Instance = this;
            _rng = new System.Random(1337);

            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.volume = 0.45f;

            _shotClip = CreateLaserClip();
            _hitClip = CreateHitClip();
            _explosionClip = CreateExplosionClip();
            _xpClip = CreateXpClip();
            _levelUpClip = CreateLevelUpClip();
            _dashClip = CreateDashClip();
            _lightningClip = CreateLightningClip();
            _playerHitClip = CreatePlayerHitClip();
            _bossSpawnClip = CreateBossSpawnClip();
            _gameOverClip = CreateGameOverClip();
        }

        public void PlayShot() => Play(_shotClip, 0.22f);

        public void PlayHit()
        {
            if (Time.unscaledTime - _lastHitTime < 0.045f) return;
            _lastHitTime = Time.unscaledTime;
            Play(_hitClip, 0.20f);
        }

        public void PlayExplosion() => Play(_explosionClip, 0.35f);

        public void PlayXp()
        {
            if (Time.unscaledTime - _lastXpTime < 0.06f) return;
            _lastXpTime = Time.unscaledTime;
            Play(_xpClip, 0.25f);
        }

        public void PlayLevelUp() => Play(_levelUpClip, 0.55f);
        public void PlayDash() => Play(_dashClip, 0.36f);
        public void PlayLightning() => Play(_lightningClip, 0.30f);
        public void PlayPlayerHit() => Play(_playerHitClip, 0.48f);
        public void PlayBossSpawn() => Play(_bossSpawnClip, 0.55f);
        public void PlayGameOver() => Play(_gameOverClip, 0.55f);

        private void Play(AudioClip clip, float volume)
        {
            if (_source != null && clip != null)
            {
                _source.PlayOneShot(clip, volume);
            }
        }

        private float NextNoise() => (float)(_rng.NextDouble() * 2.0 - 1.0);

        private AudioClip BuildClip(string name, float duration, System.Func<float, float, float> sampleFunc)
        {
            int count = Mathf.Max(64, Mathf.RoundToInt(duration * SampleRate));
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / count;
                data[i] = Mathf.Clamp(sampleFunc(t, u), -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateLaserClip()
        {
            float phase = 0f;
            return BuildClip("Shot", 0.09f, (t, u) =>
            {
                float freq = Mathf.Lerp(980f, 240f, u);
                phase += freq / SampleRate;
                float env = (1f - u) * (1f - u);
                float tone = Mathf.Sin(phase * Mathf.PI * 2f) * 0.7f + (phase % 1f > 0.5f ? 0.2f : -0.2f);
                return tone * env * 0.55f;
            });
        }

        private AudioClip CreateHitClip()
        {
            return BuildClip("Hit", 0.055f, (t, u) =>
            {
                float env = Mathf.Pow(1f - u, 2.2f);
                return (NextNoise() * 0.55f + Mathf.Sin(t * 240f * Mathf.PI * 2f) * 0.45f) * env * 0.6f;
            });
        }

        private AudioClip CreateExplosionClip()
        {
            float lowPass = 0f;
            return BuildClip("Explosion", 0.28f, (t, u) =>
            {
                lowPass = Mathf.Lerp(lowPass, NextNoise(), 0.14f);
                float sub = Mathf.Sin(t * Mathf.Lerp(130f, 38f, u) * Mathf.PI * 2f);
                float env = Mathf.Pow(1f - u, 1.5f);
                return (lowPass * 0.8f + sub * 0.55f) * env * 0.7f;
            });
        }

        private AudioClip CreateXpClip()
        {
            return BuildClip("Xp", 0.08f, (t, u) =>
            {
                float freq = u < 0.45f ? 880f : 1320f;
                float env = Mathf.Sin(u * Mathf.PI) * (1f - u * 0.4f);
                return Mathf.Sin(t * freq * Mathf.PI * 2f) * env * 0.45f;
            });
        }

        private AudioClip CreateLevelUpClip()
        {
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            return BuildClip("LevelUp", 0.48f, (t, u) =>
            {
                int idx = Mathf.Clamp(Mathf.FloorToInt(u * notes.Length), 0, notes.Length - 1);
                float localU = (u * notes.Length) - idx;
                float env = Mathf.Sin(Mathf.Clamp01(localU * 3f) * Mathf.PI * 0.5f) * (1f - localU * 0.6f) * (1f - u * 0.25f);
                float f = notes[idx];
                return (Mathf.Sin(t * f * Mathf.PI * 2f) * 0.75f + Mathf.Sin(t * f * 2f * Mathf.PI * 2f) * 0.25f) * env * 0.55f;
            });
        }

        private AudioClip CreateDashClip()
        {
            float lp = 0f;
            return BuildClip("Dash", 0.19f, (t, u) =>
            {
                lp = Mathf.Lerp(lp, NextNoise(), Mathf.Lerp(0.45f, 0.08f, u));
                float env = Mathf.Sin(u * Mathf.PI);
                return lp * env * 0.65f;
            });
        }

        private AudioClip CreateLightningClip()
        {
            return BuildClip("Lightning", 0.16f, (t, u) =>
            {
                float buzz = Mathf.Sin(t * 2100f * (1f - u * 0.5f) * Mathf.PI * 2f);
                float crack = NextNoise() * (u < 0.25f ? 0.9f : 0.35f);
                float env = Mathf.Pow(1f - u, 1.4f);
                return (buzz * 0.35f + crack * 0.65f) * env * 0.55f;
            });
        }

        private AudioClip CreatePlayerHitClip()
        {
            return BuildClip("PlayerHit", 0.22f, (t, u) =>
            {
                float f = Mathf.Lerp(210f, 65f, u);
                float env = Mathf.Pow(1f - u, 1.3f);
                return (Mathf.Sin(t * f * Mathf.PI * 2f) * 0.7f + NextNoise() * 0.45f) * env * 0.75f;
            });
        }

        private AudioClip CreateBossSpawnClip()
        {
            return BuildClip("BossSpawn", 0.75f, (t, u) =>
            {
                float f = Mathf.Lerp(90f, 55f, u) + Mathf.Sin(t * 16f) * 8f;
                float env = Mathf.Sin(Mathf.Clamp01(u * 4f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - u, 0.8f);
                return (Mathf.Sin(t * f * Mathf.PI * 2f) * 0.65f + Mathf.Sin(t * f * 1.5f * Mathf.PI * 2f) * 0.35f) * env * 0.7f;
            });
        }

        private AudioClip CreateGameOverClip()
        {
            float[] notes = { 392f, 329.63f, 261.63f, 196f };
            return BuildClip("GameOver", 0.65f, (t, u) =>
            {
                int idx = Mathf.Clamp(Mathf.FloorToInt(u * notes.Length), 0, notes.Length - 1);
                float localU = (u * notes.Length) - idx;
                float env = (1f - localU * 0.45f) * (1f - u * 0.5f);
                return Mathf.Sin(t * notes[idx] * Mathf.PI * 2f) * env * 0.55f;
            });
        }
    }
}
