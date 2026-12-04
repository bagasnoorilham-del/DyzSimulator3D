using UnityEngine;
using WarnetTycoon.Business;
using WarnetTycoon.Economy;
using WarnetTycoon.Inventory;
using WarnetTycoon.NPC;
using WarnetTycoon.Player;

namespace WarnetTycoon.Core
{
    /// <summary>Creates a lightweight, playable starter cafe when the bootstrap scene is opened.</summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        public static GameBootstrap Instance { get; private set; }
        public static long Balance => EconomyManager.Instance != null ? EconomyManager.Instance.Balance : 5_000_000;

        private Transform[] seats = new Transform[2];
        private readonly System.Collections.Generic.HashSet<Transform> occupiedSeats = new System.Collections.Generic.HashSet<Transform>();
        private Transform npcEntry;
        private float spawnTimer;
        private int customersServed;
        private int activeCustomers;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartGame()
        {
            if (FindObjectOfType<GameBootstrap>() != null) return;
            new GameObject("WarnetTycoonRuntime").AddComponent<GameBootstrap>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            gameObject.AddComponent<EconomyManager>();
            gameObject.AddComponent<InventoryManager>();
            gameObject.AddComponent<BusinessManager>();
            gameObject.AddComponent<WarnetTycoon.Building.BuildingManager>();
            BuildCafe();
            CreatePlayer();
            spawnTimer = 2f;
        }

        private void Update()
        {
            spawnTimer -= Time.deltaTime;
            if (spawnTimer <= 0f)
            {
                spawnTimer = Random.Range(7f, 11f);
                SpawnCustomer();
            }
        }

        private void BuildCafe()
        {
            Material floor = MakeMaterial(new Color(0.20f, 0.22f, 0.25f));
            Material wall = MakeMaterial(new Color(0.58f, 0.60f, 0.63f));
            Material dark = MakeMaterial(new Color(0.10f, 0.12f, 0.16f));
            Material wood = MakeMaterial(new Color(0.38f, 0.25f, 0.16f));
            Material blue = MakeMaterial(new Color(0.12f, 0.34f, 0.72f));
            CreateBlock("Floor", new Vector3(0f, -0.15f, 0f), new Vector3(10f, 0.3f, 12f), floor);
            CreateBlock("Back wall", new Vector3(0f, 1.5f, 5.9f), new Vector3(10f, 3f, 0.2f), wall);
            CreateBlock("Left wall", new Vector3(-4.9f, 1.5f, 0f), new Vector3(0.2f, 3f, 12f), wall);
            CreateBlock("Right wall", new Vector3(4.9f, 1.5f, 0f), new Vector3(0.2f, 3f, 12f), wall);
            CreateBlock("Front left wall", new Vector3(-4f, 1.5f, -5.9f), new Vector3(2f, 3f, 0.2f), wall);
            CreateBlock("Front right wall", new Vector3(4f, 1.5f, -5.9f), new Vector3(2f, 3f, 0.2f), wall);
            CreateBlock("Ceiling", new Vector3(0f, 3.1f, 0f), new Vector3(10f, 0.2f, 12f), wall);
            for (int i = 0; i < seats.Length; i++)
            {
                float x = i == 0 ? -2.1f : 2.1f;
                CreateBlock("Computer desk", new Vector3(x, 0.85f, 3.2f), new Vector3(1.7f, 0.12f, 0.8f), wood);
                CreateBlock("Monitor", new Vector3(x, 1.45f, 3.43f), new Vector3(0.72f, 0.52f, 0.12f), dark);
                CreateBlock("Monitor screen", new Vector3(x, 1.46f, 3.355f), new Vector3(0.6f, 0.39f, 0.02f), blue);
                CreateBlock("Computer case", new Vector3(x + 0.63f, 1.18f, 3.18f), new Vector3(0.28f, 0.48f, 0.42f), dark);
                CreateBlock("Keyboard", new Vector3(x, 0.95f, 2.96f), new Vector3(0.55f, 0.035f, 0.18f), dark);
                CreateBlock("Chair", new Vector3(x, 0.55f, 1.95f), new Vector3(0.55f, 0.12f, 0.55f), dark);
                CreateBlock("Chair back", new Vector3(x, 0.98f, 2.2f), new Vector3(0.55f, 0.72f, 0.12f), dark);
                GameObject seat = new GameObject("Customer seat " + (i + 1));
                seat.transform.position = new Vector3(x, 0f, 2.45f);
                seats[i] = seat.transform;
            }
            CreateBlock("Reception counter", new Vector3(0f, 0.55f, -2.4f), new Vector3(2.4f, 1.1f, 0.65f), wood);
            npcEntry = new GameObject("Cafe entrance").transform;
            npcEntry.position = new Vector3(0f, 0f, -5.35f);
            GameObject sun = new GameObject("Cafe lighting");
            Light light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.9f;
            light.shadows = LightShadows.Hard;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            RenderSettings.ambientLight = new Color(0.48f, 0.50f, 0.56f);
        }

