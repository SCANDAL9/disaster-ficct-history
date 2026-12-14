using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using DigitalRuby.LightningBolt;

/// <summary>Individually callable animation actions for the isolated Godzilla demonstration.</summary>
[DisallowMultipleComponent]
public sealed class GodzillaDemoSequence : MonoBehaviour
{
    [Header("Animation")]
    [SerializeField] Animator animator;
    [SerializeField] AnimationClip jumpClip;
    [SerializeField] string idleState = "Idle";
    [SerializeField] string walkState = "Walk";
    [SerializeField] string jumpState = "Jump Attack";
    [SerializeField] bool playDemoOnStart = false;
    [SerializeField] bool enableKeyboardShortcuts = false;

    [Header("Scale and staging")]
    [SerializeField] Transform landingMarker;
    [SerializeField] Transform beamTarget;
    [SerializeField] Vector3 startPosition;
    [SerializeField] Quaternion startRotation = Quaternion.identity;
    [SerializeField] float rootHeightOffset = 8f;
    [SerializeField] float jumpArcHeight = 3.5f;
    [SerializeField] float walkSpeed = 2.2f;
    [SerializeField] float landingTimeSeconds = 3.8f;

    [Header("Energy presentation only; no building damage")]
    [SerializeField] Light dorsalGlow;
    [SerializeField] Renderer[] emissiveRenderers;
    [SerializeField] LineRenderer beam;
    [SerializeField] Transform mouth;
    [SerializeField] Color energyColor = new Color(.08f, .55f, 1f, 1f);

    [Header("Integration hook")]
    [Tooltip("Raised once when the supplied jump animation reaches its touchdown cue.")]
    public UnityEvent onLanding = new UnityEvent();

    public event Action LandingCue;

    enum Gesture { None, Roar, Charge, Beam }
    AnimatorStateInfo currentState;
    Transform spine;
    Transform chest;
    Transform neck;
    Transform head;
    Transform leftUpperArm;
    Transform rightUpperArm;
    Transform leftLowerArm;
    Transform rightLowerArm;
    MaterialPropertyBlock propertyBlock;
    Coroutine activeRoutine;
    Coroutine demoRoutine;
    Gesture gesture;
    float gestureWeight;
    float glow;
    float desiredGlow;
    float chargeWave;
    float beamTimeRemaining;
    bool beamStopRequested;
    bool jumping;
    float jumpElapsed;
    Vector3 jumpStart;
    Vector3 jumpEnd;
    float jumpDuration;
    float normalizedStateTime;
    LineRenderer beamCore;
    Light beamMouthLight;
    Light beamImpactLight;
    Material beamOuterMat;
    Material beamCoreMat;
    LightningBoltScript[] beamLightningArcs;
    Material beamLightningMat;
    Renderer[] dorsalPlateRenderers;
    Material[] dorsalPlateMaterials;
    Light[] dorsalPlateLights;
    Renderer[] eyeGlowRenderers;
    Material eyeGlowMat;
    Light eyeGlowLight;
    bool dorsalAndEyeRigBuilt;

    public float LandingTimeSeconds => jumpClip ? jumpClip.length : landingTimeSeconds;
    public bool IsJumping => jumping;
    public bool IsActionRunning => activeRoutine != null;
    public bool IsFiringBeam => beamTimeRemaining > 0f && beam != null && beam.enabled;
    public Vector3 BeamOriginWorld => mouth ? mouth.position : (head ? head.position : transform.position + Vector3.up * 15f);

    public void SetBeamTarget(Transform target) => beamTarget = target;
    public void SetMouth(Transform mouthOrigin) => mouth = mouthOrigin;
    public void SetPlayDemoOnStart(bool enabled) => playDemoOnStart = enabled;

