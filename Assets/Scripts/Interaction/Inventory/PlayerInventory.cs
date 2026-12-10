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

        public InventorySlot(InventoryItemDefinition item, int quantity)
        {
            Item = item;
            Quantity = quantity;
        }
    }

    /// <summary>
    /// Stores collected items, tracks selection, checks mission requirements,
    /// and dispatches notifications to the HUD.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerInventory : MonoBehaviour
    {
        private readonly List<InventorySlot> _slots = new List<InventorySlot>();
        private int _selectedIndex = -1;

        public IReadOnlyList<InventorySlot> Slots => _slots;
        public int SelectedIndex => _selectedIndex;
        public int Count => _slots.Count;

        public InventoryItemDefinition SelectedItem =>
            (_selectedIndex >= 0 && _selectedIndex < _slots.Count) ? _slots[_selectedIndex].Item : null;

        public event Action OnInventoryChanged;
        public event Action<string, bool> OnNotification;

        public bool AddItem(InventoryItemDefinition item, int quantity = 1)
        {
            if (item == null || quantity <= 0) return false;

            int existingIdx = FindSlotIndex(item.ItemId);
            if (existingIdx >= 0)
            {
                if (item.Category == InventoryItemCategory.Mission || item.Category == InventoryItemCategory.Reusable)
                {
                    // Unique narrative/reusable items do not duplicate needlessly
                    _selectedIndex = existingIdx;
                    Notify($"Ya tienes: {item.DisplayName}", false);
                    OnInventoryChanged?.Invoke();
                    return true;
                }

                _slots[existingIdx].Quantity += quantity;
                _selectedIndex = existingIdx;
            }
            else
            {
                _slots.Add(new InventorySlot(item, quantity));
                if (_selectedIndex < 0 || _slots.Count == 1)
                    _selectedIndex = _slots.Count - 1;
            }

            Notify($"+ {item.DisplayName}", false);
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
