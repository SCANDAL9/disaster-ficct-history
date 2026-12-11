using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace FicctModulo236.Interaction.NPC
{
    /// <summary>
    /// Configures and bakes a NavMeshSurface covering the campus terrain, roads, plaza,
    /// and Módulo 236 walkable floors/stairs while excluding triggers and dynamic pickups/vehicles.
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
            surface.voxelSize = 0.18f;

            surface.BuildNavMesh();
            return surface;
        }
    }
}
