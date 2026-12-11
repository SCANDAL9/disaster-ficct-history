using UnityEngine;
using FicctModulo236.Destruction;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// In-hand equipped tool representation for the red-button remote detonator (mando_destruccion).
    /// Displays RemoteDetonatorVisual in 1st/3rd person and animates the red button press on activation.
    /// </summary>
    public sealed class RemoteDetonatorTool : MonoBehaviour, IEquippedTool
    {
        private GameObject _visualRoot;
        private RemoteDetonatorVisual _detonatorVisual;
        private Transform _fpAnchor;
        private Transform _tpAnchor;
        private bool _isEquipped;

        public string ItemId => "mando_destruccion";

        public void OnEquip(PlayerInventory inventory, Transform fpAnchor, Transform tpAnchor)
        {
            _fpAnchor = fpAnchor;
            _tpAnchor = tpAnchor;
            _isEquipped = true;
            EnsureVisual();
            SyncVisualActivationState();
            if (_visualRoot != null) _visualRoot.SetActive(true);
        }

        public void OnUnequip()
        {
            _isEquipped = false;
            if (_visualRoot != null) _visualRoot.SetActive(false);
        }

        public void NotifyActivated()
        {
            EnsureVisual();
            _detonatorVisual?.SetActivatedVisual(true);
        }

        public void TickTool(bool useHeld, Ray aimRay, bool isThirdPerson, bool isHidden)
        {
            if (!_isEquipped) return;
            EnsureVisual();

            if (_visualRoot != null)
            {
                _visualRoot.SetActive(!isHidden);
                Transform targetAnchor = isThirdPerson ? _tpAnchor : _fpAnchor;
                if (targetAnchor != null && _visualRoot.transform.parent != targetAnchor)
                {
                    _visualRoot.transform.SetParent(targetAnchor, false);
                    _visualRoot.transform.localPosition = new Vector3(-0.04f, 0.10f, -0.06f);
                    _visualRoot.transform.localRotation = Quaternion.Euler(24f, 0f, 0f);
                    _visualRoot.transform.localScale = Vector3.one * (isThirdPerson ? 0.85f : 0.72f);
                }
            }
            SyncVisualActivationState();
        }

        private void SyncVisualActivationState()
        {
            var ctrl = BuildingDestructionController.Instance;
            bool active = ctrl != null && ctrl.IsDestroyedOrActive;
            _detonatorVisual?.SetActivatedVisual(active);
        }

        private void EnsureVisual()
        {
            if (_visualRoot != null) return;
            _visualRoot = RemoteDetonatorVisual.CreateWorldModel("Equipped_RemoteDetonator");
            foreach (var c in _visualRoot.GetComponentsInChildren<Collider>(true))
                DestroyImmediate(c);
            _detonatorVisual = _visualRoot.GetComponent<RemoteDetonatorVisual>();
            _visualRoot.transform.SetParent(_fpAnchor, false);
            _visualRoot.transform.localPosition = new Vector3(-0.04f, 0.10f, -0.06f);
            _visualRoot.transform.localRotation = Quaternion.Euler(24f, 0f, 0f);
            _visualRoot.transform.localScale = Vector3.one * 0.72f;
        }
    }
}
