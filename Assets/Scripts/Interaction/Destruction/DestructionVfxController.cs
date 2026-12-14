using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace FicctModulo236.Destruction
{
    /// <summary>
    /// Spawns varied explosions, shockwaves, dust clouds, glass/concrete particle bursts,
    /// temporary flash lights, and persistent residual fires for the building destruction sequence.
    /// </summary>
    public sealed class DestructionVfxController : MonoBehaviour
    {
        private readonly List<GameObject> _spawnedVfx = new List<GameObject>();
        private Material _additiveParticleMat;
        private Material _alphaParticleMat;
        private Material _meshChunkMat;
        private Mesh _shardMesh;
        private PyroEffectsCatalog _catalog;

        private void Awake()
        {
            CleanupOrphanedChildren();
            EnsureMaterials();
        }

        private void CleanupOrphanedChildren()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                if (child != null && (child.name.StartsWith("VFX_") || child.name == "TempDestructionSfx"))
                    Destroy(child.gameObject);
            }
        }

        private void EnsureMaterials()
        {
            if (_catalog == null)
                _catalog = PyroEffectsCatalog.LoadDefault();

            Texture2D cloudTex = (_catalog != null && _catalog.smokeCloudTexture != null)
                ? _catalog.smokeCloudTexture
                : CreateSoftCloudTextureFallback();

            if (_additiveParticleMat == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
                _additiveParticleMat = new Material(sh) { name = "Destruction_AdditiveVfx" };
                ConfigureParticleMaterial(_additiveParticleMat, cloudTex, additive: true);
            }

            if (_alphaParticleMat == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
                _alphaParticleMat = new Material(sh) { name = "Destruction_AlphaVfx" };
                ConfigureParticleMaterial(_alphaParticleMat, cloudTex, additive: false);
            }

            if (_meshChunkMat == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                _meshChunkMat = new Material(sh) { name = "Destruction_ParticleChunkMat" };
                _meshChunkMat.color = new Color(0.75f, 0.75f, 0.76f, 1f);
            }

            if (_shardMesh == null)
            {
                var temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _shardMesh = Instantiate(temp.GetComponent<MeshFilter>().sharedMesh);
                _shardMesh.name = "Destruction_ParticleShardMesh";
                DestroyImmediate(temp);
            }
        }

        public void SpawnExplosion(Vector3 pos, float scale = 1.0f, bool includeGlass = true)
        {
            EnsureMaterials();
            var root = new GameObject("VFX_Explosion");
            root.transform.SetParent(transform, false);
            root.transform.position = pos;
            _spawnedVfx.Add(root);

            // 1. PyroParticles FireExplosion (URP sprite-sheet fireball + shrapnel) scaled for building demolition
            if (_catalog != null && _catalog.fireExplosionPrefab != null)
            {
                var pyroExp = Instantiate(_catalog.fireExplosionPrefab, root.transform, false);
                pyroExp.transform.localPosition = Vector3.zero;
                float pyroScale = Mathf.Clamp(scale * 2.25f, 1.5f, 5.2f);
                pyroExp.transform.localScale = Vector3.one * pyroScale;
                foreach (var ps in pyroExp.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var m = ps.main;
                    m.startSizeMultiplier *= Mathf.Clamp(scale * 1.45f, 1.2f, 2.8f);
                    if (!ps.isPlaying) ps.Play();
                }
            }

            // Volumetric secondary fireball core + dark construction smoke plume
            var fireCore = CreateParticleSystem(root.transform, "FireballCore", _additiveParticleMat,
                duration: 1.3f, startLifetime: 0.65f + 0.3f * scale, startSpeed: 5.5f * scale,
                startSize: 4.8f * scale, maxParticles: 32,
                startColor: new Color(1f, 0.48f, 0.10f, 0.85f), endColor: new Color(0.65f, 0.12f, 0.02f, 0f),
                gravity: -0.45f, emitCount: (int)(16 * Mathf.Clamp(scale, 0.8f, 2.2f)));
            var fireShape = fireCore.shape;
            fireShape.shapeType = ParticleSystemShapeType.Sphere;
            fireShape.radius = 1.6f * scale;

            // 2. Dark smoke & construction dust plume
            var smokePs = CreateParticleSystem(root.transform, "SmokeDust", _alphaParticleMat,
                duration: 4.5f, startLifetime: 4.2f + scale, startSpeed: 3.8f * scale,
                startSize: 6.2f * scale, maxParticles: 65,
                startColor: new Color(0.18f, 0.17f, 0.16f, 0.76f), endColor: new Color(0.12f, 0.12f, 0.12f, 0f),
                gravity: -0.28f, emitCount: (int)(32 * Mathf.Clamp(scale, 0.8f, 2.2f)));
            var smokeShape = smokePs.shape;
            smokeShape.shapeType = ParticleSystemShapeType.Sphere;
            smokeShape.radius = 1.8f * scale;

            // 3. Incandescent sparks
            var sparkPs = CreateParticleSystem(root.transform, "Sparks", _additiveParticleMat,
                duration: 1.4f, startLifetime: 1.1f, startSpeed: 15f * scale,
                startSize: 0.22f, maxParticles: 60,
                startColor: new Color(1f, 0.82f, 0.35f, 1f), endColor: new Color(1f, 0.3f, 0.05f, 0f),
                gravity: 1.4f, emitCount: 42);
            var sparkCol = sparkPs.collision;
            sparkCol.enabled = true;
            sparkCol.type = ParticleSystemCollisionType.World;
            sparkCol.bounce = 0.45f;

            // 4. Concrete & optional glass micro-debris particles with world collision
            var debrisPs = CreateParticleSystem(root.transform, "MicroDebris", _meshChunkMat,
                duration: 2.0f, startLifetime: 4.0f, startSpeed: 12f * scale,
                startSize: 0.28f * scale, maxParticles: 90,
                startColor: new Color(0.75f, 0.74f, 0.72f, 1f), endColor: new Color(0.65f, 0.65f, 0.65f, 1f),
                gravity: 1.8f, emitCount: includeGlass ? 55 : 35);
            var debrisRend = debrisPs.GetComponent<ParticleSystemRenderer>();
            debrisRend.renderMode = ParticleSystemRenderMode.Mesh;
            debrisRend.mesh = _shardMesh;
            var debCol = debrisPs.collision;
            debCol.enabled = true;
            debCol.type = ParticleSystemCollisionType.World;
            debCol.bounce = 0.35f;
            debCol.dampen = 0.4f;

            if (includeGlass)
            {
                var glassPs = CreateParticleSystem(root.transform, "GlassShards", _additiveParticleMat,
                    duration: 1.5f, startLifetime: 2.2f, startSpeed: 13f * scale,
                    startSize: 0.22f, maxParticles: 45,
                    startColor: new Color(0.72f, 0.90f, 1f, 0.85f), endColor: new Color(0.72f, 0.90f, 1f, 0f),
                    gravity: 1.6f, emitCount: 32);
                var gCol = glassPs.collision;
                gCol.enabled = true;
                gCol.type = ParticleSystemCollisionType.World;
                gCol.bounce = 0.3f;
            }

            // 5. Temporary flash PointLight + expanding shockwave ring burst
            StartCoroutine(FlashLightRoutine(pos, 7f * scale, 22f * scale, 0.45f));
            var ringPs = CreateParticleSystem(root.transform, "ShockwaveRing", _additiveParticleMat,
                duration: 0.6f, startLifetime: 0.5f, startSpeed: 15f * scale,
                startSize: 2.0f * scale, maxParticles: 40,
                startColor: new Color(1f, 0.72f, 0.30f, 0.55f), endColor: new Color(1f, 0.45f, 0.10f, 0f),
                gravity: 0f, emitCount: 36);
            var ringShape = ringPs.shape;
            ringShape.shapeType = ParticleSystemShapeType.Circle;
            ringShape.radius = 0.8f * scale;
            ringShape.rotation = new Vector3(90f, 0f, 0f);

            Destroy(root, 6.5f);
        }

        public void SpawnGroundDustWave(Vector3 center, float radius = 26f)
        {
            EnsureMaterials();
            var go = new GameObject("VFX_GroundDustWave");
            go.transform.SetParent(transform, false);
            go.transform.position = center + Vector3.up * 0.4f;
            _spawnedVfx.Add(go);

            var ps = CreateParticleSystem(go.transform, "DustRing", _alphaParticleMat,
                duration: 2.5f, startLifetime: 4.5f, startSpeed: 9.5f,
                startSize: 6.5f, maxParticles: 110,
                startColor: new Color(0.58f, 0.54f, 0.48f, 0.55f), endColor: new Color(0.48f, 0.46f, 0.42f, 0f),
                gravity: -0.05f, emitCount: 90);
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius * 0.35f;
            shape.rotation = new Vector3(90f, 0f, 0f);

            Destroy(go, 7.0f);
        }

        public void SpawnDebrisImpactDust(Vector3 pos, float scale = 1.0f)
        {
            EnsureMaterials();
            var go = new GameObject("VFX_DebrisImpactDust");
            go.transform.SetParent(transform, false);
            go.transform.position = pos + Vector3.up * 0.1f;
            _spawnedVfx.Add(go);

            var ps = CreateParticleSystem(go.transform, "ImpactDust", _alphaParticleMat,
                duration: 0.7f, startLifetime: 1.4f, startSpeed: 2.8f * scale,
                startSize: 1.4f * scale, maxParticles: 16,
                startColor: new Color(0.55f, 0.52f, 0.48f, 0.48f), endColor: new Color(0.45f, 0.43f, 0.40f, 0f),
                gravity: -0.05f, emitCount: 10);
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.5f * scale;
            shape.rotation = new Vector3(90f, 0f, 0f);
            Destroy(go, 2.5f);
        }

        public GameObject SpawnDirectionalFireBlast(Vector3 origin, Vector3 direction, bool large = false)
        {
            EnsureMaterials();
            if (_catalog == null) return null;
            GameObject prefab = large ? _catalog.flamestrikePrefab : _catalog.fireballPrefab;
            if (prefab == null) return null;

            Quaternion rot = direction.sqrMagnitude > 0.001f ? Quaternion.LookRotation(direction.normalized) : Quaternion.identity;
            var go = Instantiate(prefab, origin, rot, transform);
            _spawnedVfx.Add(go);
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (!ps.isPlaying) ps.Play();
            }
            return go;
        }

        public void SpawnResidualFires(Vector3 buildingCenter)
        {
            EnsureMaterials();
            var audioSynth = GetComponent<DestructionAudioSynthesizer>();
            AudioClip crackleClip = audioSynth != null ? audioSynth.FireLoopClip : null;

            Vector3[] offsets =
            {
                new Vector3(-7.0f, 0f, 6.0f),
                new Vector3(6.0f, 0f, 9.0f),
                new Vector3(0.0f, 0f, 12.0f),
                new Vector3(-5.5f, 0f, 16.5f),
                new Vector3(5.5f, 0f, 20.0f),
                new Vector3(-3.0f, 0f, 25.0f),
                new Vector3(6.5f, 0f, 29.0f),
                new Vector3(-6.0f, 0f, 34.0f),
                new Vector3(1.5f, 0f, 38.0f)
            };

            for (int i = 0; i < offsets.Length; i++)
            {
                Vector3 sampleTop = buildingCenter + new Vector3(offsets[i].x, 14.0f, offsets[i].z);
                Vector3 fireWorldPos = buildingCenter + offsets[i] + Vector3.up * 1.4f;
                if (Physics.Raycast(sampleTop, Vector3.down, out RaycastHit groundHit, 18.0f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (groundHit.point.y < 5.5f)
                        fireWorldPos = groundHit.point + Vector3.up * 0.20f;
                }

                var fireRoot = new GameObject($"VFX_ResidualFire_{i}");
                fireRoot.transform.SetParent(transform, false);
                fireRoot.transform.position = fireWorldPos;
                _spawnedVfx.Add(fireRoot);

                GameObject pyroPrefab = _catalog != null
                    ? ((i % 2 == 0 && _catalog.smallFiresPrefab != null) ? _catalog.smallFiresPrefab : _catalog.campFirePrefab ?? _catalog.smallFiresPrefab)
                    : null;

                var flameList = new List<ParticleSystem>();
                var smokeList = new List<ParticleSystem>();
                Light fireLight = null;
                AudioSource fireAudio = null;

                if (pyroPrefab != null)
                {
                    var pyroGo = Instantiate(pyroPrefab, fireRoot.transform, false);
                    pyroGo.transform.localPosition = Vector3.zero;
                    pyroGo.transform.localScale = Vector3.one * 3.6f;

                    foreach (var ps in pyroGo.GetComponentsInChildren<ParticleSystem>(true))
                    {
                        var main = ps.main;
                        main.startSizeMultiplier *= 2.3f;
                        var em = ps.emission;
                        em.rateOverTimeMultiplier *= 1.65f;
                        if (ps.name.ToLowerInvariant().Contains("smoke"))
                            smokeList.Add(ps);
                        else
                            flameList.Add(ps);
                    }

                    fireLight = pyroGo.GetComponentInChildren<Light>(true);
                    if (fireLight != null)
                    {
                        fireLight.intensity = 9.0f;
                        fireLight.range = 20.0f;
                    }
                    fireAudio = pyroGo.GetComponentInChildren<AudioSource>(true);
                }

                // Always attach a tall, constant dark-gray smoke column until extinguished
                var constSmoke = CreateLoopingParticleSystem(fireRoot.transform, "ConstantRuinsSmoke", _alphaParticleMat,
                    rate: 12f, startLifetime: 5.5f, startSpeed: 2.8f, startSize: 4.5f,
                    startColor: new Color(0.14f, 0.14f, 0.15f, 0.65f), endColor: new Color(0.08f, 0.08f, 0.09f, 0f));
                var csShape = constSmoke.shape;
                csShape.shapeType = ParticleSystemShapeType.Cone;
                csShape.angle = 20f;
                csShape.radius = 0.9f;
                var csSize = constSmoke.sizeOverLifetime;
                csSize.enabled = true;
                csSize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 0.65f), new Keyframe(0.5f, 1.35f), new Keyframe(1f, 2.0f)));
                smokeList.Add(constSmoke);

                if (pyroPrefab == null)
                {
                    var flamePs = CreateLoopingParticleSystem(fireRoot.transform, "Flame", _additiveParticleMat,
                        rate: 22f, startLifetime: 1.0f, startSpeed: 2.0f, startSize: 2.4f,
                        startColor: new Color(1f, 0.50f, 0.12f, 0.85f), endColor: new Color(0.85f, 0.18f, 0.02f, 0f));
                    var fShape = flamePs.shape;
                    fShape.shapeType = ParticleSystemShapeType.Cone;
                    fShape.angle = 18f;
                    fShape.radius = 0.8f;
                    flameList.Add(flamePs);
                }

                if (fireLight == null && i % 2 == 0)
                {
                    var ltGo = new GameObject("FireGlow");
                    ltGo.transform.SetParent(fireRoot.transform, false);
                    ltGo.transform.localPosition = Vector3.up * 1.1f;
                    fireLight = ltGo.AddComponent<Light>();
                    fireLight.type = LightType.Point;
                    fireLight.color = new Color(1f, 0.45f, 0.12f);
                    fireLight.intensity = 4.5f;
                    fireLight.range = 14f;
                }

                if (fireAudio == null && crackleClip != null)
                {
                    fireAudio = fireRoot.AddComponent<AudioSource>();
                    fireAudio.clip = crackleClip;
                }
                if (fireAudio != null)
                {
                    fireAudio.loop = true;
                    fireAudio.spatialBlend = 0.9f;
                    fireAudio.minDistance = 2.5f;
                    fireAudio.maxDistance = 24f;
                    fireAudio.volume = 0.28f;
                }

                var hazard = fireRoot.AddComponent<InteractiveFireHazard>();
                hazard.InitializeMulti(flameList.ToArray(), smokeList.ToArray(), fireLight, fireAudio, 1f);
            }
        }

        public void ClearAll()
        {
            StopAllCoroutines();
            for (int i = 0; i < _spawnedVfx.Count; i++)
            {
                if (_spawnedVfx[i] != null) Destroy(_spawnedVfx[i]);
            }
            _spawnedVfx.Clear();
        }

        private ParticleSystem CreateParticleSystem(
            Transform parent, string name, Material mat,
            float duration, float startLifetime, float startSpeed, float startSize, int maxParticles,
            Color startColor, Color endColor, float gravity, int emitCount)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = duration;
            main.loop = false;
            main.startLifetime = startLifetime;
            main.startSpeed = new ParticleSystem.MinMaxCurve(startSpeed * 0.5f, startSpeed * 1.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(startSize * 0.65f, startSize * 1.3f);
            main.maxParticles = maxParticles;
            main.gravityModifier = gravity;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(startColor, 0f), new GradientColorKey(endColor, 1f) },
                new[] { new GradientAlphaKey(startColor.a, 0f), new GradientAlphaKey(endColor.a, 1f) });
            col.color = grad;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.72f), new Keyframe(0.35f, 1.15f), new Keyframe(1f, 1.55f)));

            var rotOverLife = ps.rotationOverLifetime;
            rotOverLife.enabled = true;
            rotOverLife.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Max(1, emitCount)) });

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = mat;
            ps.Play();
            return ps;
        }

        private ParticleSystem CreateLoopingParticleSystem(
            Transform parent, string name, Material mat,
            float rate, float startLifetime, float startSpeed, float startSize,
            Color startColor, Color endColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = startLifetime;
            main.startSpeed = new ParticleSystem.MinMaxCurve(startSpeed * 0.7f, startSpeed * 1.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(startSize * 0.7f, startSize * 1.25f);
            main.maxParticles = 60;
            main.gravityModifier = -0.15f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(startColor, 0f), new GradientColorKey(endColor, 1f) },
                new[] { new GradientAlphaKey(startColor.a, 0f), new GradientAlphaKey(endColor.a, 1f) });
            col.color = grad;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.72f), new Keyframe(0.35f, 1.15f), new Keyframe(1f, 1.55f)));

            var rotOverLife = ps.rotationOverLifetime;
            rotOverLife.enabled = true;
            rotOverLife.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);

            var emission = ps.emission;
            emission.rateOverTime = rate;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = mat;
            ps.Play();
            return ps;
        }

        private IEnumerator FlashLightRoutine(Vector3 pos, float peakIntensity, float range, float duration)
        {
            var go = new GameObject("TempExplosionFlash");
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            _spawnedVfx.Add(go);
            var lt = go.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = new Color(1f, 0.65f, 0.25f);
            lt.range = range;

            float elapsed = 0f;
            while (elapsed < duration && go != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                lt.intensity = peakIntensity * (1f - t) * (1f - t);
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        internal static void ConfigureParticleMaterial(Material mat, Texture2D cloudTex, bool additive, Color? baseColor = null)
        {
            if (mat == null) return;
            Color tint = baseColor ?? Color.white;
            if (cloudTex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", cloudTex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", cloudTex);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.DisableKeyword("_ALPHAMODULATE_ON");
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_ColorMode")) mat.SetFloat("_ColorMode", 0f);
            if (mat.HasProperty("_SoftParticlesEnabled"))
            {
                mat.SetFloat("_SoftParticlesEnabled", 1f);
                mat.EnableKeyword("_SOFTPARTICLES_ON");
                if (mat.HasProperty("_SoftParticleFadeParams"))
                    mat.SetVector("_SoftParticleFadeParams", new Vector4(0f, 1.5f, 0f, 0f));
            }
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", additive ? 2f : 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", additive ? (float)UnityEngine.Rendering.BlendMode.One : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        internal static Texture2D CreateSoftCloudTextureFallback()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "SoftCloudFallback",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    float lobe = 0.86f + 0.14f * Mathf.Sin(nx * 5.2f) * Mathf.Cos(ny * 4.7f);
                    float a = Mathf.Clamp01(1f - dist / lobe);
                    a = a * a * (3f - 2f * a);
                    byte alpha = (byte)Mathf.RoundToInt(a * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }
    }
}
