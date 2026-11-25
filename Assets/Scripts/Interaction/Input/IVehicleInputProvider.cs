using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Immutable snapshot of vehicle driving controls for a single physics frame.
    /// Decouples physical input hardware (keyboard, mouse, gamepad) from vehicle mechanics.
    /// </summary>
    public struct VehicleInputState
    {
        public float Steering;              // -1 (full left) .. +1 (full right)
        public float Throttle;              // 0 (none) .. 1 (full forward)
        public float BrakeReverse;          // 0 (none) .. 1 (full brake/reverse)
        public bool Handbrake;              // True if handbrake key/button is held
        public bool Horn;                   // True if horn key/button is held
        public bool ToggleHeadlights;       // True if headlights toggle triggered this frame
        public bool ExitVehicle;            // True if exit vehicle triggered this frame
        public bool ToggleCamera;           // True if toggle chase/first-person camera triggered this frame
    }

    /// <summary>
    /// Contract for providing vehicle driving input snapshots to DriveableVehicle.
    /// </summary>
    public interface IVehicleInputProvider
    {
        VehicleInputState GetVehicleInput();
    }
}
