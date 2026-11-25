using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Handles visual presentation for vehicles: wheel rotation/steering,
    /// steering wheel / handlebars mechanism, headlights, and dynamic taillights.
    /// Free of physics and driving state logic.
    /// </summary>
    public sealed class VehicleVisuals : MonoBehaviour
    {
        [SerializeField] private VehicleType vehicleType = VehicleType.Car;
        [SerializeField] private Transform wheelFL;
        [SerializeField] private Transform wheelFR;
        [SerializeField] private Transform wheelRL;
        [SerializeField] private Transform wheelRR;
        [SerializeField] private Transform steeringMechanism;
        [SerializeField] private Light[] headlights;
        [SerializeField] private Renderer[] taillights;

        private float _wheelSpinAngle;
        private bool _headlightsOn;

        public bool HeadlightsOn => _headlightsOn;

        public Transform[] GetWheelAnchors()
        {
            return vehicleType == VehicleType.Motorcycle
                ? new[] { wheelFL, wheelRL }
                : new[] { wheelFL, wheelFR, wheelRL, wheelRR };
        }

        public void Initialize(
            VehicleType vType,
            Transform wFL, Transform wFR, Transform wRL, Transform wRR,
            Transform steerMech,
            Light[] lights,
            Renderer[] tails)
        {
            vehicleType = vType;
            wheelFL = wFL;
            wheelFR = wFR;
            wheelRL = wRL;
            wheelRR = wRR;
            steeringMechanism = steerMech;
            headlights = lights;
            taillights = tails;

            SetHeadlights(false);
        }

        public void UpdateVisuals(float forwardSpeed, float currentSteerAngle, bool brakingOrReversing, float dt)
        {
            // Accumulate wheel spin angle
            float wheelRadius = vehicleType == VehicleType.Motorcycle ? 0.30f : 0.29f;
            _wheelSpinAngle += (forwardSpeed / wheelRadius) * Mathf.Rad2Deg * dt;

            // Spin rear wheels
            if (wheelRL != null) wheelRL.localRotation = Quaternion.Euler(_wheelSpinAngle, 0f, 0f);
            if (wheelRR != null) wheelRR.localRotation = Quaternion.Euler(_wheelSpinAngle, 0f, 0f);

            // Front wheels and steering mechanism
            if (vehicleType == VehicleType.Motorcycle)
            {
                // In motorcycle, steering mechanism (fork + handlebars + front wheel) turns
                if (steeringMechanism != null)
                {
                    steeringMechanism.localRotation = Quaternion.Euler(0f, currentSteerAngle, 0f);
                }
                if (wheelFL != null)
                {
                    wheelFL.localRotation = Quaternion.Euler(_wheelSpinAngle, 0f, 0f);
                }
            }
            else
            {
                // Car / SUV: Front wheels steer and spin
                if (wheelFL != null) wheelFL.localRotation = Quaternion.Euler(_wheelSpinAngle, currentSteerAngle, 0f);
                if (wheelFR != null) wheelFR.localRotation = Quaternion.Euler(_wheelSpinAngle, currentSteerAngle, 0f);

                // Car / SUV: Steering wheel rotates
                if (steeringMechanism != null)
                {
                    steeringMechanism.localRotation = Quaternion.Euler(65f, 0f, -currentSteerAngle * 3.5f);
                }
            }

            // Dynamic taillights (brighten when braking or reversing)
            Color tailColor = brakingOrReversing ? new Color(1.0f, 0.08f, 0.08f) : new Color(0.45f, 0.04f, 0.04f);
            if (taillights != null)
            {
                foreach (var r in taillights)
                {
                    if (r != null && r.material != null)
                    {
                        if (r.material.HasProperty("_Color")) r.material.SetColor("_Color", tailColor);
                        if (r.material.HasProperty("_BaseColor")) r.material.SetColor("_BaseColor", tailColor);
                    }
                }
            }
        }

        public void SetHeadlights(bool on)
        {
            _headlightsOn = on;
            if (headlights != null)
            {
                foreach (Light l in headlights)
                {
                    if (l != null) l.enabled = on;
                }
            }
        }
    }
}
