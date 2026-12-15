using System;
using System.Collections.Generic;
using UnityEngine;

namespace FicctModulo236.Interaction
{
    [Serializable]
    public sealed class InventorySlot
    {
        public InventoryItemDefinition Item;
        public int Quantity;
        public WorldItemPickup SourcePickup;
        public bool HasCharge;
        public float Charge = 1f;

        public InventorySlot(InventoryItemDefinition item, int quantity, WorldItemPickup sourcePickup = null, bool hasCharge = false, float charge = 1f)
        {
            Item = item;
            Quantity = quantity;
            SourcePickup = sourcePickup;
            HasCharge = hasCharge;
            Charge = Mathf.Clamp01(charge);
        }
    }

    /// <summary>
    /// Stores up to 4 collected items, tracks selection, supports dropping back to world,
    /// checks mission requirements, and dispatches notifications to the HUD.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerInventory : MonoBehaviour
    {
        public const int MaxSlots = 4;

        private readonly List<InventorySlot> _slots = new List<InventorySlot>();
        private int _selectedIndex = -1;

        public IReadOnlyList<InventorySlot> Slots => _slots;
        public int SelectedIndex => _selectedIndex;
        public int Count => _slots.Count;
        public bool IsFull => _slots.Count >= MaxSlots;

        public InventorySlot SelectedSlot =>
            (_selectedIndex >= 0 && _selectedIndex < _slots.Count) ? _slots[_selectedIndex] : null;

        public InventoryItemDefinition SelectedItem =>
            (_selectedIndex >= 0 && _selectedIndex < _slots.Count) ? _slots[_selectedIndex].Item : null;

        public event Action OnInventoryChanged;
        public event Action OnChargeChanged;
        public event Action<string, bool> OnNotification;

        public bool AddItem(InventoryItemDefinition item, int quantity = 1, WorldItemPickup sourcePickup = null)
        {
            if (item == null || quantity <= 0) return false;

            int existingIdx = FindSlotIndex(item.ItemId);
            if (existingIdx >= 0)
            {
                if (item.Category == InventoryItemCategory.Mission || item.Category == InventoryItemCategory.Reusable)
                {
                    _selectedIndex = existingIdx;
                    Notify($"Ya tienes: {item.DisplayName}", false);
                    OnInventoryChanged?.Invoke();
                    return true;
                }

                _slots[existingIdx].Quantity += quantity;
                if (_slots[existingIdx].SourcePickup == null && sourcePickup != null)
                    _slots[existingIdx].SourcePickup = sourcePickup;
                _selectedIndex = existingIdx;
            }
            else
            {
                if (_slots.Count >= MaxSlots)
                {
                    Notify($"Inventario lleno (máx. {MaxSlots} objetos). Suelta uno con [Q].", true);
                    return false;
                }

                bool hasCharge = item.ItemId == "extintor" || (sourcePickup != null && sourcePickup.HasStoredCharge);
                float initCharge = (sourcePickup != null && sourcePickup.HasStoredCharge) ? sourcePickup.StoredCharge : 1f;
                _slots.Add(new InventorySlot(item, quantity, sourcePickup, hasCharge, initCharge));
                if (_selectedIndex < 0 || _slots.Count == 1)
                    _selectedIndex = _slots.Count - 1;
            }

            Notify($"+ {item.DisplayName}", false);
            OnInventoryChanged?.Invoke();
            return true;
        }

        public bool DropSelectedItem(Vector3 worldDropPosition)
        {
            if (_selectedIndex < 0 || _selectedIndex >= _slots.Count)
            {
                Notify("No tienes ningún objeto seleccionado para soltar.", true);
                return false;
            }

            var slot = _slots[_selectedIndex];
            var item = slot.Item;
            var source = slot.SourcePickup;
            bool hadCharge = slot.HasCharge;
            float savedCharge = slot.Charge;

            slot.Quantity -= 1;
            if (slot.Quantity <= 0)
            {
                _slots.RemoveAt(_selectedIndex);
                if (_slots.Count == 0)
                    _selectedIndex = -1;
                else if (_selectedIndex >= _slots.Count)
                    _selectedIndex = _slots.Count - 1;
            }

            if (source != null)
            {
                if (hadCharge) source.SetStoredCharge(savedCharge);
                source.DropAt(worldDropPosition);
            }
            else if (item != null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = $"Dropped_{item.ItemId}";
                go.transform.localScale = new Vector3(0.28f, 0.24f, 0.28f);
                var rend = go.GetComponent<Renderer>();
                if (rend != null) rend.material.color = item.AccentColor;
                var pickup = go.AddComponent<WorldItemPickup>();
                pickup.Configure(item);
                if (hadCharge) pickup.SetStoredCharge(savedCharge);
                pickup.DropAt(worldDropPosition);
            }

            if (item != null)
                Notify($"Soltaste: {item.DisplayName}", false);

            OnInventoryChanged?.Invoke();
            return true;
        }

        public bool HasItem(string itemId)
        {
            return FindSlotIndex(itemId) >= 0;
        }

        public bool HasAllItems(IReadOnlyList<string> itemIds)
        {
            if (itemIds == null || itemIds.Count == 0) return true;
            for (int i = 0; i < itemIds.Count; i++)
            {
                if (!HasItem(itemIds[i])) return false;
            }
            return true;
        }

        public void SelectIndex(int index)
        {
            if (_slots.Count == 0)
            {
                _selectedIndex = -1;
            }
            else
            {
                _selectedIndex = Mathf.Clamp(index, 0, _slots.Count - 1);
            }
            OnInventoryChanged?.Invoke();
        }

        public void CycleSelection(int delta)
        {
            if (_slots.Count == 0)
            {
                _selectedIndex = -1;
                return;
            }
            if (_selectedIndex < 0) _selectedIndex = 0;
            _selectedIndex = (_selectedIndex + delta % _slots.Count + _slots.Count) % _slots.Count;
            OnInventoryChanged?.Invoke();
        }

        public bool SelectItemById(string itemId)
        {
            int idx = FindSlotIndex(itemId);
            if (idx < 0) return false;
            SelectIndex(idx);
            return true;
        }

        public bool ConsumeItem(string itemId, int quantity = 1)
        {
            int idx = FindSlotIndex(itemId);
            if (idx < 0 || quantity <= 0) return false;

            _slots[idx].Quantity -= quantity;
            if (_slots[idx].Quantity <= 0)
            {
                _slots.RemoveAt(idx);
                if (_slots.Count == 0)
                    _selectedIndex = -1;
                else if (_selectedIndex >= _slots.Count)
                    _selectedIndex = _slots.Count - 1;
            }

            OnInventoryChanged?.Invoke();
            return true;
        }

        public float GetItemCharge(string itemId)
        {
            int idx = FindSlotIndex(itemId);
            if (idx < 0 || !_slots[idx].HasCharge) return 1f;
            return _slots[idx].Charge;
        }

        public void SetItemCharge(string itemId, float charge)
        {
            int idx = FindSlotIndex(itemId);
            if (idx < 0) return;
            _slots[idx].HasCharge = true;
            _slots[idx].Charge = Mathf.Clamp01(charge);
            OnChargeChanged?.Invoke();
        }

        public void Notify(string message, bool isWarning)
        {
            if (!string.IsNullOrEmpty(message))
                OnNotification?.Invoke(message, isWarning);
        }

        private int FindSlotIndex(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return -1;
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].Item != null && _slots[i].Item.ItemId == itemId)
                    return i;
            }
            return -1;
        }
    }
}
