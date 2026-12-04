using System.Collections.Generic;
using UnityEngine;
using WarnetTycoon.Economy;
using WarnetTycoon.Inventory;

namespace WarnetTycoon.Business
{
    /// <summary>Computer catalogue, equipment condition, upgrades, pricing, and reputation.</summary>
    public sealed class BusinessManager : MonoBehaviour
    {
        public sealed class ComputerStation
        {
            public int Id;
            public bool Premium;
            public int RamTier = 1;
            public int GpuTier = 1;
            public int MonitorTier = 1;
            public int PeripheralTier = 1;
            public bool HasHeadset;
            public int Condition = 100;
            public int RentPrice = 6000;
            public bool InUse;
        }

        public static BusinessManager Instance { get; private set; }
        public IReadOnlyList<ComputerStation> Stations => stations;
        public int Reputation { get; private set; } = 50;
        public int BusinessLevel { get; private set; } = 1;
        public int RentPrice { get; private set; } = 6000;
        private readonly List<ComputerStation> stations = new List<ComputerStation>();
        private Vector2 scroll;
        private const long BasicPrice = 1_250_000;
        private const long PremiumPrice = 3_200_000;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            AddStation(false);
            AddStation(false);
        }

        public bool BuyComputer(bool premium)
        {
            InventoryItem item = premium ? InventoryItem.PremiumComputer : InventoryItem.BasicComputer;
            long price = premium ? PremiumPrice : BasicPrice;
            if (InventoryManager.Instance == null || !InventoryManager.Instance.Purchase(item, 1, price)) return false;
            if (!InventoryManager.Instance.Consume(item)) return false;
            AddStation(premium);
            return true;
        }

        public bool Upgrade(int stationIndex, InventoryItem upgrade)
        {
            if (stationIndex < 0 || stationIndex >= stations.Count || InventoryManager.Instance == null) return false;
            long cost;
            switch (upgrade)
            {
                case InventoryItem.RamUpgrade: cost = 220_000; break;
                case InventoryItem.GpuUpgrade: cost = 450_000; break;
                case InventoryItem.MonitorUpgrade: cost = 180_000; break;
                case InventoryItem.PeripheralKit: cost = 95_000; break;
                case InventoryItem.Headset: cost = 125_000; break;
                case InventoryItem.Chair: cost = 160_000; break;
                default: return false;
            }
            if (!InventoryManager.Instance.Purchase(upgrade, 1, cost) || !InventoryManager.Instance.Consume(upgrade)) return false;
            ComputerStation station = stations[stationIndex];
            switch (upgrade)
            {
                case InventoryItem.RamUpgrade: station.RamTier++; break;
                case InventoryItem.GpuUpgrade: station.GpuTier++; break;
                case InventoryItem.MonitorUpgrade: station.MonitorTier++; break;
                case InventoryItem.PeripheralKit: station.PeripheralTier++; break;
                case InventoryItem.Headset: station.HasHeadset = true; break;
                case InventoryItem.Chair: station.Condition = Mathf.Min(100, station.Condition + 10); break;
            }
            BusinessLevel = Mathf.Max(BusinessLevel, 1 + (station.RamTier + station.GpuTier + station.MonitorTier - 3) / 3);
            Reputation = Mathf.Clamp(Reputation + 1, 0, 100);
            return true;
        }

        public void SetRentPrice(int price)
        {
            RentPrice = Mathf.Clamp(price, 1000, 50000);
            foreach (ComputerStation station in stations) station.RentPrice = RentPrice;
            Reputation = Mathf.Clamp(Reputation + (RentPrice <= 8000 ? 1 : -2), 0, 100);
        }

        public int ScaleCustomerPayment(int generatedPayment) => Mathf.Max(500, Mathf.RoundToInt(generatedPayment * (RentPrice / 6000f)));

        private void AddStation(bool premium)
        {
            stations.Add(new ComputerStation { Id = stations.Count + 1, Premium = premium, RentPrice = RentPrice, Condition = premium ? 100 : 90 });
        }

        private void OnGUI()
        {
            if (Instance != this) return;
            float w = Mathf.Min(390f, Screen.width * 0.36f);
            float h = Mathf.Min(300f, Screen.height * 0.52f);
            Rect panel = new Rect(Screen.width - w - 14f, Screen.height - h - 14f, w, h);
            GUI.Box(panel, "MANAJEMEN WARNET");
            GUILayout.BeginArea(new Rect(panel.x + 8, panel.y + 24, panel.width - 16, panel.height - 30));
            GUILayout.Label($"Level {BusinessLevel}  |  Reputasi {Reputation}/100  |  Tarif Rp{RentPrice:N0}/sesi");
            GUILayout.Label($"Komputer: {stations.Count}  |  Unit aktif: {stations.FindAll(s => s.Condition > 0).Count}");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Tarif -Rp500")) SetRentPrice(RentPrice - 500);
            if (GUILayout.Button("Tarif +Rp500")) SetRentPrice(RentPrice + 500);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Beli PC Basic Rp1.25jt")) BuyComputer(false);
            if (GUILayout.Button("Beli PC Premium Rp3.2jt")) BuyComputer(true);
            GUILayout.EndHorizontal();
            scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(Mathf.Max(40, panel.height - 145)));
            for (int i = 0; i < stations.Count; i++)
            {
                ComputerStation pc = stations[i];
                GUILayout.Label($"PC {pc.Id} {(pc.Premium ? "Premium" : "Basic")} | Kondisi {pc.Condition}% | RAM {pc.RamTier} GPU {pc.GpuTier} Monitor {pc.MonitorTier}");
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Upgrade RAM")) Upgrade(i, InventoryItem.RamUpgrade);
                if (GUILayout.Button("Upgrade GPU")) Upgrade(i, InventoryItem.GpuUpgrade);
                if (GUILayout.Button("Upgrade Monitor")) Upgrade(i, InventoryItem.MonitorUpgrade);
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Keyboard/Mouse")) Upgrade(i, InventoryItem.PeripheralKit);
                if (GUILayout.Button("Headset")) Upgrade(i, InventoryItem.Headset);
                if (GUILayout.Button("Kursi")) Upgrade(i, InventoryItem.Chair);
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUILayout.Label("Stok: " + InventoryItem.BasicComputer + " " + (InventoryManager.Instance != null ? InventoryManager.Instance.Count(InventoryItem.BasicComputer) : 0));
            GUILayout.EndArea();
        }
    }
}
