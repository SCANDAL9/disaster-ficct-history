using UnityEngine;

namespace FicctModulo236.Interaction.NPC
{
    /// <summary>
    /// Handles physical carrying and dropping of a tranquilized AlligatorController
    /// without storing it inside PlayerInventory.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AlligatorCarryController : MonoBehaviour
    {
        private FirstPersonController _player;
        private Transform _fpCarryAnchor;
        private Transform _tpCarryAnchor;
        private AlligatorController _carried;

        public bool IsCarrying => _carried != null;
        public AlligatorController CarriedAlligator => _carried;

        public void Initialize(FirstPersonController player)
        {
            _player = player;
            EnsureAnchors();
        }

        private void EnsureAnchors()
        {
            if (_player == null) _player = GetComponent<FirstPersonController>();
            if (_fpCarryAnchor == null && _player != null && _player.PlayerCamera != null)
            {
                var go = new GameObject("AlligatorCarry_FPAnchor");
                go.transform.SetParent(_player.PlayerCamera.transform, false);
                go.transform.localPosition = new Vector3(0f, -0.58f, 1.15f);
                _fpCarryAnchor = go.transform;
            }
            if (_tpCarryAnchor == null && _player != null)
            {
                var go = new GameObject("AlligatorCarry_TPAnchor");
                go.transform.SetParent(_player.transform, false);
                go.transform.localPosition = new Vector3(0f, 1.05f, 0.72f);
                _tpCarryAnchor = go.transform;
            }
        }

        public bool PickUp(AlligatorController gator)
        {
            if (gator == null || _carried != null || !gator.IsSedated) return false;
            EnsureAnchors();
            _carried = gator;
            Transform anchor = (_player != null && _player.IsThirdPerson) ? _tpCarryAnchor : _fpCarryAnchor;
            _carried.OnPickedUp(anchor);
            return true;
        }

        public void SyncPerspective(bool isThirdPerson, bool hideInVehicle)
        {
            if (_carried == null) return;
            EnsureAnchors();
            _carried.gameObject.SetActive(!hideInVehicle);
            if (!hideInVehicle)
            {
                Transform anchor = isThirdPerson ? _tpCarryAnchor : _fpCarryAnchor;
                if (anchor != null && _carried.transform.parent != anchor)
                {
                    _carried.transform.SetParent(anchor, false);
                    _carried.transform.localPosition = Vector3.zero;
                    _carried.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                }
            }
        }

        public bool DropAt(Vector3 groundPosition)
        {
            if (_carried == null) return false;
            var g = _carried;
            _carried = null;
            g.gameObject.SetActive(true);
            g.OnDroppedAt(groundPosition);
            return true;
        }

        public void ClearCarriedForReset()
        {
            if (_carried != null)
            {
                var g = _carried;
                _carried = null;
                g.gameObject.SetActive(true);
                g.ResetAlligator();
            }
        }
    }
}
