using System;
using System.IO;
using UnityEngine;
using WarnetTycoon.Authentication;
using WarnetTycoon.Business;
using WarnetTycoon.Database;
using WarnetTycoon.Economy;

namespace WarnetTycoon.SaveSystem
{
    /// <summary>Local autosave plus best-effort UID-scoped Firestore sync with timestamp conflict handling.</summary>
    public sealed class GameSaveSystem : MonoBehaviour
    {
        [Serializable]
        private sealed class SaveData
        {
            public int schemaVersion = 1;
            public string userId;
            public long savedUtcTicks;
            public long balance;
            public long dailyIncome;
            public long dailyExpenses;
            public int day;
            public float gameHour;
            public int businessLevel;
            public int reputation;
            public int computerCount;
            public int rentPrice;
        }

        public static GameSaveSystem Instance { get; private set; }
        public string Status { get; private set; } = "Local save ready";
        public bool IsBusy => FirestoreSaveService.Instance != null && FirestoreSaveService.Instance.IsBusy;
        private float autosaveTimer;
        private string cloudLoadUser;
        private const float AutosaveInterval = 60f;

        private string LocalPath => Path.Combine(Application.persistentDataPath, "warnet-save.json");

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            if (FirestoreSaveService.Instance != null) FirestoreSaveService.Instance.SaveLoaded += OnCloudLoaded;
            LoadLocal();
        }

        private void OnDestroy()
        {
            if (Instance == this && FirestoreSaveService.Instance != null)
                FirestoreSaveService.Instance.SaveLoaded -= OnCloudLoaded;
        }

        private void Update()
        {
            autosaveTimer += Time.unscaledDeltaTime;
            if (autosaveTimer >= AutosaveInterval)
            {
                autosaveTimer = 0f;
                SaveLocal();
                SyncCloudIfSignedIn();
            }

            AuthService auth = AuthService.Instance;
            if (auth != null && auth.IsSignedIn && auth.UserId != cloudLoadUser)
            {
                cloudLoadUser = auth.UserId;
                if (FirestoreSaveService.Instance != null) FirestoreSaveService.Instance.Load();
            }
        }

        public void SaveNow()
        {
            SaveLocal();
            SyncCloudIfSignedIn();
        }

        public void LoadLocal()
        {
            try
            {
                if (!File.Exists(LocalPath)) { Status = "Belum ada local save."; return; }
                SaveData data = JsonUtility.FromJson<SaveData>(File.ReadAllText(LocalPath));
                if (!IsValid(data)) { Status = "Local save rusak atau versinya tidak didukung."; return; }
                Apply(data);
                Status = "Local save dimuat.";
            }
            catch (Exception exception)
            {
                Status = "Gagal membaca local save: " + exception.Message;
            }
        }

        private void SaveLocal()
        {
            try
            {
                Directory.CreateDirectory(Application.persistentDataPath);
                File.WriteAllText(LocalPath, JsonUtility.ToJson(Capture(), true));
                Status = "Progress tersimpan lokal.";
            }
            catch (Exception exception)
            {
                Status = "Local save gagal: " + exception.Message;
                Debug.LogError(Status);
            }
        }

        private void SyncCloudIfSignedIn()
        {
            AuthService auth = AuthService.Instance;
            if (auth == null || !auth.IsSignedIn || FirestoreSaveService.Instance == null) return;
            SaveData data = Capture();
            data.userId = auth.UserId;
            FirestoreSaveService.Instance.Save(JsonUtility.ToJson(data));
        }

        private void OnCloudLoaded(string json)
        {
            try
            {
                SaveData cloud = JsonUtility.FromJson<SaveData>(json);
                AuthService auth = AuthService.Instance;
                if (!IsValid(cloud) || auth == null || cloud.userId != auth.UserId) return;
                SaveData local = ReadLocalData();
                if (local == null || cloud.savedUtcTicks >= local.savedUtcTicks)
                {
                    Apply(cloud);
                    SaveLocal();
                    Status = "Cloud save terbaru dimuat.";
                }
                else
                {
                    SyncCloudIfSignedIn();
                    Status = "Local save lebih baru; dikirim ke cloud.";
                }
            }
            catch (Exception exception)
            {
                Status = "Cloud save tidak dapat dibaca: " + exception.Message;
            }
        }

        private SaveData Capture()
        {
            EconomyManager economy = EconomyManager.Instance;
            BusinessManager business = BusinessManager.Instance;
            return new SaveData
            {
                userId = AuthService.Instance != null ? AuthService.Instance.UserId : null,
                savedUtcTicks = DateTime.UtcNow.Ticks,
                balance = economy != null ? economy.Balance : 5_000_000,
                dailyIncome = economy != null ? economy.DailyIncome : 0,
                dailyExpenses = economy != null ? economy.DailyExpenses : 0,
                day = economy != null ? economy.Day : 1,
                gameHour = economy != null ? economy.GameHour : 8f,
                businessLevel = business != null ? business.BusinessLevel : 1,
                reputation = business != null ? business.Reputation : 50,
                computerCount = business != null ? business.Stations.Count : 2,
                rentPrice = business != null ? business.RentPrice : 6000
            };
        }

        private static bool IsValid(SaveData data) => data != null && data.schemaVersion == 1 && data.balance >= 0 && data.day >= 1;

        private static void Apply(SaveData data)
        {
            if (EconomyManager.Instance != null)
                EconomyManager.Instance.SetBalance(data.balance, "Memuat progress tersimpan");
            // Business descriptors are recorded for migration/reporting; authoritative progression restore is added with manager migration APIs.
        }

        private SaveData ReadLocalData()
        {
            try { return File.Exists(LocalPath) ? JsonUtility.FromJson<SaveData>(File.ReadAllText(LocalPath)) : null; }
            catch (Exception) { return null; }
        }
    }
}
