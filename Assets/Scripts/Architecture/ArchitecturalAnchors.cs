using System;
using System.Collections.Generic;
using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Pure architectural data component marking a door pivot hinge and its target swing angle.
    /// Free of gameplay and interaction dependencies.
    /// </summary>
    public sealed class DoorHingeAnchor : MonoBehaviour
    {
        public float openAngle = 85f;
    }

    [Serializable]
    public struct ShaftDoorPair
    {
        public Transform left;
        public Transform right;
    }

    [Serializable]
    public struct FloorButtonAnchor
    {
        public int floor;
        public GameObject buttonPanel;
    }

    /// <summary>
    /// Pure architectural data component holding references to elevator geometric assemblies.
    /// Free of gameplay and interaction dependencies.
    /// </summary>
    public sealed class ElevatorShaftAnchor : MonoBehaviour
    {
        public int elevatorIndex;
        public Transform cab;
        public Transform cabDoorL;
        public Transform cabDoorR;
        public List<ShaftDoorPair> shaftDoors = new List<ShaftDoorPair>();
        public GameObject cabButtonPanel;
        public List<FloorButtonAnchor> callPanels = new List<FloorButtonAnchor>();
    }

    public enum VehicleBodyType
    {
        Car,
        SUV,
        Motorcycle
    }

    /// <summary>
    /// Pure architectural data component holding references to procedural vehicle assemblies.
    /// Free of gameplay, physics, and interaction dependencies.
    /// </summary>
    public sealed class VehicleAssemblyAnchor : MonoBehaviour
    {
        public VehicleBodyType bodyType;
        public string vehicleName;
        public Transform wheelFL;
        public Transform wheelFR;
        public Transform wheelRL;
        public Transform wheelRR;
        public Transform steeringMechanism;
        public Light[] headlights;
        public Renderer[] taillights;
        public Vector3 driverSeatLocalPos;
        public Vector3 exitOffsetLocal;
    }
}