    void Awake()
    {
        if (!animator) animator = GetComponent<Animator>();
        if (!animator) animator = GetComponentInChildren<Animator>();
        spine = Bone(HumanBodyBones.Spine);
        chest = Bone(HumanBodyBones.Chest);
        neck = Bone(HumanBodyBones.Neck);
        head = Bone(HumanBodyBones.Head);
        leftUpperArm = Bone(HumanBodyBones.LeftUpperArm);
        rightUpperArm = Bone(HumanBodyBones.RightUpperArm);
        leftLowerArm = Bone(HumanBodyBones.LeftLowerArm);
        rightLowerArm = Bone(HumanBodyBones.RightLowerArm);
        if (!mouth) mouth = head;
        propertyBlock = new MaterialPropertyBlock();
        if (emissiveRenderers == null || emissiveRenderers.Length == 0)
            emissiveRenderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);
        if (emissiveRenderers != null)
        {
            foreach (var r in emissiveRenderers)
            {
                if (!r) continue;
                foreach (var mat in r.sharedMaterials)
                {
                    if (!mat) continue;
                    mat.EnableKeyword("_EMISSION");
                    if (mat.HasProperty("_EmissionColor") && mat.GetColor("_EmissionColor") == Color.black)
                        mat.SetColor("_EmissionColor", Color.black);
                }
            }
        }
        if (jumpClip) landingTimeSeconds = jumpClip.length;
    }

    void Start()
    {
        if (!animator || !animator.avatar || !animator.avatar.isValid)
        {
            Debug.LogError("Godzilla demo requires a valid Humanoid Avatar and Animator Controller.", this);
            enabled = false;
            return;
        }

        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        PlayIdle();
        if (playDemoOnStart) demoRoutine = StartCoroutine(DemoRoutine());
    }

    void Update()
    {
        if (enableKeyboardShortcuts)
        {
            if (Input.GetKeyDown(KeyCode.P)) PlayDemo();
            if (Input.GetKeyDown(KeyCode.Alpha1)) PlayIdle();
            if (Input.GetKeyDown(KeyCode.Alpha2)) WalkForward(6f);
            if (Input.GetKeyDown(KeyCode.Alpha3)) TurnTowards(beamTarget ? beamTarget.position : transform.position + transform.forward);
            if (Input.GetKeyDown(KeyCode.Alpha4)) Roar();
            if (Input.GetKeyDown(KeyCode.Alpha5)) JumpToRoof();
            if (Input.GetKeyDown(KeyCode.Alpha6)) ChargeEnergy();
            if (Input.GetKeyDown(KeyCode.Alpha7)) FireBeam();
            if (Input.GetKeyDown(KeyCode.R)) ResetDemo();
        }

        if (animator && !jumping)
        {
            currentState = animator.GetCurrentAnimatorStateInfo(0);
            normalizedStateTime = currentState.normalizedTime;
        }

        glow = Mathf.MoveTowards(glow, desiredGlow, Time.deltaTime * 3.5f);
        UpdateDorsalAndEyeGlowVisuals();
        if (dorsalGlow) dorsalGlow.intensity = glow * 7.5f;
        if (emissiveRenderers != null)
        {
            Color emission = Color.Lerp(Color.black, energyColor * 4.5f, glow);
            foreach (var renderer in emissiveRenderers)
            {
                if (!renderer) continue;
                renderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor("_EmissionColor", emission);
                renderer.SetPropertyBlock(propertyBlock);
            }
        }
        if (beamTimeRemaining > 0f)
        {
            beamTimeRemaining -= Time.deltaTime;
            UpdateBeam();
            if (beam && beamTimeRemaining <= 0f) beam.enabled = false;
        }
    }

    void LateUpdate()
    {
        if (gesture == Gesture.None)
        {
            if (animator != null && animator.GetCurrentAnimatorStateInfo(0).IsName(walkState))
            {
                // Heavy kaiju walk lumber: alternating roll & head/arm weight synced to 0.78s stride
                float stride = Time.time * (Mathf.PI / 0.78f);
                float roll = Mathf.Sin(stride);
                float bob = Mathf.Abs(Mathf.Cos(stride));
                ApplyOffset(spine, new Vector3(4f + bob * 4f, roll * 5f, roll * 6f));
                ApplyOffset(chest, new Vector3(3f + bob * 3f, roll * 4f, -roll * 4f));
                ApplyOffset(neck, new Vector3(-4f + bob * 3f, -roll * 3f, 0f));
                ApplyOffset(head, new Vector3(-3f + bob * 2f, -roll * 4f, 0f));
                ApplyOffset(leftUpperArm, new Vector3(roll * 8f, 0f, -12f));
                ApplyOffset(rightUpperArm, new Vector3(-roll * 8f, 0f, 12f));
            }
            return;
        }
        if (gestureWeight <= .001f) return;

        float pulse = 1f;
        if (gesture == Gesture.Roar)
            pulse = Mathf.Lerp(.84f, 1f, Mathf.Clamp01(Mathf.Sin(Time.time * 5f) * .5f + .5f));
        ApplyOffset(spine, new Vector3(gesture == Gesture.Charge ? -9f : -12f, 0f, 0f) * gestureWeight * pulse);
        ApplyOffset(chest, new Vector3(gesture == Gesture.Charge ? -5f : -8f, 0f, 0f) * gestureWeight * pulse);
        ApplyOffset(neck, new Vector3(gesture == Gesture.Beam ? 12f : 14f, 0f, 0f) * gestureWeight * pulse);
        ApplyOffset(head, new Vector3(gesture == Gesture.Beam ? 8f : 18f, 0f, 0f) * gestureWeight * pulse);
        ApplyOffset(leftUpperArm, new Vector3(-5f, 0f, -14f) * gestureWeight);
        ApplyOffset(rightUpperArm, new Vector3(-5f, 0f, 14f) * gestureWeight);
        ApplyOffset(leftLowerArm, new Vector3(0f, 0f, -8f) * gestureWeight);
        ApplyOffset(rightLowerArm, new Vector3(0f, 0f, 8f) * gestureWeight);
    }

    Transform Bone(HumanBodyBones bone)
    {
        return animator && animator.avatar && animator.avatar.isHuman ? animator.GetBoneTransform(bone) : null;
    }

    static void ApplyOffset(Transform bone, Vector3 euler)
    {
        if (bone) bone.localRotation = bone.localRotation * Quaternion.Euler(euler);
    }

    public void PlayDemo()
    {
        if (demoRoutine != null) StopCoroutine(demoRoutine);
        StopAction();
        demoRoutine = StartCoroutine(DemoRoutine());
    }

    public void PlayIdle()
    {
        StopAction();
        PlayState(idleState, .22f);
        desiredGlow = 0f;
    }

    public void WalkForward(float distance = 6f)
    {
        StartAction(WalkRoutine(transform.position + transform.forward * Mathf.Max(.1f, distance)));
    }

    public void TurnTowards(Vector3 worldPosition)
    {
        StartAction(TurnRoutine(worldPosition));
    }

    /// <summary>
    /// Smoothly rotates Godzilla on the horizontal plane without cancelling active actions/beams.
    /// </summary>
    public void RotateTowardsSmooth(Vector3 worldPosition, float maxDegreesPerSec = 95f)
    {
        Vector3 dir = worldPosition - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude <= 0.001f) return;
        Quaternion targetRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, maxDegreesPerSec * Time.deltaTime);
    }

    public void ExtendBeamIfActive(float minRemainingSeconds)
    {
        if (IsFiringBeam && !beamStopRequested)
            beamTimeRemaining = Mathf.Max(beamTimeRemaining, minRemainingSeconds);
    }

    public void StopBeamEarly()
    {
        beamStopRequested = true;
        beamTimeRemaining = 0f;
    }

    public void Roar()
    {
        StopAction();
        PlayState(idleState, .18f);
        activeRoutine = StartCoroutine(GestureRoutine(Gesture.Roar, 2.3f));
    }

    public void ChargeEnergy()
    {
        StopAction();
        PlayState(idleState, .18f);
        activeRoutine = StartCoroutine(ChargeRoutine(2.1f));
    }

    public void FireBeam() => FireBeam(1.2f);

    public void FireBeam(float duration)
    {
        if (!beamTarget)
        {
            Debug.LogWarning("Godzilla demo has no beam target assigned.", this);
            return;
        }
        StopAction();
        PlayState(idleState, .18f);
        activeRoutine = StartCoroutine(BeamRoutine(Mathf.Max(0.2f, duration)));
    }

    /// <summary>Plays the imported jump unchanged and moves the actor to the roof marker.</summary>
    public void JumpToRoof()
    {
        if (!landingMarker || !jumpClip)
        {
            Debug.LogWarning("Godzilla jump needs the supplied clip and a roof landing marker.", this);
            return;
        }
        StartAction(JumpRoutine());
    }

    public void JumpToWorldPoint(Vector3 worldLanding, float arcHeight = 12f)
    {
        if (!jumpClip)
        {
            Debug.LogWarning("Godzilla jump needs the supplied jumpClip.", this);
            return;
        }
        StartAction(JumpToPointRoutine(worldLanding, arcHeight));
    }

    public void ResetDemo()
    {
        StopAction();
        jumping = false;
        desiredGlow = 0f;
        glow = 0f;
        beamTimeRemaining = 0f;
        if (beam) beam.enabled = false;
        if (beamCore) beamCore.enabled = false;
        if (beamMouthLight) beamMouthLight.enabled = false;
        if (beamImpactLight) beamImpactLight.enabled = false;
        SetBeamLightningActive(false);
        if (animator) animator.speed = 1f;
        transform.SetPositionAndRotation(startPosition, startRotation);
        if (demoRoutine != null) StopCoroutine(demoRoutine);
        demoRoutine = null;
        PlayState(idleState, .1f);
    }

    public void SwitchReviewCamera()
    {
        var overview = GameObject.Find("Godzilla overview camera");
        var angle = GameObject.Find("Godzilla three-quarter camera");
        if (!overview || !angle) return;
        var first = overview.GetComponent<Camera>();
        var second = angle.GetComponent<Camera>();
        bool showFirst = !first.enabled;
        first.enabled = showFirst;
        second.enabled = !showFirst;
        first.tag = showFirst ? "MainCamera" : "Untagged";
        second.tag = showFirst ? "Untagged" : "MainCamera";
    }

    IEnumerator DemoRoutine()
    {
        PlayIdle();
        yield return new WaitForSeconds(1.4f);
        TurnTowards(beamTarget ? beamTarget.position : transform.position + transform.forward);
        yield return new WaitForSeconds(1.5f);
        Roar();
        yield return new WaitForSeconds(2.4f);
        ChargeEnergy();
        yield return new WaitForSeconds(2.2f);
        FireBeam();
        yield return new WaitForSeconds(1.5f);
        WalkForward(4.5f);
        yield return new WaitForSeconds(3f);
        JumpToRoof();
        yield return new WaitForSeconds(LandingTimeSeconds + .25f);
        PlayIdle();
        demoRoutine = null;
    }

    IEnumerator WalkRoutine(Vector3 destination)
    {
        gesture = Gesture.None;
        PlayState(walkState, .22f);
        while (Vector3.Distance(new Vector3(transform.position.x, 0f, transform.position.z),
                   new Vector3(destination.x, 0f, destination.z)) > .08f)
        {
            Vector3 direction = destination - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > .001f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(direction.normalized, Vector3.up), 70f * Time.deltaTime);
                transform.position = Vector3.MoveTowards(transform.position, destination, walkSpeed * Time.deltaTime);
            }
            yield return null;
        }
        PlayState(idleState, .22f);
        activeRoutine = null;
    }

    IEnumerator TurnRoutine(Vector3 target)
    {
        gesture = Gesture.None;
        PlayState(walkState, .12f);
        Vector3 direction = target - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude > .001f)
        {
            Quaternion destination = Quaternion.LookRotation(direction.normalized, Vector3.up);
            while (Quaternion.Angle(transform.rotation, destination) > 1.2f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, destination, 52f * Time.deltaTime);
                yield return null;
            }
            transform.rotation = destination;
        }
        PlayState(idleState, .2f);
        activeRoutine = null;
    }

    IEnumerator JumpRoutine()
    {
        gesture = Gesture.None;
        jumping = true;
        jumpStart = transform.position;
        jumpEnd = landingMarker.position + Vector3.up * rootHeightOffset;
        jumpDuration = Mathf.Max(.1f, jumpClip.length);
        landingTimeSeconds = jumpDuration;
        jumpElapsed = 0f;

        Vector3 direction = jumpEnd - jumpStart;
        direction.y = 0f;
        if (direction.sqrMagnitude > .001f)
            transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);

        PlayState(jumpState, .12f);
        while (jumpElapsed < jumpDuration)
        {
            jumpElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(jumpElapsed / jumpDuration);
            float eased = t * t * (3f - 2f * t);
            Vector3 position = Vector3.Lerp(jumpStart, jumpEnd, eased);
            position.y += Mathf.Sin(t * Mathf.PI) * jumpArcHeight;
            transform.position = position;
            yield return null;
        }

        transform.position = jumpEnd;
        jumping = false;
        Debug.Log("GODZILLA_LANDING_CUE time=" + jumpDuration.ToString("F3") +
                  " position=" + landingMarker.position.ToString("F2"), this);
        onLanding?.Invoke();
        LandingCue?.Invoke();
        PlayState(idleState, .18f);
        activeRoutine = null;
    }

    IEnumerator JumpToPointRoutine(Vector3 worldLanding, float arcHeight)
    {
        gesture = Gesture.None;
        jumping = true;
        jumpStart = transform.position;
        jumpEnd = worldLanding;
        jumpDuration = Mathf.Max(.1f, jumpClip.length);
        landingTimeSeconds = jumpDuration;
        jumpElapsed = 0f;

        Vector3 direction = jumpEnd - jumpStart;
        direction.y = 0f;
        if (direction.sqrMagnitude > .001f)
            transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);

        if (animator) animator.speed = 1f;
        PlayState(jumpState, .12f);
        while (jumpElapsed < jumpDuration)
        {
            jumpElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(jumpElapsed / jumpDuration);
            float eased = t * t * (3f - 2f * t);
            Vector3 position = Vector3.Lerp(jumpStart, jumpEnd, eased);
            position.y += Mathf.Sin(t * Mathf.PI) * arcHeight;
            transform.position = position;
            yield return null;
        }

        transform.position = jumpEnd;
        jumping = false;
        onLanding?.Invoke();
        LandingCue?.Invoke();
        PlayState(idleState, .18f);
        activeRoutine = null;
    }

    IEnumerator GestureRoutine(Gesture action, float duration)
    {
        gesture = action;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float fadeIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / .32f));
            float fadeOut = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01((t - (duration - .35f)) / .35f));
            gestureWeight = Mathf.Min(fadeIn, fadeOut);
            yield return null;
        }
        gestureWeight = 0f;
        gesture = Gesture.None;
        activeRoutine = null;
    }

    IEnumerator ChargeRoutine(float duration)
    {
        EnsureDorsalAndEyeGlowRig();
        gesture = Gesture.Charge;
        desiredGlow = 1f;
        chargeWave = 0f;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            chargeWave = Mathf.Clamp01(t / Mathf.Max(0.1f, duration));
            gestureWeight = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / .7f));
            yield return null;
        }
        chargeWave = 1f;
        gestureWeight = 1f;
        activeRoutine = null;
    }

    IEnumerator BeamRoutine(float duration)
    {
        EnsureKamehamehaVisuals();
        EnsureDorsalAndEyeGlowRig();
        gesture = Gesture.Beam;
        desiredGlow = 1f;
        chargeWave = 1f;
        gestureWeight = 1f;
        beamStopRequested = false;
        beamTimeRemaining = duration;
        if (beam) beam.enabled = true;
        if (beamCore) beamCore.enabled = true;
        if (beamMouthLight) beamMouthLight.enabled = true;
        if (beamImpactLight) beamImpactLight.enabled = true;
        SetBeamLightningActive(true);
        while (beamTimeRemaining > 0f && !beamStopRequested)
        {
            yield return null;
        }
        beamTimeRemaining = 0f;
        if (beam) beam.enabled = false;
        if (beamCore) beamCore.enabled = false;
        if (beamMouthLight) beamMouthLight.enabled = false;
        if (beamImpactLight) beamImpactLight.enabled = false;
        SetBeamLightningActive(false);
        if (animator) animator.speed = 1f;
        gestureWeight = 0f;
        gesture = Gesture.None;
        desiredGlow = 0f;
        chargeWave = 0f;
        activeRoutine = null;
    }

    void EnsureDorsalAndEyeGlowRig()
    {
        if (dorsalAndEyeRigBuilt) return;
        dorsalAndEyeRigBuilt = true;

        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
        Transform[] dorsalLightBones =
        {
            spine,
            Bone(HumanBodyBones.UpperChest) ?? chest,
            neck
        };
        float[] backOffsets = { 1.20f, 1.10f, 0.85f };
        float[] upOffsets   = { 0.25f, 0.20f, 0.15f };

        dorsalPlateRenderers = Array.Empty<Renderer>();
        dorsalPlateMaterials = Array.Empty<Material>();
        var lightList = new System.Collections.Generic.List<Light>();

        for (int i = 0; i < dorsalLightBones.Length; i++)
        {
            Transform b = dorsalLightBones[i];
            if (!b) continue;

            var lGo = new GameObject($"GodzillaDorsalPointLight_{i}");
            lGo.transform.SetParent(b, false);
            Vector3 worldPos = b.position - transform.forward * backOffsets[i] + Vector3.up * upOffsets[i];
            lGo.transform.localPosition = b.InverseTransformPoint(worldPos);
            var l = lGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.18f, 0.78f, 1f);
            l.range = 20f;
            l.intensity = 0f;
            l.enabled = false;
            lightList.Add(l);
        }
        dorsalPlateLights = lightList.ToArray();

        if (head)
        {
            float invH = 1f / Mathf.Max(0.01f, head.lossyScale.x);
            eyeGlowMat = new Material(unlit) { name = "GodzillaEyeGlowMat" };
            if (eyeGlowMat.HasProperty("_BaseColor")) eyeGlowMat.SetColor("_BaseColor", new Color(0.35f, 2.4f, 6.5f, 1f));

            Vector3 headFwd = transform.forward;
            headFwd.y = 0f;
            headFwd = headFwd.sqrMagnitude > 0.001f ? headFwd.normalized : Vector3.forward;
            Vector3 headRight = Vector3.Cross(Vector3.up, headFwd).normalized;

            Vector3 eyeBaseWorld = head.position + headFwd * 2.48f + Vector3.up * 0.94f;
            eyeGlowRenderers = new Renderer[2];
            for (int side = 0; side < 2; side++)
            {
                float xSign = side == 0 ? -1f : 1f;
                var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                eye.name = side == 0 ? "GodzillaEyeGlow_L" : "GodzillaEyeGlow_R";
                var col = eye.GetComponent<Collider>();
                if (col) Destroy(col);
                eye.transform.SetParent(head, false);
                eye.transform.localPosition = head.InverseTransformPoint(eyeBaseWorld + headRight * (xSign * 0.54f));
                eye.transform.localScale = Vector3.one * (0.12f * invH);

                var r = eye.GetComponent<Renderer>();
                r.sharedMaterial = eyeGlowMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.enabled = false;
                eyeGlowRenderers[side] = r;
            }

            var elGo = new GameObject("GodzillaEyeLight");
            elGo.transform.SetParent(head, false);
            elGo.transform.localPosition = head.InverseTransformPoint(eyeBaseWorld + headFwd * 0.25f);
            eyeGlowLight = elGo.AddComponent<Light>();
            eyeGlowLight.type = LightType.Point;
            eyeGlowLight.color = new Color(0.25f, 0.85f, 1f);
            eyeGlowLight.range = 8f;
            eyeGlowLight.intensity = 0f;
            eyeGlowLight.enabled = false;
        }
    }

    void UpdateDorsalAndEyeGlowVisuals()
    {
        if (!dorsalAndEyeRigBuilt) return;

        bool active = glow > 0.02f || desiredGlow > 0.02f;
        float pulse = 0.88f + 0.12f * Mathf.Sin(Time.time * 16f);
        float progress = desiredGlow > 0.5f ? Mathf.Max(chargeWave, glow) : glow;

        if (dorsalPlateRenderers != null)
        {
            int count = dorsalPlateRenderers.Length;
            for (int i = 0; i < count; i++)
            {
                var r = dorsalPlateRenderers[i];
                var mat = dorsalPlateMaterials[i];
                if (!r || !mat) continue;

                // Sequential ignition from lower spine (i=0) up to neck/head (i=5)
                float threshold = (float)i / Mathf.Max(1, count);
                float plateWeight = active ? Mathf.Clamp01((progress - threshold * 0.72f) / 0.28f) * glow : 0f;
                if (gesture == Gesture.Beam) plateWeight = glow;

                r.enabled = plateWeight > 0.03f;
                if (r.enabled && mat.HasProperty("_BaseColor"))
                {
                    Color hdrBlue = Color.Lerp(new Color(0.08f, 0.35f, 1.2f, 1f), new Color(0.30f, 2.2f, 6.5f, 1f), plateWeight) * pulse;
                    mat.SetColor("_BaseColor", hdrBlue);
                }
            }
        }

        if (dorsalPlateLights != null)
        {
            for (int i = 0; i < dorsalPlateLights.Length; i++)
            {
                var l = dorsalPlateLights[i];
                if (!l) continue;
                float lw = glow * progress * pulse;
                l.enabled = lw > 0.04f;
                l.intensity = lw * 22f;
            }
        }

        float eyeWeight = active ? Mathf.Clamp01((progress - 0.35f) / 0.45f) * glow : 0f;
        if (gesture == Gesture.Beam) eyeWeight = glow;
        if (eyeGlowRenderers != null)
        {
            for (int i = 0; i < eyeGlowRenderers.Length; i++)
            {
                if (eyeGlowRenderers[i]) eyeGlowRenderers[i].enabled = eyeWeight > 0.03f;
            }
        }
        if (eyeGlowMat && eyeGlowMat.HasProperty("_BaseColor"))
            eyeGlowMat.SetColor("_BaseColor", new Color(0.35f, 2.3f, 6.5f, 1f) * Mathf.Max(0.15f, eyeWeight) * pulse);
        if (eyeGlowLight)
        {
            eyeGlowLight.enabled = eyeWeight > 0.04f;
            eyeGlowLight.intensity = eyeWeight * 10f * pulse;
        }
    }

    void EnsureKamehamehaVisuals()
    {
        if (!beam) return;
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");

        if (!beamOuterMat)
        {
            beamOuterMat = new Material(unlit) { name = "Kamehameha_OuterBlue" };
            if (beamOuterMat.HasProperty("_Surface")) beamOuterMat.SetFloat("_Surface", 1f);
            if (beamOuterMat.HasProperty("_Blend")) beamOuterMat.SetFloat("_Blend", 2f);
            if (beamOuterMat.HasProperty("_BaseColor")) beamOuterMat.SetColor("_BaseColor", new Color(0.20f, 1.45f, 4.2f, 0.95f));
            beamOuterMat.renderQueue = 3100;
            beam.sharedMaterial = beamOuterMat;
        }

        if (!beamCore)
        {
            var coreGo = new GameObject("AtomicBeamCore");
            coreGo.transform.SetParent(beam.transform, false);
            beamCore = coreGo.AddComponent<LineRenderer>();
            beamCore.useWorldSpace = true;
            beamCore.enabled = false;
            beamCore.numCapVertices = 6;
            beamCore.numCornerVertices = 4;
            beamCoreMat = new Material(unlit) { name = "Kamehameha_InnerCore" };
            if (beamCoreMat.HasProperty("_BaseColor")) beamCoreMat.SetColor("_BaseColor", new Color(1.8f, 3.6f, 5.5f, 1f));
            beamCoreMat.renderQueue = 3105;
            beamCore.sharedMaterial = beamCoreMat;
            beamCore.startColor = new Color(1.5f, 3.2f, 5.0f, 1f);
            beamCore.endColor = new Color(0.8f, 2.5f, 5.0f, 0.95f);
        }

        if (!beamMouthLight)
        {
            var mlGo = new GameObject("BeamMouthFlash");
            mlGo.transform.SetParent(beam.transform, false);
            beamMouthLight = mlGo.AddComponent<Light>();
            beamMouthLight.type = LightType.Point;
            beamMouthLight.color = new Color(0.25f, 0.80f, 1f);
            beamMouthLight.range = 38f;
            beamMouthLight.enabled = false;
        }

        if (!beamImpactLight)
        {
            var ilGo = new GameObject("BeamImpactFlash");
            ilGo.transform.SetParent(beam.transform, false);
            beamImpactLight = ilGo.AddComponent<Light>();
            beamImpactLight.type = LightType.Point;
            beamImpactLight.color = new Color(0.35f, 0.88f, 1f);
            beamImpactLight.range = 42f;
            beamImpactLight.enabled = false;
        }

        if (beamLightningArcs == null)
        {
            Shader pUnlit = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            beamLightningMat = new Material(pUnlit) { name = "Kamehameha_Lightning_URP" };
            if (beamLightningMat.HasProperty("_Surface")) beamLightningMat.SetFloat("_Surface", 1f);
            if (beamLightningMat.HasProperty("_Blend")) beamLightningMat.SetFloat("_Blend", 2f);
            if (beamLightningMat.HasProperty("_BaseColor")) beamLightningMat.SetColor("_BaseColor", new Color(0.55f, 2.2f, 5.0f, 1f));
            beamLightningMat.renderQueue = 3110;

            beamLightningArcs = new LightningBoltScript[2];
            for (int i = 0; i < beamLightningArcs.Length; i++)
            {
                var arcGo = new GameObject($"BeamLightningArc_{i}");
                arcGo.transform.SetParent(beam.transform, false);
                var lr = arcGo.AddComponent<LineRenderer>();
                lr.useWorldSpace = true;
                lr.sharedMaterial = beamLightningMat;
                lr.startWidth = 0.55f;
                lr.endWidth = 0.85f;
                lr.startColor = new Color(0.75f, 0.95f, 1f, 1f);
                lr.endColor = new Color(0.20f, 0.70f, 1f, 0.9f);
                lr.enabled = false;

                var bolt = arcGo.AddComponent<LightningBoltScript>();
                bolt.Generations = 6;
                bolt.Duration = 0.06f;
                bolt.ChaosFactor = 0.22f;
                bolt.ManualMode = false;
                bolt.enabled = false;
                beamLightningArcs[i] = bolt;
            }
        }
    }

    void SetBeamLightningActive(bool active)
    {
        if (beamLightningArcs == null) return;
        for (int i = 0; i < beamLightningArcs.Length; i++)
        {
            var b = beamLightningArcs[i];
            if (!b) continue;
            b.enabled = active;
            var lr = b.GetComponent<LineRenderer>();
            if (lr) lr.enabled = active;
        }
    }

    void UpdateBeam()
    {
        if (!beam || !beamTarget) return;
        EnsureKamehamehaVisuals();
        Vector3 origin = mouth ? mouth.position : transform.position + Vector3.up * 15f;
        Vector3 target = beamTarget.position;
        Vector3 dir = (target - origin);
        Vector3 right = Vector3.Cross(dir.normalized, Vector3.up);
        if (right.sqrMagnitude < 0.01f) right = transform.right;
        right.Normalize();
        Vector3 up = Vector3.Cross(right, dir.normalized).normalized;

        const int segs = 12;
        beam.positionCount = segs;
        if (beamCore) beamCore.positionCount = segs;

        float t = Time.time;
        float flicker = 0.80f + 0.28f * Mathf.Sin(t * 52f) + 0.18f * Mathf.Cos(t * 31f);

        for (int i = 0; i < segs; i++)
        {
            float u = i / (float)(segs - 1);
            float envelope = Mathf.Sin(u * Mathf.PI);
            float waveX = Mathf.Sin(t * 38f + u * 11f) * 0.35f * envelope;
            float waveY = Mathf.Cos(t * 44f + u * 9f) * 0.35f * envelope;
            Vector3 p = Vector3.Lerp(origin, target, u) + right * waveX + up * waveY;
            beam.SetPosition(i, p);
            if (beamCore) beamCore.SetPosition(i, p);
        }

        beam.startWidth = 1.05f * flicker;
        beam.endWidth = 2.25f * flicker;
        beam.startColor = new Color(0.35f, 1.5f, 4.5f, 0.98f);
        beam.endColor = new Color(0.10f, 0.85f, 3.8f, 0.88f);

        if (beamCore)
        {
            float coreFlicker = 0.85f + 0.25f * Mathf.Sin(t * 64f);
            beamCore.startWidth = 0.42f * coreFlicker;
            beamCore.endWidth = 0.92f * coreFlicker;
        }

        if (beamMouthLight)
        {
            beamMouthLight.transform.position = origin;
            beamMouthLight.intensity = 18f * flicker;
        }
        if (beamImpactLight)
        {
            beamImpactLight.transform.position = target;
            beamImpactLight.intensity = 26f * flicker;
        }

        if (beamLightningArcs != null)
        {
            for (int i = 0; i < beamLightningArcs.Length; i++)
            {
                var b = beamLightningArcs[i];
                if (!b) continue;
                Vector3 jitter = (right * Mathf.Sin(t * 27f + i * 2.1f) + up * Mathf.Cos(t * 31f + i * 1.7f)) * 0.55f;
                b.StartPosition = origin;
                b.EndPosition = target + jitter;
            }
        }
    }

    void StartAction(IEnumerator action)
    {
        StopAction();
        activeRoutine = StartCoroutine(action);
    }

    void StopAction()
    {
        if (activeRoutine != null) StopCoroutine(activeRoutine);
        activeRoutine = null;
        if (beam) beam.enabled = false;
        if (beamCore) beamCore.enabled = false;
        if (beamMouthLight) beamMouthLight.enabled = false;
        if (beamImpactLight) beamImpactLight.enabled = false;
        SetBeamLightningActive(false);
        if (animator) animator.speed = 1f;
        beamTimeRemaining = 0f;
        jumping = false;
        gesture = Gesture.None;
        gestureWeight = 0f;
    }

    void PlayState(string state, float transition)
    {
        if (!animator || string.IsNullOrEmpty(state)) return;
        animator.CrossFade(Animator.StringToHash(state), transition, 0, 0f);
    }
}
