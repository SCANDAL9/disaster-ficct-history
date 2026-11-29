using UnityEngine;

namespace FicctModulo236.Architecture
{
    public sealed partial class CampusSiteBuilder
    {
    private void BuildParkingAndVehicles(Transform parent)
            {
                GameObject park = MeshHelper.CreateGroup("ParkingLotEast", parent);

                // Brick paving under parking bays and access aisle
                MeshHelper.CreateBox("ParkingBrickPavers", park.transform,
                    new Vector3(15.5f, -0.34f, 23.0f), new Vector3(11.0f, 0.14f, 66.0f), _mats.RedBrickPlaza);

                // Motorcycle Parking Zone at south end of parking lot (Photo 64)
                MeshHelper.CreateBox("MotoBayLine_S", park.transform,
                    new Vector3(13.5f, -0.26f, 1.5f), new Vector3(4.8f, 0.015f, 0.12f), _mats.YellowCurb);
                MeshHelper.CreateBox("MotoBayLine_N", park.transform,
                    new Vector3(13.5f, -0.26f, 6.0f), new Vector3(4.8f, 0.015f, 0.12f), _mats.YellowCurb);

                _vehicleBuilder.BuildDetailedMotorcycle(park.transform, new Vector3(13.0f, -0.27f, 3.2f), -75f);
                _vehicleBuilder.BuildDetailedMotorcycle(park.transform, new Vector3(14.5f, -0.27f, 4.2f), -85f);

                // Handicap Accessible Blue Bay (Photo 64)
                MeshHelper.CreateBox("HandicapBlueBay", park.transform,
                    new Vector3(13.5f, -0.26f, 8.8f), new Vector3(4.8f, 0.02f, 4.2f), _mats.HandicapBlue);

                GameObject icon = MeshHelper.CreateGroup("WheelchairIcon", park.transform, new Vector3(13.5f, -0.245f, 8.8f));
                MeshHelper.CreateBox("Head", icon.transform, new Vector3(0f, 0f, 0.65f), new Vector3(0.28f, 0.01f, 0.28f), _mats.WhiteConcrete, false);
                MeshHelper.CreateBox("Spine", icon.transform, new Vector3(0f, 0f, 0.20f), new Vector3(0.12f, 0.01f, 0.70f), _mats.WhiteConcrete, false);
                MeshHelper.CreateBox("Seat", icon.transform, new Vector3(0f, 0f, -0.15f), new Vector3(0.50f, 0.01f, 0.12f), _mats.WhiteConcrete, false);
                MeshHelper.CreateBox("Wheel", icon.transform, new Vector3(0f, 0f, -0.25f), new Vector3(0.65f, 0.01f, 0.60f), _mats.WhiteConcrete, false);

                MeshHelper.CreateBox("WheelStopYellow_Handicap", park.transform,
                    new Vector3(11.2f, -0.19f, 8.8f), new Vector3(0.18f, 0.14f, 2.0f), _mats.YellowCurb);

                // Battery parking stalls with cars facing West (-90f), yellow wheel stops, and stall demarcation lines
                float[] stallZ = { 13.5f, 17.5f, 21.5f, 25.5f, 29.8f, 34.0f, 38.5f, 43.0f };
                int[] carColors = { 0, 1, 2, 4, 3, 0, 1 }; // 0: White, 1: Silver, 2: Red, 3: Navy Blue, 4: Charcoal
                bool[] isSuv = { false, true, false, true, false, false, true };

                // Demarcation yellow stripes between stalls
                float[] lineZ = { 11.2f, 15.5f, 19.5f, 23.5f, 27.6f, 31.9f, 36.2f, 40.8f, 45.4f };
                for (int l = 0; l < lineZ.Length; l++)
                {
                    MeshHelper.CreateBox($"StallLine_{l}", park.transform,
                        new Vector3(13.5f, -0.26f, lineZ[l]), new Vector3(4.8f, 0.015f, 0.12f), _mats.YellowCurb);
                }

                // Parked fleet in battery: facing West (-90 degrees) towards PB_06 gallery columns
                for (int s = 0; s < stallZ.Length; s++)
                {
                    float z = stallZ[s];

                    // Yellow wheel stop in front of each stall
                    MeshHelper.CreateBox($"WheelStop_{s}", park.transform,
                        new Vector3(11.2f, -0.19f, z), new Vector3(0.18f, 0.14f, 1.80f), _mats.YellowCurb);

                    // Park vehicles in stalls
                    if (s < carColors.Length)
                    {
                        _vehicleBuilder.BuildDetailedCar(park.transform,
                            new Vector3(13.6f, -0.27f, z), -90f, carColors[s], isSuv[s]);
                    }
                }
            }
    }
}
