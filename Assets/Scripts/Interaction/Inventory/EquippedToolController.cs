using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Contract for any active equipped tool (fire extinguisher, future tranquilizer, etc.)
    /// managed by EquippedToolController.
    /// </summary>
    public interface IEquippedTool
    {
        string ItemId { get; }
        void OnEquip(PlayerInventory inventory, Transform fpAnchor, Transform tpAnchor);
        void OnUnequip();
        void TickTool(bool useHeld, Ray aimRay, bool isThirdPerson, bool isHidden);
    }

    /// <summary>
    /// Coordinates equipped in-hand tools based on PlayerInventory.SelectedItem,
    /// handling 1st/3rd person anchor placement and continuous tool usage.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EquippedToolController : MonoBehaviour
    {
        private FirstPersonController _player;
        private PlayerInventory _inventory;
        private Transform _fpAnchor;
        private Transform _tpAnchor;
        private IEquippedTool _activeTool;
        private string _activeItemId;

        private FireExtinguisherTool _extinguisherTool;
        private RemoteDetonatorTool _remoteTool;
        private FlamethrowerTool _flamethrowerTool;
        private FractureBlasterTool _blasterTool;

        public IEquippedTool ActiveTool => _activeTool;
        public RemoteDetonatorTool RemoteTool => _remoteTool;

        public void Initialize(FirstPersonController player, PlayerInventory inventory)
        {
            _player = player;
            if (_inventory != null)
                _inventory.OnInventoryChanged -= SyncEquippedTool;

            _inventory = inventory;
            if (_inventory != null)
                _inventory.OnInventoryChanged += SyncEquippedTool;

            EnsureAnchors();
            SyncEquippedTool();
        }

        private void OnDestroy()
        {
            if (_inventory != null)
                _inventory.OnInventoryChanged -= SyncEquippedTool;
            _activeTool?.OnUnequip();
        }

        private void EnsureAnchors()
        {
            if (_fpAnchor == null && _player != null && _player.PlayerCamera != null)
            {
                var fpGo = new GameObject("EquippedTool_FPAnchor");
                fpGo.transform.SetParent(_player.PlayerCamera.transform, false);
                fpGo.transform.localPosition = new Vector3(0.32f, -0.34f, 0.54f);
                fpGo.transform.localRotation = Quaternion.Euler(2f, -8f, 0f);
                _fpAnchor = fpGo.transform;
            }

            if (_tpAnchor == null && _player != null)
            {
                var tpGo = new GameObject("EquippedTool_TPAnchor");
                tpGo.transform.SetParent(_player.transform, false);
                tpGo.transform.localPosition = new Vector3(0.34f, 0.92f, 0.42f);
                tpGo.transform.localRotation = Quaternion.Euler(0f, -4f, 0f);
                _tpAnchor = tpGo.transform;
            }
        }

        public void SetAnchors(Transform fpAnchor, Transform tpAnchor)
        {
            _fpAnchor = fpAnchor;
            _tpAnchor = tpAnchor;
            SyncEquippedTool();
        }

        public void SyncEquippedTool()
        {
            EnsureAnchors();
            string nextId = _inventory != null && _inventory.SelectedItem != null
                ? _inventory.SelectedItem.ItemId
                : string.Empty;

            if (nextId == _activeItemId && _activeTool != null)
                return;

            _activeTool?.OnUnequip();
            _activeTool = null;
            _activeItemId = nextId;

            if (nextId == "extintor")
            {
                if (_extinguisherTool == null)
                    _extinguisherTool = GetComponent<FireExtinguisherTool>() ?? gameObject.AddComponent<FireExtinguisherTool>();
                _activeTool = _extinguisherTool;
                _activeTool.OnEquip(_inventory, _fpAnchor, _tpAnchor);
            }
            else if (nextId == "mando_destruccion")
            {
                if (_remoteTool == null)
                    _remoteTool = GetComponent<RemoteDetonatorTool>() ?? gameObject.AddComponent<RemoteDetonatorTool>();
                _activeTool = _remoteTool;
                _activeTool.OnEquip(_inventory, _fpAnchor, _tpAnchor);
            }
            else if (nextId == "lanzallamas")
            {
                if (_flamethrowerTool == null)
                    _flamethrowerTool = GetComponent<FlamethrowerTool>() ?? gameObject.AddComponent<FlamethrowerTool>();
                _activeTool = _flamethrowerTool;
                _activeTool.OnEquip(_inventory, _fpAnchor, _tpAnchor);
            }
            else if (nextId == "arma_destructora")
            {
                if (_blasterTool == null)
                    _blasterTool = GetComponent<FractureBlasterTool>() ?? gameObject.AddComponent<FractureBlasterTool>();
                _activeTool = _blasterTool;
                _activeTool.OnEquip(_inventory, _fpAnchor, _tpAnchor);
            }
        }

        public void Tick(bool useHeld, bool isThirdPerson, bool hideTool)
        {
            if (_activeTool == null) return;
            EnsureAnchors();

            Camera cam = _player != null ? _player.PlayerCamera : Camera.main;
            Ray aimRay = cam != null
                ? new Ray(cam.transform.position, cam.transform.forward)
                : new Ray(transform.position + Vector3.up * 1.4f, transform.forward);

            _activeTool.TickTool(useHeld, aimRay, isThirdPerson, hideTool);
        }
    }
}
