using UnityEngine;

namespace FicctModulo236.Interaction.NPC
{
    public enum NpcRole
    {
        Student,
        Professor,
        Scientist,
        Guard,
        Creature
    }

    public enum HumanDefaultBehavior
    {
        StandIdle,
        ObserveArea,
        PatrolWaypoints,
        FollowOnInteract
    }

    /// <summary>
    /// Reusable per-NPC configuration block for humans and creatures.
    /// </summary>
    [System.Serializable]
    public sealed class NpcConfig
    {
        public string displayName = "Estudiante";
        public NpcRole role = NpcRole.Student;
        public HumanDefaultBehavior defaultBehavior = HumanDefaultBehavior.PatrolWaypoints;
        public float maxHealth = 100f;
        public float walkSpeed = 2.2f;
        public float runSpeed = 4.6f;
        public float detectionRadius = 14f;
        public float fleeDistance = 16f;
        public bool canFollowPlayer = false;
        public bool fleeFromDanger = true;
        public bool useFemaleModel = false;
        public Color accentColor = new Color(0.22f, 0.45f, 0.78f, 1f);
        public Vector3[] patrolPoints;
    }
}
