using System;
using UnityEngine;

/// <summary>Builds a small procedural tail chain for the isolated Godzilla rig.</summary>
[DisallowMultipleComponent]
public sealed class GodzillaTailRig : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] Transform[] joints = Array.Empty<Transform>();
    [SerializeField, Range(1f, 30f)] float idleSwayDegrees = 8f;
    [SerializeField, Range(1f, 40f)] float walkSwayDegrees = 17f;
    [SerializeField, Range(1f, 45f)] float jumpSwayDegrees = 22f;

    Quaternion[] restRotations;

    public void Configure(Animator sourceAnimator, Transform[] tailJoints)
    {
        animator = sourceAnimator;
        joints = tailJoints ?? Array.Empty<Transform>();
        CacheRestRotations();
    }

    void Awake() => CacheRestRotations();

    public void CacheRestRotations()
    {
        if (joints == null) return;
        restRotations = new Quaternion[joints.Length];
        for (int i = 0; i < joints.Length; i++)
            restRotations[i] = joints[i] ? joints[i].localRotation : Quaternion.identity;
    }

    void LateUpdate()
    {
        if (!animator || joints == null || restRotations == null || joints.Length == 0) return;

        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        bool walking = state.IsName("Walk");
        bool jumping = state.IsName("Jump Attack");
        float amplitude = jumping ? jumpSwayDegrees : walking ? walkSwayDegrees : idleSwayDegrees;
        float frequency = jumping ? 2.1f : walking ? 2.5f : .72f;
        float liftAmplitude = jumping ? 10f : walking ? 5f : 2.5f;

        for (int i = 0; i < joints.Length; i++)
        {
            if (!joints[i]) continue;
            float progress = (i + 1f) / joints.Length;
            float phase = Time.time * frequency - i * .48f;
            float yaw = Mathf.Sin(phase) * amplitude * progress;
            float pitch = Mathf.Sin(phase * .72f - .3f) * liftAmplitude * progress;
            joints[i].localRotation = restRotations[i] * Quaternion.Euler(pitch, yaw, 0f);
        }
    }
}
