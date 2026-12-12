using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace FicctModulo236.Interaction.NPC
{
    /// <summary>
    /// Configures and bakes a NavMeshSurface covering the campus terrain, roads, plaza,
    /// and all 5 floors + staircases of Módulo 236. Temporarily disables unlocked door and
    /// cage-gate blockers during baking so NavMesh stays continuous through doorways and
    /// NavMeshObstacle carving toggles passage dynamically at runtime.
    /// </summary>
    public sealed class CampusNavMeshSetup : MonoBehaviour
    {
        [SerializeField] private NavMeshSurface surface;

        public NavMeshSurface Surface => surface;

        public NavMeshSurface EnsureAndBake()
        {
            if (surface == null)
                surface = GetComponent<NavMeshSurface>() ?? gameObject.AddComponent<NavMeshSurface>();

            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~0;
            surface.overrideTileSize = true;
            surface.tileSize = 256;
            surface.overrideVoxelSize = true;
            surface.voxelSize = 0.14f;

            var disabledColliders = new List<Collider>();
            var disabledObstacles = new List<NavMeshObstacle>();

            try
            {
                // Keep doorways continuous in baked NavMesh for unlocked doors & alligator cage gate
                foreach (var door in Object.FindObjectsByType<DoorController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (door == null || door.IsLocked) continue;
                    foreach (var col in door.GetComponentsInChildren<Collider>(true))
                    {
                        if (col.enabled) { col.enabled = false; disabledColliders.Add(col); }
                    }
                    foreach (var obs in door.GetComponentsInChildren<NavMeshObstacle>(true))
                    {
                        if (obs.enabled) { obs.enabled = false; disabledObstacles.Add(obs); }
                    }
                }

                foreach (var gate in Object.FindObjectsByType<AlligatorCageGate>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (gate == null) continue;
                    foreach (var col in gate.GetComponentsInChildren<Collider>(true))
                    {
                        if (col.enabled) { col.enabled = false; disabledColliders.Add(col); }
                    }
                    foreach (var obs in gate.GetComponentsInChildren<NavMeshObstacle>(true))
                    {
                        if (obs.enabled) { obs.enabled = false; disabledObstacles.Add(obs); }
                    }
                }

                surface.BuildNavMesh();
            }
            finally
            {
                for (int i = 0; i < disabledColliders.Count; i++)
                    if (disabledColliders[i] != null) disabledColliders[i].enabled = true;
                for (int i = 0; i < disabledObstacles.Count; i++)
                    if (disabledObstacles[i] != null) disabledObstacles[i].enabled = true;
            }

            return surface;
        }
    }
}
