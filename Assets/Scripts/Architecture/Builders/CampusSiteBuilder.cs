using System.Collections.Generic;
using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Rebuilds the established campus surroundings, then adds the mapped environment
    /// only in areas not occupied by M236 or those existing features.
    /// </summary>
    public sealed partial class CampusSiteBuilder
    {
        private readonly MaterialLibrary _mats;
        private readonly VehicleModelBuilder _vehicleBuilder;
        private readonly CampusPropsBuilder _propsBuilder;
        private readonly CampusFoliageBuilder _foliageBuilder;
        private readonly SurroundingBuildingsBuilder _buildingsBuilder;

        public CampusSiteBuilder(MaterialLibrary mats)
        {
            _mats = mats;
            _vehicleBuilder = new VehicleModelBuilder(mats);
            _propsBuilder = new CampusPropsBuilder(mats);
            _foliageBuilder = new CampusFoliageBuilder(mats);
            _buildingsBuilder = new SurroundingBuildingsBuilder(mats, _vehicleBuilder);
        }

        public GameObject Build(Transform parent, Transform worldRoot = null)
        {
            Transform envRoot = worldRoot != null ? worldRoot : parent;
            GameObject site = MeshHelper.CreateGroup("CampusSite", parent);

            BuildGroundPlanes(site.transform, envRoot);
            BuildCoveredWalkway(site.transform);
            BuildOutdoorStudyArea(site.transform);
            _buildingsBuilder.BuildRearPlazaAndSportsCourt(site.transform);
            BuildParkingAndVehicles(site.transform);
            BuildLandscapingAndTrees(site.transform);

            if (worldRoot == null)
            {
                var protectedBounds = GetProtectedBounds(envRoot);
                new CampusEnvironmentBuilder(_mats, protectedBounds).Build(site.transform);
            }
            return site;
        }

        public void BuildEnvironment(Transform worldRoot)
        {
            var protectedBounds = GetProtectedBounds(worldRoot);
            new CampusEnvironmentBuilder(_mats, protectedBounds).Build(worldRoot);
        }

        private static List<Bounds> GetProtectedBounds(Transform parent)
        {
            var bounds = new List<Bounds>();
            foreach (Renderer renderer in parent.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.gameObject.name == "CampusBaseGround") continue;
                if (!CampusEnvironmentBuilder.IntersectsSurfaceLayer(renderer.bounds)) continue;
                bounds.Add(renderer.bounds);
            }

            // M236 is assembled from many renderers, some of which start above the
            // ground plane. Protect its full fixed footprint rather than only those
            // individual parts that happen to touch the environment surface height.
            AddGroupEnvelopeBounds(parent.Find("ExteriorShell"), bounds);
            AddGroupEnvelopeBounds(parent.Find("InteriorBuilding"), bounds);
            return bounds;
        }

        private static void AddGroupEnvelopeBounds(Transform group, List<Bounds> bounds)
        {
            if (group == null) return;
            Renderer[] renderers = group.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;

            Bounds envelope = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) envelope.Encapsulate(renderers[i].bounds);
            bounds.Add(envelope);
        }
    }
}