        private void CreatePlayer()
        {
            GameObject player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 0.05f, -3.8f);
            CharacterController controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.32f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            player.AddComponent<PlayerController>();
            Camera camera = Camera.main;
            if (camera == null)
            {
                GameObject cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                camera = cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
            }
            camera.transform.SetParent(player.transform, false);
            camera.transform.localPosition = new Vector3(0f, 1.62f, 0f);
            camera.transform.localRotation = Quaternion.identity;
            camera.fieldOfView = 72f;
            if (camera.GetComponent<FirstPersonCamera>() == null) camera.gameObject.AddComponent<FirstPersonCamera>();
        }

        private void SpawnCustomer()
        {
            Transform seat = FindFreeSeat();
            if (seat == null || npcEntry == null) return;
            GameObject customer = new GameObject("Cafe customer");
            customer.transform.position = npcEntry.position;
            CustomerNpc npc = customer.AddComponent<CustomerNpc>();
            if (!npc.BeginVisit(seat, npcEntry.position)) { Destroy(customer); return; }
            occupiedSeats.Add(seat);
            activeCustomers++;
        }

        private Transform FindFreeSeat()
        {
            for (int i = 0; i < seats.Length; i++)
                if (seats[i] != null && !occupiedSeats.Contains(seats[i])) return seats[i];
            return null;
        }

        public void ReleaseSeat(Transform seat)
        {
            if (seat != null) occupiedSeats.Remove(seat);
        }

        public void RecordIncome(int amount)
        {
            int payment = BusinessManager.Instance != null ? BusinessManager.Instance.ScaleCustomerPayment(amount) : amount;
            if (EconomyManager.Instance != null) EconomyManager.Instance.AddIncome(payment, "Pendapatan sewa komputer");
            customersServed++;
            activeCustomers = Mathf.Max(0, activeCustomers - 1);
        }

        private void OnGUI()
        {
            GUI.skin.label.fontSize = Mathf.Max(16, Screen.height / 42);
            GUI.color = new Color(0.95f, 0.96f, 0.98f);
            GUI.Label(new Rect(18, 14, 340, 36), "WARNET TYCOON 3D");
            GUI.Label(new Rect(18, 48, 400, 34), "Saldo: Rp " + Balance.ToString("N0"));
            GUI.Label(new Rect(18, 80, 400, 30), "Pelanggan dilayani: " + customersServed);
            GUI.Label(new Rect(18, 112, 480, 28), "WASD / joystick kiri untuk bergerak • geser kanan untuk melihat");
        }

        private static Material MakeMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            Material material = new Material(shader);
            material.color = color;
            return material;
        }

        private static GameObject CreateBlock(string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.position = position;
            block.transform.localScale = scale;
            block.GetComponent<Renderer>().sharedMaterial = material;
            return block;
        }
    }
}
