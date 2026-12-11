using System;
using UnityEngine;

namespace FicctModulo236.Destruction
{
    /// <summary>
    /// Synthesizes procedural AudioClips for remote activation, multi-band explosions,
    /// glass shatter, structural collapse rumble, and residual fire crackle.
    /// </summary>
    public sealed class DestructionAudioSynthesizer : MonoBehaviour
    {
        private AudioClip _beepClip;
        private AudioClip _explosionClip;
        private AudioClip _glassClip;
        private AudioClip _collapseClip;
        private AudioClip _fireLoopClip;
        private PyroEffectsCatalog _catalog;

        private AudioSource _fireLoopSource;

        private void Awake()
        {
            EnsureClips();
        }

        public void EnsureClips()
        {
            if (_catalog == null) _catalog = PyroEffectsCatalog.LoadDefault();
            if (_beepClip == null) _beepClip = BuildBeepClip();
            if (_explosionClip == null) _explosionClip = BuildExplosionClip();
            if (_glassClip == null) _glassClip = BuildGlassClip();
            if (_collapseClip == null) _collapseClip = BuildCollapseClip();
            if (_fireLoopClip == null) _fireLoopClip = BuildFireLoopClip();
        }

        public void PlayRemoteBeep(Vector3 pos)
        {
            EnsureClips();
            PlayOneShotAt(pos, _beepClip, 0.85f, 1.0f, 15f, 0.25f);
        }

        public void PlayExplosion(Vector3 pos, float volume = 1.0f, float pitch = 1.0f)
        {
            EnsureClips();
            AudioClip clip = _explosionClip;
            if (_catalog != null && _catalog.explosionClips != null && _catalog.explosionClips.Length > 0)
            {
                var c = _catalog.explosionClips[UnityEngine.Random.Range(0, _catalog.explosionClips.Length)];
                if (c != null) clip = c;
            }
            PlayOneShotAt(pos, clip, volume, pitch, 140f, 0.65f);
        }

        public void PlayFireShoot(Vector3 pos, float volume = 0.85f)
        {
            EnsureClips();
            if (_catalog != null && _catalog.fireShootClips != null && _catalog.fireShootClips.Length > 0)
            {
                var c = _catalog.fireShootClips[UnityEngine.Random.Range(0, _catalog.fireShootClips.Length)];
                if (c != null)
                {
                    PlayOneShotAt(pos, c, volume, UnityEngine.Random.Range(0.92f, 1.08f), 90f, 0.7f);
                    return;
                }
            }
            PlayExplosion(pos, volume * 0.75f, 1.2f);
        }

        public void PlayGlassShatter(Vector3 pos, float volume = 0.75f, float pitch = 1.0f)
        {
            EnsureClips();
            PlayOneShotAt(pos, _glassClip, volume, pitch, 90f, 0.7f);
        }

        public AudioClip FireLoopClip
        {
            get
            {
                EnsureClips();
                if (_catalog != null && _catalog.fireLoopClips != null && _catalog.fireLoopClips.Length > 0 && _catalog.fireLoopClips[0] != null)
                    return _catalog.fireLoopClips[0];
                return _fireLoopClip;
            }
        }

        public void PlayDebrisImpact(Vector3 pos, float mass, float speed)
        {
            EnsureClips();
            float massNorm = Mathf.Clamp01(mass / 120f);
            float vol = Mathf.Clamp((0.18f + 0.32f * massNorm) * (speed / 12f), 0.12f, 0.55f);
            float pitch = Mathf.Lerp(1.35f, 0.65f, massNorm);
            PlayOneShotAt(pos, _collapseClip, vol, pitch, 55f, 0.85f);
        }

        public void PlayStructuralCollapse(Vector3 pos, float volume = 1.0f)
        {
            EnsureClips();
            PlayOneShotAt(pos, _collapseClip, volume, 0.95f, 160f, 0.6f);
        }

