using FractureTool;
using UnityEngine;
using FicctModulo236.Destruction;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Projectile spawned by FractureBlasterTool (inspired by FractureTool ShooterWeapon / ShooterProjectile).
    /// Fractures FractureController objects OR architectural wall segments via EzySliceFractureBridge (preserving
    /// intact originals in BuildingDestructionController so [F8]/[R] restores everything cleanly), and knocks debris.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class FractureBlasterProjectile : MonoBehaviour
    {
        public float impactForce = 6f;
        public float impactRadius = 2.4f;
        public float entityDamage = 20f;

        private bool _used;

        private void OnCollisionEnter(Collision collision)
        {
            if (_used) return;
            _used = true;

            Vector3 point = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
            Collider hitCol = collision.collider;

            if (hitCol != null)
            {
                var fc = hitCol.GetComponentInParent<FractureController>();
                if (fc != null && !fc.HasFractured)
                {
                    fc.Fracture();
                }
                else
                {
                    var dmg = hitCol.GetComponentInParent<IDamageable>();
                    if (dmg != null && !dmg.IsDead)
                    {
                        dmg.TakeDamage(entityDamage, DamageType.Generic, point, "Disparo de Arma Destructora");
                    }
                    else
                    {
                        TrySliceHitBuildingPiece(hitCol.gameObject, point);
                    }
                }
            }

            var vfx = Object.FindFirstObjectByType<DestructionVfxController>();
            if (vfx != null) vfx.SpawnExplosion(point, 0.45f, false);

            var synth = Object.FindFirstObjectByType<DestructionAudioSynthesizer>();
            if (synth != null) synth.PlayExplosion(point, 0.45f, Random.Range(1.05f, 1.3f));

            Rigidbody own = GetComponent<Rigidbody>();
            var blastHitSet = new System.Collections.Generic.HashSet<IDamageable>();
            float dmgRadius = impactRadius * 1.45f;
            foreach (Collider col in Physics.OverlapSphere(point, dmgRadius, ~0, QueryTriggerInteraction.Collide))
            {
                var areaDmg = col.GetComponentInParent<IDamageable>();
                if (areaDmg != null && !areaDmg.IsDead && !(areaDmg is PlayerHealth) && blastHitSet.Add(areaDmg))
                {
                    var mb = areaDmg as MonoBehaviour;
                    float dist = mb != null ? Vector3.Distance(mb.transform.position + Vector3.up * 0.9f, point) : 0f;
                    float falloff = Mathf.Clamp01(1f - dist / dmgRadius);
                    float splash = entityDamage * 1.8f * falloff;
                    if (splash >= 2f)
                        areaDmg.TakeDamage(splash, DamageType.Explosion, point, "Explosión de Arma Destructora");
                }

                Rigidbody rb = col.attachedRigidbody;
                if (rb != null && rb != own && !rb.isKinematic)
                    rb.AddExplosionForce(impactForce, point, impactRadius, 0.25f, ForceMode.Impulse);
            }

            Destroy(gameObject);
        }

        private static void TrySliceHitBuildingPiece(GameObject hitObj, Vector3 impactPoint)
        {
            var bdc = BuildingDestructionController.Instance ?? Object.FindFirstObjectByType<BuildingDestructionController>();
            if (bdc == null) return;

            Transform content = GameObject.Find("Modulo236_CampusContent")?.transform ?? GameObject.Find("Modulo236_CampusPivot")?.transform;
            if (content == null || !hitObj.transform.IsChildOf(content)) return;

            // Avoid destroying the entire ground floor base slab under the building
            if (hitObj.name.Contains("Slab_F0")) return;

            var mf = hitObj.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null || mf.sharedMesh.triangles.Length > 4500) return;

            var bridge = bdc.GetComponent<EzySliceFractureBridge>() ?? bdc.gameObject.AddComponent<EzySliceFractureBridge>();
            var debris = bdc.GetComponent<DestructionDebrisManager>() ?? bdc.gameObject.AddComponent<DestructionDebrisManager>();
            int shards = bridge.FractureSingleTargetSync(hitObj, impactPoint, 8.5f, 3, debris, debris.ConcreteCutMaterial);
            if (shards > 0)
            {
                bdc.RegisterExternallyHiddenPart(hitObj);
            }
        }
    }

    /// <summary>
    /// Equippable Fracture Blaster tool powered by Left Click (Continuous / Semi-Auto).
    /// Launches physical glowing projectiles that shatter objects & building walls cleanly.
    /// </summary>
    public sealed class FractureBlasterTool : MonoBehaviour, IEquippedTool
    {
        [SerializeField] private float fireRate = 0.20f;
        [SerializeField] private float projectileSpeed = 65f;
        [SerializeField] private float projectileSize = 0.14f;
        [SerializeField] private float maxRange = 95f;

        private Transform _fpAnchor;
        private Transform _tpAnchor;
        private GameObject _visualRoot;
        private Transform _muzzleTip;
        private Material _projectileMat;
        private Collider _ownerCollider;

        private bool _isEquipped;
        private float _nextShotTime;

        public string ItemId => "arma_destructora";

        public void OnEquip(PlayerInventory inventory, Transform fpAnchor, Transform tpAnchor)
        {
            _fpAnchor = fpAnchor;
            _tpAnchor = tpAnchor;
            _isEquipped = true;
            if (_ownerCollider == null) _ownerCollider = GetComponentInParent<Collider>();
            EnsureVisual();
            if (_visualRoot != null) _visualRoot.SetActive(true);
        }

        public void OnUnequip()
        {
            _isEquipped = false;
            if (_visualRoot != null) _visualRoot.SetActive(false);
        }

        public void TickTool(bool useHeld, Ray aimRay, bool isThirdPerson, bool isHidden)
        {
            if (!_isEquipped) return;
            EnsureVisual();

            if (_visualRoot != null)
            {
                _visualRoot.SetActive(!isHidden);
                Transform anchor = isThirdPerson ? _tpAnchor : _fpAnchor;
                if (anchor != null && _visualRoot.transform.parent != anchor)
                {
                    _visualRoot.transform.SetParent(anchor, false);
                    _visualRoot.transform.localPosition = new Vector3(0.02f, -0.02f, 0.08f);
                    _visualRoot.transform.localRotation = Quaternion.identity;
                    _visualRoot.transform.localScale = Vector3.one * (isThirdPerson ? 0.95f : 0.78f);
                }
            }

            if (!isHidden && useHeld && Time.time >= _nextShotTime)
            {
                Fire(aimRay);
            }
        }

        public void Fire(Ray aimRay)
        {
            _nextShotTime = Time.time + fireRate;
            EnsureVisual();

            Vector3 spawnPos = _muzzleTip != null ? _muzzleTip.position : aimRay.origin + aimRay.direction * 0.8f;
            Vector3 targetPt = aimRay.GetPoint(maxRange);
            if (Physics.Raycast(aimRay, out RaycastHit hit, maxRange, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider == null || !hit.collider.transform.IsChildOf(transform))
                    targetPt = hit.point;
            }
            Vector3 dir = (targetPt - spawnPos).normalized;

            var proj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            proj.name = "FractureBlasterProjectile";
            proj.transform.position = spawnPos;
            proj.transform.localScale = Vector3.one * projectileSize;
            proj.GetComponent<MeshRenderer>().sharedMaterial = _projectileMat;

            var col = proj.GetComponent<Collider>();
            if (_ownerCollider != null && col != null)
                Physics.IgnoreCollision(col, _ownerCollider);

            var rb = proj.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.mass = 0.25f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.linearVelocity = dir * projectileSpeed;

            proj.AddComponent<FractureBlasterProjectile>();
            Destroy(proj, 3.0f);
        }

        private void EnsureVisual()
        {
            if (_visualRoot == null)
                _visualRoot = WeaponVisualBuilder.CreateFractureBlasterVisual(_fpAnchor, "Equipped_FractureBlaster", out _muzzleTip, false);

            if (_projectileMat == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                _projectileMat = new Material(sh);
                _projectileMat.color = new Color(1f, 0.55f, 0.1f);
                if (_projectileMat.HasProperty("_BaseColor")) _projectileMat.SetColor("_BaseColor", new Color(1f, 0.55f, 0.1f));
                if (_projectileMat.HasProperty("_EmissionColor"))
                {
                    _projectileMat.EnableKeyword("_EMISSION");
                    _projectileMat.SetColor("_EmissionColor", new Color(1f, 0.55f, 0.1f) * 2.8f);
                }
            }
        }
    }
}
