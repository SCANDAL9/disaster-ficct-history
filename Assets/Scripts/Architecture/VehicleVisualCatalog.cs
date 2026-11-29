using System;
using UnityEngine;

namespace FicctModulo236.Architecture
{
    [Serializable]
    public sealed class VehicleVisualVariant
    {
        [SerializeField] private string assetId;
        [SerializeField] private GameObject model;
        [SerializeField] private string bodyPaintMaterial;

        public string AssetId => assetId;
        public GameObject Model => model;
        public string BodyPaintMaterial => bodyPaintMaterial;

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(assetId))
                throw new InvalidOperationException("Vehicle visual catalog entry has no stable asset ID.");
            if (model == null)
                throw new InvalidOperationException($"Vehicle visual catalog entry '{assetId}' has no model reference.");
            if (string.IsNullOrWhiteSpace(bodyPaintMaterial))
                throw new InvalidOperationException($"Vehicle visual catalog entry '{assetId}' has no body paint material name.");
        }
    }

    [CreateAssetMenu(menuName = "FICCT/Vehicles/Vehicle Visual Catalog")]
    public sealed class VehicleVisualCatalog : ScriptableObject
    {
        public const string ResourcesAddress = "VehicleVisuals/QuaterniusCars";

        [SerializeField] private VehicleVisualVariant suv;
        [SerializeField] private VehicleVisualVariant[] cars = Array.Empty<VehicleVisualVariant>();
        [SerializeField] private GameObject motorcycleModel;

        public VehicleVisualVariant ResolveCar(int colorIndex, bool isSuv)
        {
            if (isSuv)
            {
                ValidateEntry(suv);
                return suv;
            }

            if (cars == null || cars.Length == 0)
                throw new InvalidOperationException("Vehicle visual catalog has no regular car variants.");

            int variantIndex = ((colorIndex % cars.Length) + cars.Length) % cars.Length;
            VehicleVisualVariant variant = cars[variantIndex];
            ValidateEntry(variant);
            return variant;
        }

        public GameObject ResolveMotorcycle()
        {
            if (motorcycleModel == null)
                throw new InvalidOperationException("Vehicle visual catalog has no motorcycle model.");
            return motorcycleModel;
        }

        public static VehicleVisualCatalog LoadRequired()
        {
            VehicleVisualCatalog catalog = Resources.Load<VehicleVisualCatalog>(ResourcesAddress);
            if (catalog == null)
                throw new InvalidOperationException($"Required vehicle visual catalog was not found at Resources/{ResourcesAddress}.");
            return catalog;
        }

        private static void ValidateEntry(VehicleVisualVariant entry)
        {
            if (entry == null)
                throw new InvalidOperationException("Vehicle visual catalog contains an empty model entry.");
            entry.Validate();
        }
    }
}
