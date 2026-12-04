using UnityEngine;
using WarnetTycoon.Admin;
using WarnetTycoon.Authentication;
using WarnetTycoon.Business;
using WarnetTycoon.Building;
using WarnetTycoon.Database;
using WarnetTycoon.Economy;
using WarnetTycoon.Inventory;
using WarnetTycoon.SaveSystem;

namespace WarnetTycoon.UI
{
    /// <summary>Runtime dark-styled navigation and usable management, finance, save, and settings panels.</summary>
    public sealed class GameUI : MonoBehaviour
    {
        private enum Page { Play, Shop, Management, Finance, Settings }
        private Page page;
        private bool showTips = true;
        private Vector2 scroll;
        private GUIStyle panelStyle;
        private GUIStyle buttonStyle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateServices()
        {
            GameObject root = new GameObject("WarnetTycoonServices");
            root.AddComponent<AuthService>();
            root.AddComponent<FirestoreSaveService>();
            root.AddComponent<GameSaveSystem>();
            root.AddComponent<AdminDashboard>();
            root.AddComponent<WarnetTycoon.Audio.AudioManager>();
            root.AddComponent<GameUI>();
        }

        private void OnGUI()
        {
            PrepareStyles();
            float scale = Mathf.Clamp(Screen.width / 1200f, 0.75f, 1.15f);
            float navWidth = 210f * scale;
            DrawNavigation(navWidth, scale);
            if (showTips) GUI.Label(new Rect(navWidth + 18f, Screen.height - 38f, 500f, 26f), "WASD / joystick kiri bergerak • geser sisi kanan untuk melihat");
            if (page == Page.Play) return;
            Rect panel = new Rect(navWidth + 12f, 18f, Mathf.Min(510f * scale, Screen.width - navWidth - 28f), Screen.height - 72f);
            GUI.Box(panel, GUIContent.none, panelStyle);
            GUILayout.BeginArea(new Rect(panel.x + 14f, panel.y + 14f, panel.width - 28f, panel.height - 28f));
            scroll = GUILayout.BeginScrollView(scroll);
            switch (page)
            {
                case Page.Shop: DrawShop(); break;
                case Page.Management: DrawManagement(); break;
                case Page.Finance: DrawFinance(); break;
                case Page.Settings: DrawSettings(); break;
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawNavigation(float width, float scale)
        {
            GUI.Box(new Rect(12f, 12f, width, Screen.height - 24f), GUIContent.none, panelStyle);
            GUILayout.BeginArea(new Rect(25f, 24f, width - 26f, Screen.height - 48f));
            GUILayout.Label("WARNET\nTYCOON 3D");
            GUILayout.Space(10f);
            EconomyManager economy = EconomyManager.Instance;
            GUILayout.Label("SALDO");
            GUILayout.Label("Rp " + (economy != null ? economy.Balance : GameBootstrapBalance()).ToString("N0"));
            GUILayout.Space(15f);
            DrawNavButton("PLAY", Page.Play, scale);
            DrawNavButton("SHOP", Page.Shop, scale);
            DrawNavButton("MANAGEMENT", Page.Management, scale);
            DrawNavButton("FINANCE", Page.Finance, scale);
            DrawNavButton("SETTINGS", Page.Settings, scale);
            GUILayout.FlexibleSpace();
            AuthService auth = AuthService.Instance;
            if (auth != null && auth.IsSignedIn)
            {
                GUILayout.Label(auth.Email ?? auth.UserId);
                if (GUILayout.Button("LOGOUT", buttonStyle, GUILayout.Height(38f * scale))) auth.Logout();
            }
            else GUILayout.Label("Cloud account: belum login");
            GUILayout.EndArea();
        }

        private void DrawNavButton(string label, Page target, float scale)
        {
            if (GUILayout.Button(label, buttonStyle, GUILayout.Height(42f * scale))) page = target;
        }

        private void DrawShop()
        {
            GUILayout.Label("SHOP & UPGRADE");
            BusinessManager business = BusinessManager.Instance;
            if (business == null) { GUILayout.Label("Sistem bisnis belum siap."); return; }
            if (GUILayout.Button("Beli PC Basic — Rp1.250.000", buttonStyle, GUILayout.Height(38))) business.BuyComputer(false);
            if (GUILayout.Button("Beli PC Premium — Rp3.200.000", buttonStyle, GUILayout.Height(38))) business.BuyComputer(true);
            GUILayout.Space(8);
            for (int i = 0; i < business.Stations.Count; i++)
            {
                BusinessManager.ComputerStation station = business.Stations[i];
                GUILayout.Label($"PC {station.Id} | {(station.Premium ? "Premium" : "Basic")} | Kondisi {station.Condition}%");
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("RAM", buttonStyle)) business.Upgrade(i, Inventory.InventoryItem.RamUpgrade);
                if (GUILayout.Button("GPU", buttonStyle)) business.Upgrade(i, Inventory.InventoryItem.GpuUpgrade);
                if (GUILayout.Button("Monitor", buttonStyle)) business.Upgrade(i, Inventory.InventoryItem.MonitorUpgrade);
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Keyboard/Mouse", buttonStyle)) business.Upgrade(i, Inventory.InventoryItem.PeripheralKit);
                if (GUILayout.Button("Headset", buttonStyle)) business.Upgrade(i, Inventory.InventoryItem.Headset);
                if (GUILayout.Button("Kursi", buttonStyle)) business.Upgrade(i, Inventory.InventoryItem.Chair);
                GUILayout.EndHorizontal();
            }
        }

        private void DrawManagement()
        {
            GUILayout.Label("MANAGEMENT");
            BusinessManager business = BusinessManager.Instance;
            BuildingManager building = BuildingManager.Instance;
            if (business != null)
            {
                GUILayout.Label($"Level {business.BusinessLevel} • Reputasi {business.Reputation}/100 • {business.Stations.Count} komputer");
                GUILayout.Label($"Harga sewa saat ini: Rp{business.RentPrice:N0}");
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Tarif -Rp500", buttonStyle)) business.SetRentPrice(business.RentPrice - 500);
                if (GUILayout.Button("Tarif +Rp500", buttonStyle)) business.SetRentPrice(business.RentPrice + 500);
                GUILayout.EndHorizontal();
            }
            if (building != null)
            {
                GUILayout.Space(8);
                GUILayout.Label($"Ruangan {building.Rooms.Count} • Cabang {building.BranchCount}");
                if (GUILayout.Button("Ekspansi ruang — Rp2.000.000", buttonStyle)) building.ExpandRoom();
                if (GUILayout.Button("Buka VIP room — Rp3.500.000", buttonStyle)) building.OpenVipRoom();
                if (GUILayout.Button("Beli AC — Rp850.000", buttonStyle)) building.PurchaseAirConditioning();
                if (GUILayout.Button("Pasang CCTV — Rp450.000", buttonStyle)) building.InstallCctv();
                if (GUILayout.Button("Buka cabang", buttonStyle)) building.OpenBranch();
            }
        }

        private void DrawFinance()
        {
            GUILayout.Label("FINANCE");
            EconomyManager economy = EconomyManager.Instance;
            if (economy == null) return;
            GUILayout.Label($"Hari {economy.Day} • {Mathf.FloorToInt(economy.GameHour):00}:{Mathf.FloorToInt((economy.GameHour % 1f) * 60f):00}");
            GUILayout.Label($"Pendapatan hari ini: Rp{economy.DailyIncome:N0}");
            GUILayout.Label($"Pengeluaran hari ini: Rp{economy.DailyExpenses:N0}");
            GUILayout.Label($"Listrik harian: Rp{economy.ElectricityCostPerDay:N0}");
            GUILayout.Label($"Internet harian: Rp{economy.InternetCostPerDay:N0}");
            GUILayout.Label($"Gaji harian: Rp{economy.StaffCostPerDay:N0}");
            GUILayout.Label("Transaksi terbaru");
            foreach (EconomyManager.Transaction transaction in economy.Transactions)
                GUILayout.Label($"Hari {transaction.Day} {Mathf.FloorToInt(transaction.GameHour):00}:00 • {transaction.Description}: Rp{transaction.Amount:N0}");
        }

        private void DrawSettings()
        {
            GUILayout.Label("SETTINGS & SAVE");
            showTips = GUILayout.Toggle(showTips, "Tampilkan petunjuk kontrol");
            if (Audio.AudioManager.Instance != null)
            {
                bool enabled = GUILayout.Toggle(Audio.AudioManager.Instance.SoundEnabled, "Audio ambience dan UI");
                Audio.AudioManager.Instance.SetSoundEnabled(enabled);
            }
            GameSaveSystem save = GameSaveSystem.Instance;
            if (save != null)
            {
                GUILayout.Label(save.Status);
                if (GUILayout.Button("Simpan sekarang", buttonStyle, GUILayout.Height(40))) save.SaveNow();
                if (GUILayout.Button("Muat local save", buttonStyle, GUILayout.Height(40))) save.LoadLocal();
                if (FirestoreSaveService.Instance != null) GUILayout.Label(FirestoreSaveService.Instance.Status);
            }
            GUILayout.Label("Firebase login/register tampil saat project config tersedia.");
        }

        private static long GameBootstrapBalance() => WarnetTycoon.Core.GameBootstrap.Balance;

        private void PrepareStyles()
        {
            if (panelStyle != null) return;
            panelStyle = new GUIStyle(GUI.skin.box) { normal = { background = MakeTexture(new Color32(27, 30, 38, 245)) } };
            buttonStyle = new GUIStyle(GUI.skin.button)
            {
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(12, 8, 6, 6),
                normal = { background = MakeTexture(new Color32(38, 43, 54, 255)), textColor = new Color32(244, 244, 245, 255) },
                hover = { background = MakeTexture(new Color32(77, 141, 255, 255)), textColor = Color.white }
            };
        }

        private static Texture2D MakeTexture(Color color)
        {
            Texture2D texture = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }
    }
}
