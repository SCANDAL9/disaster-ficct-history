using UnityEngine;

namespace FicctModulo236.Interaction.NPC
{
    public enum NpcRole
    {
        Student,
        Professor,
        Scientist,
        Guard,
        Creature,
        Dean
    }

    public enum HumanDefaultBehavior
    {
        StandIdle,
        ObserveArea,
        PatrolWaypoints,
        FollowOnInteract
    }

    /// <summary>
    /// Reusable per-NPC configuration block for humans and creatures, including
    /// role color tinting, starting floor, alert behavior, and rescue score points.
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
        public bool canFollowPlayer = true;
        public bool fleeFromDanger = true;
        public bool useFemaleModel = false;
        public int startFloor = 0;
        public int rescuePoints = 100;
        public bool crouchOnAlert = false;
        public Color accentColor = new Color(0.22f, 0.45f, 0.78f, 1f);
        public Color secondaryColor = new Color(0.18f, 0.20f, 0.24f, 1f);
        public Vector3[] patrolPoints;
    }
}
