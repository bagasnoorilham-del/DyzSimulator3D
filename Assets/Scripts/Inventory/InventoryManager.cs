using System;
using System.Collections.Generic;
using UnityEngine;
using WarnetTycoon.Economy;

namespace WarnetTycoon.Inventory
{
    public enum InventoryItem { BasicComputer, PremiumComputer, RamUpgrade, GpuUpgrade, MonitorUpgrade, PeripheralKit, Headset, Chair }

    /// <summary>Tracks purchased equipment and prevents installations without available stock.</summary>
    public sealed class InventoryManager : MonoBehaviour
    {
        public static InventoryManager Instance { get; private set; }
        private readonly Dictionary<InventoryItem, int> stock = new Dictionary<InventoryItem, int>();
        public event Action InventoryChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            foreach (InventoryItem item in Enum.GetValues(typeof(InventoryItem))) stock[item] = 0;
            stock[InventoryItem.BasicComputer] = 2;
            stock[InventoryItem.Chair] = 2;
        }

        public int Count(InventoryItem item) => stock.TryGetValue(item, out int count) ? count : 0;

        public bool Purchase(InventoryItem item, int quantity, long unitPrice)
        {
            if (quantity <= 0 || unitPrice < 0 || unitPrice > long.MaxValue / quantity) return false;
            EconomyManager economy = EconomyManager.Instance;
            if (economy == null || !economy.TrySpend(unitPrice * quantity, "Pembelian " + item + " x" + quantity)) return false;
            stock[item] = Count(item) + quantity;
            InventoryChanged?.Invoke();
            return true;
        }

        public bool Consume(InventoryItem item, int quantity = 1)
        {
            if (quantity <= 0 || Count(item) < quantity) return false;
            stock[item] -= quantity;
            InventoryChanged?.Invoke();
            return true;
        }

        public void Return(InventoryItem item, int quantity = 1)
        {
            if (quantity <= 0) return;
            stock[item] = Count(item) + quantity;
            InventoryChanged?.Invoke();
        }
    }
}
