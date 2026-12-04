using System.Collections.Generic;
using UnityEngine;
using WarnetTycoon.Economy;

namespace WarnetTycoon.Building
{
    /// <summary>Purchasable room and facility progression for the cafe.</summary>
    public sealed class BuildingManager : MonoBehaviour
    {
        public sealed class Room
        {
            public string Name;
            public bool IsVip;
            public int Capacity;
        }

        public static BuildingManager Instance { get; private set; }
        public IReadOnlyList<Room> Rooms => rooms;
        public bool HasAirConditioning { get; private set; }
        public bool HasCctv { get; private set; }
        public int BranchCount { get; private set; } = 1;
        private readonly List<Room> rooms = new List<Room>();
        private bool expanded;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            rooms.Add(new Room { Name = "Ruangan utama", Capacity = 2 });
        }

        public bool ExpandRoom()
        {
            if (expanded || !Spend(2_000_000, "Ekspansi ruangan")) return false;
            expanded = true;
            rooms.Add(new Room { Name = "Ruangan tambahan", Capacity = 4 });
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Lantai ekspansi warnet";
            floor.transform.position = new Vector3(0f, -0.18f, 12.3f);
            floor.transform.localScale = new Vector3(10f, 0.3f, 12f);
            floor.GetComponent<Renderer>().material.color = new Color(0.23f, 0.25f, 0.29f);
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Dinding ekspansi";
            wall.transform.position = new Vector3(0f, 1.5f, 18.2f);
            wall.transform.localScale = new Vector3(10f, 3f, 0.2f);
            return true;
        }

        public bool OpenVipRoom()
        {
            if (rooms.Exists(room => room.IsVip) || !Spend(3_500_000, "Membuka VIP room")) return false;
            rooms.Add(new Room { Name = "VIP room", Capacity = 2, IsVip = true });
            CreateRoomSign("VIP ROOM", new Vector3(3.8f, 2.2f, 5.7f));
            return true;
        }

        public bool PurchaseAirConditioning()
        {
            if (HasAirConditioning || !Spend(850_000, "Membeli AC")) return false;
            HasAirConditioning = true;
            GameObject ac = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ac.name = "AC warnet";
            ac.transform.position = new Vector3(0f, 2.65f, 5.65f);
            ac.transform.localScale = new Vector3(1.4f, 0.35f, 0.28f);
            ac.GetComponent<Renderer>().material.color = Color.white;
            return true;
        }

        public bool InstallCctv()
        {
            if (HasCctv || !Spend(450_000, "Memasang CCTV")) return false;
            HasCctv = true;
            GameObject camera = GameObject.CreatePrimitive(PrimitiveType.Cube);
            camera.name = "CCTV";
            camera.transform.position = new Vector3(4.55f, 2.75f, 5.35f);
            camera.transform.localScale = new Vector3(0.25f, 0.18f, 0.4f);
            camera.transform.rotation = Quaternion.Euler(25f, 135f, 0f);
            return true;
        }

        public bool OpenBranch()
        {
            long cost = 8_000_000L * BranchCount;
            if (!Spend(cost, "Membuka cabang warnet")) return false;
            BranchCount++;
            return true;
        }

        private static bool Spend(long amount, string reason) => EconomyManager.Instance != null && EconomyManager.Instance.TrySpend(amount, reason);

        private static void CreateRoomSign(string label, Vector3 position)
        {
            GameObject sign = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sign.name = label;
            sign.transform.position = position;
            sign.transform.localScale = new Vector3(1.6f, 0.35f, 0.08f);
            sign.GetComponent<Renderer>().material.color = new Color(0.12f, 0.34f, 0.72f);
        }

        private void OnGUI()
        {
            if (Instance != this) return;
            Rect panel = new Rect(14f, Screen.height - 196f, 260f, 182f);
            GUI.Box(panel, "PENGEMBANGAN");
            GUILayout.BeginArea(new Rect(panel.x + 8, panel.y + 24, panel.width - 16, panel.height - 30));
            GUILayout.Label($"Ruangan: {rooms.Count}  |  Cabang: {BranchCount}");
            if (GUILayout.Button(expanded ? "Ekspansi sudah dibeli" : "Ekspansi ruang Rp2jt")) ExpandRoom();
            if (GUILayout.Button(rooms.Exists(room => room.IsVip) ? "VIP room terbuka" : "Buka VIP room Rp3.5jt")) OpenVipRoom();
            if (GUILayout.Button(HasAirConditioning ? "AC terpasang" : "Beli AC Rp850rb")) PurchaseAirConditioning();
            if (GUILayout.Button(HasCctv ? "CCTV terpasang" : "Pasang CCTV Rp450rb")) InstallCctv();
            if (GUILayout.Button($"Buka cabang Rp{8_000_000L * BranchCount:N0}")) OpenBranch();
            GUILayout.EndArea();
        }
    }
}
