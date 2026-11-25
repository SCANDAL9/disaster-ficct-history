using System.Collections.Generic;
using UnityEngine;
using FicctModulo236.Architecture;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Binds gameplay and interaction behaviors to pure architectural geometry assemblies.
    /// Inverts the dependency so Architecture never imports or couples to Interaction.
    /// </summary>
    public static class SceneGameplayBinder
    {
        public static void BindAll(GameObject worldRoot)
        {
            BindDoors(worldRoot);
            BindElevators(worldRoot);
            BindVehicles(worldRoot);
        }

        public static void BindDoors(GameObject worldRoot)
        {
            var anchors = worldRoot.GetComponentsInChildren<DoorHingeAnchor>(true);
            foreach (var anchor in anchors)
            {
                var door = anchor.gameObject.AddComponent<DoorController>();
                door.Configure(anchor.openAngle);
                Object.DestroyImmediate(anchor);
            }
        }

        public static void BindElevators(GameObject worldRoot)
        {
            var anchors = worldRoot.GetComponentsInChildren<ElevatorShaftAnchor>(true);
            foreach (var anchor in anchors)
            {
                var controller = anchor.gameObject.AddComponent<ElevatorController>();
                var shaftDoors = new List<(Transform left, Transform right)>();
                if (anchor.shaftDoors != null)
                {
                    foreach (var pair in anchor.shaftDoors)
                    {
                        shaftDoors.Add((pair.left, pair.right));
                    }
                }

                controller.Initialize(anchor.elevatorIndex, anchor.cab, anchor.cabDoorL, anchor.cabDoorR, shaftDoors);

                if (anchor.cabButtonPanel != null)
                {
                    anchor.cabButtonPanel.AddComponent<ElevatorButtonInteractable>().Configure(controller, 0, true);
                }

                if (anchor.callPanels != null)
                {
                    foreach (var call in anchor.callPanels)
                    {
                        if (call.buttonPanel != null)
                        {
                            call.buttonPanel.AddComponent<ElevatorButtonInteractable>().Configure(controller, call.floor, false);
                        }
                    }
                }

                Object.DestroyImmediate(anchor);
            }
        }

        public static void BindVehicles(GameObject worldRoot)
        {
            var anchors = worldRoot.GetComponentsInChildren<VehicleAssemblyAnchor>(true);
            foreach (var anchor in anchors)
            {
                var vehicle = anchor.gameObject.AddComponent<DriveableVehicle>();
                VehicleType vType = anchor.bodyType switch
                {
                    VehicleBodyType.SUV => VehicleType.SUV,
                    VehicleBodyType.Motorcycle => VehicleType.Motorcycle,
                    _ => VehicleType.Car
                };

                vehicle.InitializeVehicle(
                    vType,
                    anchor.vehicleName,
                    anchor.wheelFL, anchor.wheelFR, anchor.wheelRL, anchor.wheelRR,
                    anchor.steeringMechanism,
                    anchor.headlights,
                    anchor.taillights,
                    anchor.driverSeatLocalPos,
                    anchor.exitOffsetLocal
                );

                Object.DestroyImmediate(anchor);
            }
        }
    }
}