        public void StartResidualFireLoop(Vector3 pos)
        {
            EnsureClips();
            if (_fireLoopSource == null)
            {
                var go = new GameObject("Destruction_ResidualFireAudio");
                go.transform.SetParent(transform, false);
                go.transform.position = pos;
                _fireLoopSource = go.AddComponent<AudioSource>();
                _fireLoopSource.clip = FireLoopClip;
                _fireLoopSource.loop = true;
                _fireLoopSource.spatialBlend = 0.8f;
                _fireLoopSource.minDistance = 6f;
                _fireLoopSource.maxDistance = 65f;
                _fireLoopSource.volume = 0.45f;
            }
            if (!_fireLoopSource.isPlaying)
                _fireLoopSource.Play();
        }

        public void StopResidualFireLoop()
        {
            if (_fireLoopSource != null && _fireLoopSource.isPlaying)
                _fireLoopSource.Stop();
        }

        private void PlayOneShotAt(Vector3 pos, AudioClip clip, float volume, float pitch, float maxDist, float spatial)
        {
            if (clip == null) return;
            var go = new GameObject("TempDestructionSfx");
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.volume = Mathf.Clamp01(volume);
            src.pitch = Mathf.Clamp(pitch, 0.6f, 1.5f);
            src.spatialBlend = spatial;
            src.minDistance = 8f;
            src.maxDistance = maxDist;
            src.Play();
            Destroy(go, clip.length / src.pitch + 0.15f);
        }

        private static AudioClip BuildBeepClip()
        {
            const int sr = 22050;
            int len = (int)(sr * 0.36f);
            var data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float freq = t < 0.16f ? 880f : 1320f;
                float env = t < 0.16f ? Mathf.Sin(t / 0.16f * Mathf.PI) : Mathf.Sin((t - 0.16f) / 0.20f * Mathf.PI);
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Max(0f, env) * 0.45f;
            }
            return CreateClip("BeepSfx", data, sr);
        }

        private static AudioClip BuildExplosionClip()
        {
            const int sr = 22050;
            int len = (int)(sr * 1.8f);
            var data = new float[len];
            var rng = new System.Random(101);
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.85f + noise * 0.15f;
                float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(95f, 28f, t / 1.8f) * t);
                float env = Mathf.Exp(-t * 2.6f);
                data[i] = Mathf.Clamp((lp * 1.4f + sub * 0.65f) * env, -1f, 1f);
            }
            return CreateClip("ExplosionSfx", data, sr);
        }

        private static AudioClip BuildGlassClip()
        {
            const int sr = 22050;
            int len = (int)(sr * 0.75f);
            var data = new float[len];
            var rng = new System.Random(202);
            float prev = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                float hp = n - prev * 0.85f;
                prev = n;
                float sparkle = Mathf.Sin(2f * Mathf.PI * (2400f + (i % 7) * 420f) * t);
                float env = Mathf.Exp(-t * 5.5f);
                data[i] = Mathf.Clamp((hp * 0.55f + sparkle * 0.25f) * env, -1f, 1f);
            }
            return CreateClip("GlassSfx", data, sr);
        }

        private static AudioClip BuildCollapseClip()
        {
            const int sr = 22050;
            int len = (int)(sr * 3.2f);
            var data = new float[len];
            var rng = new System.Random(303);
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.92f + n * 0.08f;
                float rumble = Mathf.Sin(2f * Mathf.PI * 36f * t) * 0.5f;
                float env = Mathf.Sin(Mathf.Clamp01(t / 0.35f) * Mathf.PI * 0.5f) * Mathf.Exp(-Mathf.Max(0f, t - 0.35f) * 0.95f);
                data[i] = Mathf.Clamp((lp * 1.8f + rumble) * env, -1f, 1f);
            }
            return CreateClip("CollapseSfx", data, sr);
        }

        private static AudioClip BuildFireLoopClip()
        {
            const int sr = 22050;
            int len = sr * 2;
            var data = new float[len];
            var rng = new System.Random(404);
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.78f + n * 0.22f;
                float crackle = rng.NextDouble() > 0.992 ? (float)(rng.NextDouble() * 0.7) : 0f;
                data[i] = Mathf.Clamp(lp * 0.35f + crackle, -1f, 1f);
            }
            return CreateClip("FireLoopSfx", data, sr);
        }

        private static AudioClip CreateClip(string name, float[] data, int sampleRate)
        {
            var clip = AudioClip.Create(name, data.Length, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
