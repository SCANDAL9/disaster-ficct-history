using UnityEngine;

namespace FicctModulo236.Destruction
{
    /// <summary>
    /// Attaches temporary PyroParticles flames to a burning NPC or first-person player
    /// when receiving DamageType.Fire, fading out after burnDuration seconds.
    /// </summary>
    public sealed class BodyBurnVfx : MonoBehaviour
    {
        private GameObject _burnRoot;
        private ParticleSystem[] _systems = System.Array.Empty<ParticleSystem>();
        private Light _burnLight;
        private float _remaining;
        private bool _isFirstPersonPlayer;

        public bool IsBurning => _remaining > 0f;

        public static void TriggerOn(Transform target, bool isFirstPersonPlayer, float duration = 3.2f)
        {
            if (target == null) return;
            var ctrl = target.GetComponent<BodyBurnVfx>() ?? target.gameObject.AddComponent<BodyBurnVfx>();
            ctrl.Ignite(isFirstPersonPlayer, duration);
        }

        public static void ExtinguishOn(Transform target)
        {
            if (target == null) return;
            var ctrl = target.GetComponent<BodyBurnVfx>();
            if (ctrl != null) ctrl.Extinguish();
        }

        public void Ignite(bool isFirstPersonPlayer, float duration)
        {
            _isFirstPersonPlayer = isFirstPersonPlayer;
            _remaining = Mathf.Max(_remaining, duration);
            EnsureVfx();
            SetPlaying(true);
        }

        public void Extinguish()
        {
            _remaining = 0f;
            SetPlaying(false);
        }

        private void Update()
        {
            if (_remaining <= 0f) return;
            _remaining -= Time.deltaTime;
            if (_remaining <= 0f)
                SetPlaying(false);
        }

        private void EnsureVfx()
        {
            if (_burnRoot != null) return;

            Transform parent = transform;
            Vector3 localPos = new Vector3(0f, 0.9f, 0f);
            float scale = 0.85f;

            if (_isFirstPersonPlayer)
            {
                var cam = GetComponentInChildren<Camera>();
                if (cam != null)
                {
                    parent = cam.transform;
                    localPos = new Vector3(0f, -0.52f, 0.65f);
                    scale = 0.42f;
                }
            }

            _burnRoot = new GameObject("BodyBurnVfx");
            _burnRoot.transform.SetParent(parent, false);
            _burnRoot.transform.localPosition = localPos;
            _burnRoot.transform.localRotation = Quaternion.identity;

            var catalog = PyroEffectsCatalog.LoadDefault();
            GameObject prefab = catalog != null ? (catalog.campFirePrefab ?? catalog.smallFiresPrefab) : null;
            if (prefab != null)
            {
                var fx = Instantiate(prefab, _burnRoot.transform, false);
                fx.transform.localPosition = Vector3.zero;
                fx.transform.localScale = Vector3.one * scale;
                _systems = fx.GetComponentsInChildren<ParticleSystem>(true);
                foreach (var ps in _systems)
                {
                    var main = ps.main;
                    main.startSizeMultiplier *= _isFirstPersonPlayer ? 0.45f : 0.75f;
                    var em = ps.emission;
                    em.rateOverTimeMultiplier *= 1.4f;
                }
                var audio = fx.GetComponentInChildren<AudioSource>(true);
                if (audio != null) audio.Stop();
            }
            else
            {
                var ps = _burnRoot.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.startColor = new Color(1f, 0.45f, 0.08f, 0.85f);
                main.startSize = _isFirstPersonPlayer ? 0.3f : 0.65f;
                main.startLifetime = 0.55f;
                _systems = new[] { ps };
            }

            var ltGo = new GameObject("BurnGlow");
            ltGo.transform.SetParent(_burnRoot.transform, false);
            _burnLight = ltGo.AddComponent<Light>();
            _burnLight.type = LightType.Point;
            _burnLight.color = new Color(1f, 0.48f, 0.10f);
            _burnLight.range = _isFirstPersonPlayer ? 3.5f : 5.5f;
            _burnLight.intensity = 2.4f;
        }

        private void SetPlaying(bool active)
        {
            for (int i = 0; i < _systems.Length; i++)
            {
                var ps = _systems[i];
                if (ps == null) continue;
                if (active && !ps.isPlaying) ps.Play();
                else if (!active && ps.isPlaying) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            if (_burnLight != null) _burnLight.enabled = active;
        }
    }
}
