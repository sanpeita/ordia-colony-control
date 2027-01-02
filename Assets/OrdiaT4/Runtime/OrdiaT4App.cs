using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Ordia.T4
{
    public class OrdiaT4App : MonoBehaviour
    {
        public enum Phase { Title, Playing, Cleared, TimeUp, AdminDown }

        /// <summary>検証用: カーソルロックが無い環境（バッチのプレイモード等）でもゲーム進行を進める。</summary>
        public static bool DebugAutoRun;

        public const float SessionSeconds = 150f;
        public const float TempActivateAt = 45f;
        public const float ComputeRegenMulOnTreadmill = 3f;
        public const float TempLifeSeconds = 60f;
        public const float SupportRadius = 5.0f;
        public const float UseRadius = 4.5f;
        public const float HumanWorkRate = 3.0f;
        public const float MaxHp = 100f;
        public const float FireDps = 14f;
        public const float ColdSpeedMul = 0.35f;
        public const int MaxItems = 3;
        public const float RootWork = 100f;
        public const float CascadeWork = 50f;
        // --- 演算余力（仮）: T0〜T3 の設計線の「使って減り、時間で戻るストック」を踏襲 ---
        public const float ComputeMax = 100f;
        public const float ComputeStart = 70f;
        public const float ComputeRegenPerSecond = 0.4f;
        public const float CostFilla = 20f;
        public const float CostTerra = 10f;
        public const float CostLuna = 5f;
        public const float CostSol = 40f;

        public Phase phase = Phase.Title;
        public float elapsed;
        public float clearTime;
        public float hp = MaxHp;
        public float compute = ComputeStart;
        private bool tempBlockedNotified;
        public int preventedCount;
        public int clearedRoots;
        public int clearedCascades;
        public int supportOps;
        private bool tempDeployed;
        private float tempRemaining;

        private readonly List<IncidentSite> roots = new List<IncidentSite>();
        private readonly List<IncidentSite> cascades = new List<IncidentSite>();
        private readonly List<AgentMachine> agents = new List<AgentMachine>();
        private readonly List<LineRenderer> lines = new List<LineRenderer>();
        private readonly List<GameObject> pickupObjects = new List<GameObject>();
        private readonly List<ItemKind> pickupKinds = new List<ItemKind>();
        private readonly List<bool> pickupTaken = new List<bool>();
        private readonly List<ItemKind> inventory = new List<ItemKind>();
        private readonly List<Transform> pickupArt = new List<Transform>();

        private AgentMachine tempAgent;
        private AgentMachine agentDownVictim;
        private PlayerFpsController player;
        private ShutterDoor shutterDoor;
        private Transform stageRoot;
        private Vector3 solBayPos;
        private Vector3 treadmillCenter = new Vector3(999f, 0f, 999f);
        private Vector3 treadmillHalfExtents = new Vector3(1f, 1f, 1f);
        private bool onTreadmill;
        private float cascadeAlertUntil;
        private string cascadeAlertText = "";
        private Material lineGreen;
        private Material lineYellow;
        private Material lineRed;
        private bool worldBuilt;
        private int menuPage; // 0 = closed, 1 = settings, 2 = inventory
        private Camera playerCamera;
        private readonly List<Transform[]> waveArrows = new List<Transform[]>();
        private Mesh waveArrowMesh;
        private NavMeshData navData;
        private NavMeshDataInstance navInstance;
        private int nearPickupIndex = -1;
        private float playerLogTimer;
        private Rect tagBlock;
        private Rect tagBlockLeft;
        private bool debugMode;
        private readonly List<IncidentFx> cascadeFx = new List<IncidentFx>();
        private readonly List<bool> humanHelped = new List<bool>();
        private AgentMachine thanksAgent;
        private string thanksText = "";
        private float thanksUntil;
        private int thanksCounter;
        private GUIStyle _button;

        private IncidentSite focusRoot;
        private IncidentSite focusCascade;
        private string banner = "";
        private float bannerUntil;

        public float TimeLeft { get { return Mathf.Max(0f, SessionSeconds - elapsed); } }

        // ------------------------------------------------------------------ lifecycle

        void Awake()
        {
            BuildWorld();
        }

        void Start()
        {
            phase = Phase.Title;
            elapsed = 0f;
            hp = MaxHp;
            compute = ComputeStart;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (player != null) player.InputEnabled = false;
            AgentMachine.SimulationRunning = false;
        }

        public void ShowBanner(string message)
        {
            banner = message;
            bannerUntil = Time.unscaledTime + 2.6f;
        }

        private static ItemKind RequiredItem(AccidentKind kind)
        {
            switch (kind)
            {
                case AccidentKind.Fire: return ItemKind.Extinguisher;
                case AccidentKind.Cold: return ItemKind.ColdSuit;
                case AccidentKind.NoOxygen: return ItemKind.OxygenTank;
                case AccidentKind.Shutter: return ItemKind.Wrench;
                case AccidentKind.SystemLock: return ItemKind.CardKey;
                case AccidentKind.AgentDown: return ItemKind.EnergyCan;
                default: return ItemKind.None;
            }
        }

        private static string ItemName(ItemKind k)
        {
            switch (k)
            {
                case ItemKind.Extinguisher: return OrdiaT4Loc.T("it_extinguisher");
                case ItemKind.ColdSuit: return OrdiaT4Loc.T("it_coldsuit");
                case ItemKind.OxygenTank: return OrdiaT4Loc.T("it_oxygen");
                case ItemKind.Wrench: return OrdiaT4Loc.T("it_wrench");
                case ItemKind.CardKey: return OrdiaT4Loc.T("it_cardkey");
                case ItemKind.EnergyCan: return OrdiaT4Loc.T("it_energycan");
                default: return "-";
            }
        }

        private static string ItemArtKey(ItemKind k)
        {
            switch (k)
            {
                case ItemKind.Extinguisher: return "item_extinguisher";
                case ItemKind.ColdSuit: return "item_coldsuit";
                case ItemKind.OxygenTank: return "item_oxygen";
                case ItemKind.Wrench: return "item_wrench";
                case ItemKind.CardKey: return "item_cardkey";
                case ItemKind.EnergyCan: return "item_energycan";
                default: return "";
            }
        }

        private static string ItemEffect(ItemKind k)
        {
            switch (k)
            {
                case ItemKind.Extinguisher: return OrdiaT4Loc.T("eff_extinguisher");
                case ItemKind.ColdSuit: return OrdiaT4Loc.T("eff_coldsuit");
                case ItemKind.OxygenTank: return OrdiaT4Loc.T("eff_oxygen");
                case ItemKind.Wrench: return OrdiaT4Loc.T("eff_wrench");
                case ItemKind.CardKey: return OrdiaT4Loc.T("eff_cardkey");
                case ItemKind.EnergyCan: return OrdiaT4Loc.T("eff_energycan");
                default: return "";
            }
        }

        private static readonly ItemKind[] AllItems =
        {
            ItemKind.Extinguisher, ItemKind.ColdSuit, ItemKind.OxygenTank,
            ItemKind.Wrench, ItemKind.CardKey, ItemKind.EnergyCan
        };

        private static string ItemMat(ItemKind k)
        {
            switch (k)
            {
                case ItemKind.Extinguisher: return "AccentOrange";
                case ItemKind.ColdSuit: return "AccentCyan";
                case ItemKind.OxygenTank: return "AccentViolet";
                case ItemKind.Wrench: return "AccentWhite";
                case ItemKind.CardKey: return "AccentAmber";
                case ItemKind.EnergyCan: return "AccentGreen";
                default: return "AccentWhite";
            }
        }

        // ------------------------------------------------------------------ world

        void BuildWorld()
        {
            if (worldBuilt) return;
            worldBuilt = true;

            lineGreen = Resources.Load<Material>("Materials/LineGreen");
            lineYellow = Resources.Load<Material>("Materials/LineYellow");
            lineRed = Resources.Load<Material>("Materials/LineRed");

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.30f, 0.36f, 0.46f, 1f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.045f, 0.06f, 0.085f, 1f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 22f;
            RenderSettings.fogEndDistance = 72f;
            // スカイボックスは廃止: 天井で閉じた閉域空間にする
            RenderSettings.skybox = null;
            RenderSettings.sun = null;

            stageRoot = new GameObject("Stage").transform;

            // ---- shell: tall outer walls (2F / 3F must not be visible from the ground) ----
            OrdiaT4StageBuilder.Cube(stageRoot, "Ground", new Vector3(0f, -0.25f, 0f), new Vector3(46f, 0.5f, 46f), Quaternion.identity, "Floor");
            const float OuterH = 10.5f;
            OrdiaT4StageBuilder.Cube(stageRoot, "WallNorth", new Vector3(0f, OuterH * 0.5f, 22.5f), new Vector3(46f, OuterH, 1f), Quaternion.identity, "Wall");
            OrdiaT4StageBuilder.Cube(stageRoot, "WallSouth", new Vector3(0f, OuterH * 0.5f, -22.5f), new Vector3(46f, OuterH, 1f), Quaternion.identity, "Wall");
            OrdiaT4StageBuilder.Cube(stageRoot, "WallEast", new Vector3(22.5f, OuterH * 0.5f, 0f), new Vector3(1f, OuterH, 46f), Quaternion.identity, "Wall");
            OrdiaT4StageBuilder.Cube(stageRoot, "WallWest", new Vector3(-22.5f, OuterH * 0.5f, 0f), new Vector3(1f, OuterH, 46f), Quaternion.identity, "Wall");
            // gallery trim at the old 6 m line (reads as an upper tier of the hull wall)
            OrdiaT4StageBuilder.Cube(stageRoot, "TrimNorth", new Vector3(0f, 6.05f, 21.88f), new Vector3(46f, 0.3f, 0.24f), Quaternion.identity, "Platform");
            OrdiaT4StageBuilder.Cube(stageRoot, "TrimSouth", new Vector3(0f, 6.05f, -21.88f), new Vector3(46f, 0.3f, 0.24f), Quaternion.identity, "Platform");
            OrdiaT4StageBuilder.Cube(stageRoot, "TrimEast", new Vector3(21.88f, 6.05f, 0f), new Vector3(0.24f, 0.3f, 46f), Quaternion.identity, "Platform");
            OrdiaT4StageBuilder.Cube(stageRoot, "TrimWest", new Vector3(-21.88f, 6.05f, 0f), new Vector3(0.24f, 0.3f, 46f), Quaternion.identity, "Platform");
            // ---- ceiling (replaces skybox) ----
            AddCeiling();

            // ---- sector partitions: 5.5 m walls, 2.8 m gate openings ----
            // H1 (z = -11.5): Ingress (south) | north sectors. Gates: west x -21.5..-18.4 / main x -4..4 / east x 15..19.5
            const float PartH = 5.5f;
            const float GateH = 2.8f;
            AddPartition("H1_0", new Vector3(-21.75f, PartH * 0.5f, -11.5f), new Vector3(0.5f, PartH, 0.5f));
            AddPartition("H1_1", new Vector3(-11.2f, PartH * 0.5f, -11.5f), new Vector3(14.4f, PartH, 0.5f));
            AddPartition("H1_2", new Vector3(9.5f, PartH * 0.5f, -11.5f), new Vector3(11.0f, PartH, 0.5f));
            AddPartition("H1_3", new Vector3(20.75f, PartH * 0.5f, -11.5f), new Vector3(2.5f, PartH, 0.5f));
            AddLintel("H1_LintelW", new Vector3(-19.95f, (GateH + PartH) * 0.5f, -11.5f), new Vector3(3.1f, PartH - GateH, 0.5f));
            AddLintel("H1_LintelMain", new Vector3(0f, (GateH + PartH) * 0.5f, -11.5f), new Vector3(8.0f, PartH - GateH, 0.5f));
            AddLintel("H1_LintelE", new Vector3(17.25f, (GateH + PartH) * 0.5f, -11.5f), new Vector3(4.5f, PartH - GateH, 0.5f));
            // V_W (x = -7.5): Control block (west) | Central. Door z 13.0..16.5
            AddPartition("VW_0", new Vector3(-7.5f, PartH * 0.5f, 0.875f), new Vector3(0.5f, PartH, 24.25f));
            AddPartition("VW_1", new Vector3(-7.5f, PartH * 0.5f, 19.25f), new Vector3(0.5f, PartH, 5.5f));
            AddLintel("VW_Lintel", new Vector3(-7.5f, (GateH + PartH) * 0.5f, 14.75f), new Vector3(0.5f, PartH - GateH, 3.5f));
            // V_E (x = 13.25): Central | Power bay (east). Doors z -8..-4.5 and z 18.6..22.0
            AddPartition("VE_0", new Vector3(13.25f, PartH * 0.5f, -9.625f), new Vector3(0.5f, PartH, 3.25f));
            AddPartition("VE_1", new Vector3(13.25f, PartH * 0.5f, 7.05f), new Vector3(0.5f, PartH, 23.1f));
            AddLintel("VE_LintelS", new Vector3(13.25f, (GateH + PartH) * 0.5f, -6.25f), new Vector3(0.5f, PartH - GateH, 3.5f));
            AddLintel("VE_LintelN", new Vector3(13.25f, (GateH + PartH) * 0.5f, 20.3f), new Vector3(0.5f, PartH - GateH, 3.4f));

            // ---- 2F: PlatformL1 (x -1..13, z 8..18, top 2.8) enclosed as a room block ----
            OrdiaT4StageBuilder.Cube(stageRoot, "PlatformL1", new Vector3(6f, 2.6f, 13f), new Vector3(14f, 0.4f, 10f), Quaternion.identity, "Platform");
            OrdiaT4StageBuilder.Cube(stageRoot, "RampL1", new Vector3(6f, 1.27f, 5.5f), new Vector3(4f, 0.3f, 6.0f), Quaternion.Euler(-28.8f, 0f, 0f), "Ramp");
            // room walls on the deck 2.8 -> 5.4 (ramp mouth x 4..8 at z = 8.15)
            AddPartition("L1Room_N", new Vector3(6f, 4.1f, 17.85f), new Vector3(14.3f, 2.6f, 0.3f));
            AddPartition("L1Room_W", new Vector3(-0.85f, 4.1f, 13f), new Vector3(0.3f, 2.6f, 10.3f));
            AddPartition("L1Room_SW", new Vector3(1.5f, 4.1f, 8.15f), new Vector3(5.0f, 2.6f, 0.3f));
            AddPartition("L1Room_SE", new Vector3(10.5f, 4.1f, 8.15f), new Vector3(5.0f, 2.6f, 0.3f));
            AddLintel("L1Room_Lintel", new Vector3(6f, 5.275f, 8.15f), new Vector3(4.0f, 0.25f, 0.3f));
            // under-slab skirt (ground -> 2.4): the deck no longer floats. West side stays open as a tunnel mouth.
            AddPartition("L1Skirt_N", new Vector3(6f, 1.2f, 17.85f), new Vector3(14.3f, 2.4f, 0.3f));
            AddPartition("L1Skirt_SW", new Vector3(1.5f, 1.2f, 8.15f), new Vector3(5.0f, 2.4f, 0.3f));
            AddPartition("L1Skirt_SE", new Vector3(10.5f, 1.2f, 8.15f), new Vector3(5.0f, 2.4f, 0.3f));

            // ---- 3F: PlatformL2 (x -18..-8, z -11..1, top 4.4) enclosed as a room block ----
            OrdiaT4StageBuilder.Cube(stageRoot, "PlatformL2", new Vector3(-13f, 4.2f, -5f), new Vector3(10f, 0.4f, 12f), Quaternion.identity, "Platform");
            OrdiaT4StageBuilder.Cube(stageRoot, "RampL2", new Vector3(-13f, 2.12f, 5f), new Vector3(4f, 0.3f, 9.6f), Quaternion.Euler(28.8f, 0f, 0f), "Ramp");
            AddPartition("PillarL2", new Vector3(-13f, 2.1f, -6f), new Vector3(1.2f, 4.2f, 1.2f));
            AddPartition("L2Room_N", new Vector3(-13f, 5.8f, -10.85f), new Vector3(10.3f, 2.8f, 0.3f));
            AddPartition("L2Room_W", new Vector3(-17.85f, 5.8f, -5f), new Vector3(0.3f, 2.8f, 12.3f));
            AddPartition("L2Room_E", new Vector3(-8.15f, 5.8f, -5f), new Vector3(0.3f, 2.8f, 12.3f));
            AddPartition("L2Room_SW", new Vector3(-16.475f, 5.8f, 1.15f), new Vector3(3.05f, 2.8f, 0.3f));
            AddPartition("L2Room_SE", new Vector3(-9.525f, 5.8f, 1.15f), new Vector3(3.05f, 2.8f, 0.3f));
            AddLintel("L2Room_Lintel", new Vector3(-13f, 7.05f, 1.15f), new Vector3(3.9f, 0.3f, 0.3f));
            AddPartition("L2Skirt_N", new Vector3(-13f, 2.0f, -10.85f), new Vector3(10.3f, 4.0f, 0.3f));
            AddPartition("L2Skirt_W", new Vector3(-17.85f, 2.0f, -5f), new Vector3(0.3f, 4.0f, 12.3f));
            AddPartition("L2Skirt_E", new Vector3(-8.15f, 2.0f, -5f), new Vector3(0.3f, 4.0f, 12.3f));
            AddPartition("L2Skirt_SW", new Vector3(-16.475f, 2.0f, 1.15f), new Vector3(3.05f, 4.0f, 0.3f));
            AddPartition("L2Skirt_SE", new Vector3(-9.525f, 2.0f, 1.15f), new Vector3(3.05f, 4.0f, 0.3f));
            Quaternion rampRot1 = Quaternion.Euler(-28.8f, 0f, 0f);
            Quaternion rampRot2 = Quaternion.Euler(28.8f, 0f, 0f);
            // ramps become walled, roofed corridors (tunnel). See AddRampCorridor().
            AddRampCorridor("RampL1", new Vector3(6f, 1.27f, 5.5f), rampRot1, -2.20f, 4.08f, 2.00f, 3.92f);
            AddRampCorridor("RampL2", new Vector3(-13f, 2.12f, 5f), rampRot2, -5.40f, 4.10f, 2.05f, 5.62f);

            OrdiaT4StageBuilder.Cube(stageRoot, "Cover1", new Vector3(-4f, 0.75f, -4f), new Vector3(2f, 1.5f, 2f), Quaternion.identity, "Cover");
            OrdiaT4StageBuilder.Cube(stageRoot, "Cover2", new Vector3(17.8f, 0.75f, 2.2f), new Vector3(2.4f, 1.5f, 2.4f), Quaternion.identity, "Cover");
            OrdiaT4StageBuilder.Cube(stageRoot, "Cover3", new Vector3(3f, 0.6f, 1.5f), new Vector3(3f, 1.2f, 1.5f), Quaternion.identity, "Cover");
            OrdiaT4StageBuilder.Cube(stageRoot, "Cover4", new Vector3(16f, 0.75f, -3f), new Vector3(2f, 1.5f, 2f), Quaternion.identity, "Cover");
            OrdiaT4StageBuilder.Cube(stageRoot, "Cover5", new Vector3(-4f, 0.75f, 13f), new Vector3(2f, 1.5f, 2f), Quaternion.identity, "Cover");
            OrdiaT4StageBuilder.Cube(stageRoot, "Cover6", new Vector3(1f, 0.9f, 17.5f), new Vector3(1.6f, 1.8f, 1.6f), Quaternion.identity, "Cover");
            OrdiaT4StageBuilder.Cube(stageRoot, "GantryBox", new Vector3(-17f, 5.15f, -9.5f), new Vector3(1.4f, 1.5f, 1.4f), Quaternion.identity, "Cover");
            OrdiaT4StageBuilder.Cube(stageRoot, "L1Box", new Vector3(11f, 3.4f, 16f), new Vector3(1.4f, 1.2f, 1.4f), Quaternion.identity, "Cover");

            // ---- Tripo sector gate arches on the side doors (door frames) ----
            // 壁の向きに合わせる: x=const の壁（V_W / V_E）は間口が Z 方向 → yaw 0、z=const の壁（H1）は X 方向 → yaw 90
            // アーチは開口を通る装飾なので当たり判定は付けない（境界ボックスだとゲートが丸ごと塞がる）
            AddEnvProp("sector_gate", new Vector3(-7.5f, 0f, 14.75f), 0f, 2.75f, false);
            AddEnvProp("sector_gate", new Vector3(13.25f, 0f, -6.25f), 0f, 2.75f, false);
            AddEnvProp("sector_gate", new Vector3(13.25f, 0f, 20.3f), 0f, 2.75f, false);
            AddEnvProp("sector_gate", new Vector3(-19.95f, 0f, -11.5f), 90f, 2.75f, false);

            // ---- environment props (Day2 Tripo prefabs; greybox fallback when missing) ----
            AddEnvProps();
            AddSectorProps();
            AddWallDecor();
            AddCommandRoom();
            AddWorldProps();

            // ---- emergency shutter on the L2 ramp approach: lowers into the passage and blocks it ----
            shutterDoor = ShutterDoor.Create(stageRoot, new Vector3(-13f, 0f, 9.2f), 3.3f, 2.4f);
            AddEnvProp("shutter_housing", new Vector3(-13f, 5.25f, 9.2f), 90f, 0.85f);

            // ---- SOL standby bay (always visible in the Ingress hall) ----
            AddSolBay();

            Debug.Log("ORDIA_LAYOUT: outerWallH=10.5 partitionH=5.5 gateH=2.8; L1roomTop=5.40 L2roomTop=7.20; shutter=(-13,0,9.2); solBay=" + solBayPos.ToString("F1"));

            // ---- NavMesh (runtime bake from stage colliders) ----
            BuildNavMesh();

            // ---- player ----
            GameObject pgo = new GameObject("Player");
            pgo.transform.position = new Vector3(0f, 0.3f, -17f);
            var cc = pgo.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.slopeLimit = 52f;
            cc.stepOffset = 0.35f;
            player = pgo.AddComponent<PlayerFpsController>();

            GameObject camGo = new GameObject("PlayerCamera");
            camGo.transform.SetParent(pgo.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.62f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 72f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 300f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.028f, 0.04f, 1f);
            camGo.tag = "MainCamera";
            camGo.AddComponent<AudioListener>();
            playerCamera = cam;
            player.Init(camGo.transform);
            AgentWireGhost.Viewer = camGo.transform;

            // ---- root incidents ----
            IncidentSite rootA = AddRoot("A", "COOLANT LEVEL LOW", "Coolant dropped below spec", new Vector3(10f, 0.05f, 19f), "AccentCyan", "incident_pump_a", 1.4f, 0f);
            IncidentSite rootB = AddRoot("B", "POWER LOAD RISING", "Grid load increasing", new Vector3(17f, 0.05f, 0f), "AccentOrange", "incident_panel_b", 1.8f, 180f);
            IncidentSite rootC = AddRoot("C", "VENTILATION STOPPED", "Air circulation halted", new Vector3(5f, 2.85f, 14f), "AccentViolet", "incident_vent_c", 1.0f, 0f);
            IncidentSite rootD = AddRoot("D", "CONTROL SYSTEM STOPPED", "Control unit offline", new Vector3(-13f, 4.45f, -8f), "AccentAmber", "incident_console_d", 1.3f, 90f);

            // ---- cascade accidents (kind, parent root, position, delay from session start) ----
            AddCascade("C1", "FREEZE ZONE", AccidentKind.Cold, rootA, new Vector3(8f, 2.85f, 12f), 22f, "AccentCyan");
            AddCascade("C2", "FIRE", AccidentKind.Fire, rootB, new Vector3(16.2f, 0.05f, 5.5f), 28f, "AccentOrange");
            AddCascade("C3", "EMERGENCY SHUTTER", AccidentKind.Shutter, rootB, new Vector3(-13f, 0.05f, 11.2f), 34f, "AccentAmber");
            AddCascade("C4", "NO OXYGEN", AccidentKind.NoOxygen, rootC, new Vector3(2f, 0.05f, 12f), 30f, "AccentViolet");
            AddCascade("C5", "SYSTEM LOCK", AccidentKind.SystemLock, rootD, new Vector3(-15.5f, 4.45f, -4f), 36f, "AccentAmber");
            AddCascade("C6", "AGENT DOWN", AccidentKind.AgentDown, rootD, new Vector3(-13f, 4.45f, -8f), 48f, "AccentWhite");

            // ---- root incident area set-dressing (Tripo, decorative) ----
            AddGroundProp("fx_coolant_spill_a", new Vector3(10.5f, 0.05f, 20.2f), 0f, 2.0f);
            AddGroundProp("fx_scorch_b", new Vector3(15.9f, 0.05f, -0.8f), 0f, 1.6f);
            AddGroundProp("fx_broken_duct_c", new Vector3(3.7f, 2.85f, 13.1f), 0f, 2.2f);
            AddGroundProp("fx_cable_bundle_d", new Vector3(-11.9f, 4.45f, -9.0f), 0f, 1.8f);
            // oxygen-deficiency warning beacon at the approach to the C4 zone
            AddEnvProp("hazard_o2_sign", new Vector3(-3.0f, 0f, 9.4f), 180f, 1.7f);

            // ---- item pickups (6 kinds, 3 can be carried) ----
            AddPickup(ItemKind.Extinguisher, new Vector3(-5f, 0.05f, -15f));
            AddPickup(ItemKind.ColdSuit, new Vector3(-3f, 0.05f, -15f));
            AddPickup(ItemKind.OxygenTank, new Vector3(-1f, 0.05f, -15f));
            AddPickup(ItemKind.Wrench, new Vector3(1f, 0.05f, -15f));
            AddPickup(ItemKind.CardKey, new Vector3(3f, 0.05f, -15f));
            AddPickup(ItemKind.EnergyCan, new Vector3(5f, 0.05f, -15f));

            // ---- agents: FILLA (high cost / slow / high reasoning), TERRA (mid), LUNA (low / fast / low) ----
            AgentMachine filla = CreateAgent("FILLA", "REASONING-HIGH", 2.8f, 4.0f, false, new Vector3(-2.5f, 0f, -13f), "agent_filla", "AccentCyan");
            AgentMachine terra = CreateAgent("TERRA", "REASONING-MID", 3.8f, 3.0f, false, new Vector3(0f, 0f, -13f), "agent_terra", "AccentOrange");
            AgentMachine luna = CreateAgent("LUNA", "REASONING-LOW", 5.6f, 2.0f, false, new Vector3(2.5f, 0f, -13f), "agent_luna", "AccentViolet");
            tempAgent = CreateAgent("SOL", "OMNI / ULTRA-COST", 4.5f, 8.0f, true, solBayPos, "agent_sol", "AccentAmber", -90f);

            filla.dispatchCost = CostFilla;
            terra.dispatchCost = CostTerra;
            luna.dispatchCost = CostLuna;
            tempAgent.dispatchCost = CostSol;

            agents.Add(filla);
            agents.Add(terra);
            agents.Add(luna);


            // ---- wave lines (root -> cascade) + direction arrows ----
            waveArrowMesh = BuildArrowMesh();
            for (int i = 0; i < cascades.Count; i++)
            {
                LineRenderer lr = OrdiaT4StageBuilder.CreateLine(stageRoot, "WaveLine_" + cascades[i].id, 0.14f);
                lines.Add(lr);

                Transform[] arrows = new Transform[2];
                for (int a = 0; a < arrows.Length; a++)
                {
                    GameObject ago = new GameObject("WaveArrow_" + cascades[i].id + "_" + a);
                    ago.transform.SetParent(stageRoot, false);
                    ago.AddComponent<MeshFilter>().sharedMesh = waveArrowMesh;
                    var mr = ago.AddComponent<MeshRenderer>();
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                    ago.SetActive(false);
                    arrows[a] = ago.transform;
                }
                waveArrows.Add(arrows);
            }
        }

        private static Mesh BuildArrowMesh()
        {
            Mesh m = new Mesh();
            m.name = "WaveArrow";
            m.vertices = new[]
            {
                new Vector3(0f, 0.46f, 0f),
                new Vector3(-0.30f, -0.26f, 0f),
                new Vector3(0.30f, -0.26f, 0f)
            };
            m.triangles = new[] { 0, 1, 2, 0, 2, 1 };
            m.RecalculateBounds();
            return m;
        }

        private static Vector3 ArcPoint(Vector3 from, Vector3 to, float arc, float t)
        {
            Vector3 p = Vector3.Lerp(from, to, t);
            p.y += 4f * t * (1f - t) * arc;
            return p;
        }

        private void AddEnvProps()
        {
            AddEnvProp("workstation", new Vector3(-15.2f, 4.4f, -9.6f), 0f, 1.1f);
            AddEnvProp("incident_beacon", new Vector3(10.9f, 0f, 20.6f), 0f, 1.9f);
            AddEnvProp("supply_crate", new Vector3(8.0f, 0f, -13.5f), 20f, 1.3f);
            AddEnvProp("cooling_tower", new Vector3(14.6f, 0f, 17.2f), -30f, 2.1f);
            AddEnvProp("habitat_module", new Vector3(-8.6f, 0f, 19.6f), 15f, 1.9f);
            AddEnvProp("comm_antenna", new Vector3(11.6f, 2.8f, 12.8f), -20f, 1.8f);
            AddEnvProp("greenhouse_dome", new Vector3(1.6f, 0f, 20.6f), 0f, 1.6f);
            AddEnvProp("oxygen_tank", new Vector3(5.2f, 0f, 9.6f), 90f, 0.9f);

            // ---- stage structure (Tripo prefabs; each gets a fitted BoxCollider) ----
            // support columns under PlatformL1 (top y=2.2)
            AddEnvProp("stage_pillar", new Vector3(2f, 0f, 10.5f), 0f, 2.45f);
            AddEnvProp("stage_pillar", new Vector3(10f, 0f, 10.5f), 90f, 2.45f);
            AddEnvProp("stage_pillar", new Vector3(2f, 0f, 16f), 0f, 2.45f);
            AddEnvProp("stage_pillar", new Vector3(10f, 0f, 16f), 90f, 2.45f);
            // support columns under PlatformL2 (top y=4.4)
            AddEnvProp("stage_pillar", new Vector3(-16f, 0f, -8f), 0f, 4.05f);
            AddEnvProp("stage_pillar", new Vector3(-10f, 0f, -8f), 90f, 4.05f);
            AddEnvProp("stage_pillar", new Vector3(-16f, 0f, -1f), 0f, 4.05f);
            AddEnvProp("stage_pillar", new Vector3(-10f, 0f, -1f), 90f, 4.05f);
            // railings on PlatformL1/L2 edges were replaced by the enclosed room walls (L1Room_* / L2Room_*)
            // control console + pipe runs + overhead gantry + cargo crates
            AddEnvProp("stage_console", new Vector3(-10.6f, 4.4f, -9.8f), 180f, 1.25f);
            AddEnvProp("stage_pipes", new Vector3(16.5f, 0f, 21.0f), 0f, 2.4f);
            AddEnvProp("stage_pipes", new Vector3(21.0f, 0f, 10f), 90f, 2.4f);
            AddEnvProp("stage_pipes", new Vector3(-21.0f, 0f, -14f), -90f, 2.4f);
            AddEnvProp("stage_pipes", new Vector3(-10f, 0f, -21.0f), 180f, 2.4f);
            AddEnvProp("stage_gantry", new Vector3(6f, 5.5f, 4.2f), 0f, 1.9f);
            AddEnvProp("stage_crates", new Vector3(10.8f, 0f, -14.4f), 15f, 1.5f);
            AddEnvProp("stage_crates", new Vector3(-16.6f, 0f, 15f), -25f, 1.5f);
            AddEnvProp("stage_crates", new Vector3(11.2f, 2.8f, 16.6f), 40f, 1.35f);
        }

        /// <summary>区画ごとの情景小物（+10個）。INGRESS=更衣/搬入、CENTRAL=生命維持・緑化、CONTROL=管制機器、POWER=発電機器。</summary>
        private void AddSectorProps()
        {
            // INGRESS（入口ホール）: 乗員ロッカー・搬入クレート・受付端末
            AddEnvProp("prop_locker", new Vector3(-8.6f, 0f, -20.6f), 0f, 1.9f);
            AddEnvProp("stage_crates", new Vector3(-14.2f, 0f, -18.4f), 20f, 1.5f);
            AddEnvProp("stage_console", new Vector3(-18.4f, 0f, -20.4f), 0f, 1.25f);
            // CENTRAL（中央区画）: 水耕プランター・酸素タンク・配管
            AddEnvProp("prop_planter", new Vector3(5.6f, 0f, 21.0f), 0f, 0.9f);
            AddEnvProp("oxygen_tank", new Vector3(-2.6f, 0f, 16.2f), 40f, 0.9f);
            AddEnvProp("stage_pipes", new Vector3(-3.0f, 0f, 20.2f), 0f, 2.4f);
            // CONTROL（制御ブロック L2）: サーバーラック2台
            AddEnvProp("prop_server_rack", new Vector3(-17.0f, 4.4f, -3.2f), 90f, 1.9f);
            AddEnvProp("prop_server_rack", new Vector3(-17.0f, 4.4f, -6.6f), 90f, 1.9f);
            // POWER（電力区画）: 発電機2基
            AddEnvProp("prop_generator", new Vector3(20.0f, 0f, 5.0f), 90f, 1.6f);
            AddEnvProp("prop_generator", new Vector3(20.0f, 0f, -7.0f), 90f, 1.6f);
        }

        /// <summary>天井（スカイボックス廃止の代わり）。外壁頂部 10.5m に密閉デッキ、リブ・梁・発光ストリップ・点灯。</summary>
        private void AddCeiling()
        {
            const float CY = 10.5f;
            OrdiaT4StageBuilder.Cube(stageRoot, "CeilingDeck", new Vector3(0f, CY + 0.3f, 0f), new Vector3(46.6f, 0.6f, 46.6f), Quaternion.identity, "Wall");
            for (int ix = 0; ix < 2; ix++)
                for (int iz = 0; iz < 2; iz++)
                    OrdiaT4StageBuilder.Cube(stageRoot, "CeilPanel",
                        new Vector3(ix == 0 ? -11.2f : 11.2f, CY + 0.02f, iz == 0 ? -11.2f : 11.2f),
                        new Vector3(21.0f, 0.06f, 21.0f), Quaternion.identity, "Platform");
            for (int i = -3; i <= 3; i++)
                OrdiaT4StageBuilder.Cube(stageRoot, "CeilRib", new Vector3(0f, CY - 0.22f, i * 6.6f), new Vector3(45.4f, 0.5f, 0.42f), Quaternion.identity, "Cover");
            for (int i = -2; i <= 2; i++)
                OrdiaT4StageBuilder.Cube(stageRoot, "CeilBeam", new Vector3(i * 8.8f, CY - 0.12f, 0f), new Vector3(0.4f, 0.36f, 45.4f), Quaternion.identity, "Cover");
            for (int i = 0; i < 4; i++)
            {
                float x = -13.2f + i * 8.8f;
                AddGlowBar("CeilLightStrip" + i, new Vector3(x, CY - 0.46f, 0f), new Vector3(0.5f, 0.06f, 42f), new Color(0.62f, 0.86f, 1f), 1.5f);
            }
            for (int ix = -1; ix <= 1; ix += 2)
                for (int iz = -1; iz <= 1; iz += 2)
                {
                    GameObject l = new GameObject("CeilLight");
                    l.transform.SetParent(stageRoot, false);
                    l.transform.localPosition = new Vector3(ix * 11f, CY - 0.9f, iz * 11f);
                    var li = l.AddComponent<Light>();
                    li.type = LightType.Point;
                    li.color = new Color(0.72f, 0.84f, 1f);
                    li.range = 32f;
                    li.intensity = 0.9f;
                    li.shadows = LightShadows.None;
                }
        }

        /// <summary>加算発光の棒（壁のライン照明・天井ストリップ）。</summary>
        private void AddGlowBar(string name, Vector3 pos, Vector3 size, Color color, float intensity = 1.4f)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(stageRoot, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = OrdiaT4Fx.Glow(color, intensity);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        /// <summary>壁沿いの配管（自前円柱メッシュを横倒しにして置く）。</summary>
        private void AddPipeRun(string name, Vector3 pos, float length, bool alongX, string mat)
        {
            GameObject go = OrdiaT4StageBuilder.Cylinder(stageRoot, name, pos, new Vector3(0.26f, length * 0.5f, 0.26f), mat);
            go.transform.localRotation = alongX ? Quaternion.Euler(0f, 0f, 90f) : Quaternion.Euler(90f, 0f, 0f);
        }

        /// <summary>壁の情景装飾：外周壁の配管・パネル・導管・ハイライト、区画壁の巾木とゲートのライン灯。</summary>
        private void AddWallDecor()
        {
            const float In = 21.86f;
            // N/S 壁（X 方向）
            for (int s = 0; s < 2; s++)
            {
                float zs = s == 0 ? In : -In;
                float sgn = s == 0 ? -1f : 1f;
                AddPipeRun("WallPipeA_NS" + s, new Vector3(0f, 2.35f, zs + sgn * 0.16f), 43.6f, true, "Cover");
                AddPipeRun("WallPipeB_NS" + s, new Vector3(0f, 2.62f, zs + sgn * 0.16f), 43.6f, true, "Platform");
                OrdiaT4StageBuilder.Cube(stageRoot, "WallBase_NS" + s, new Vector3(0f, 0.35f, zs + sgn * 0.05f), new Vector3(43.6f, 0.7f, 0.12f), Quaternion.identity, "Cover");
                for (int i = -3; i <= 3; i++)
                {
                    float x = i * 6.2f;
                    OrdiaT4StageBuilder.Cube(stageRoot, "WallPanel_NS" + s, new Vector3(x, 5.1f, zs + sgn * 0.06f), new Vector3(4.6f, 2.6f, 0.12f), Quaternion.identity, "Platform");
                    OrdiaT4StageBuilder.Cube(stageRoot, "WallConduit_NS" + s, new Vector3(x + 3.1f, 5.2f, zs + sgn * 0.16f), new Vector3(0.22f, 7.4f, 0.22f), Quaternion.identity, "Cover");
                }
                AddGlowBar("WallLight_NS" + s, new Vector3(0f, 8.15f, zs + sgn * 0.1f), new Vector3(43f, 0.12f, 0.06f), new Color(0.55f, 0.85f, 1f), 1.3f);
            }
            // E/W 壁（Z 方向）
            for (int s = 0; s < 2; s++)
            {
                float xs = s == 0 ? In : -In;
                float sgn = s == 0 ? -1f : 1f;
                AddPipeRun("WallPipeA_EW" + s, new Vector3(xs + sgn * 0.16f, 2.35f, 0f), 43.6f, false, "Cover");
                AddPipeRun("WallPipeB_EW" + s, new Vector3(xs + sgn * 0.16f, 2.62f, 0f), 43.6f, false, "Platform");
                OrdiaT4StageBuilder.Cube(stageRoot, "WallBase_EW" + s, new Vector3(xs + sgn * 0.05f, 0.35f, 0f), new Vector3(0.12f, 0.7f, 43.6f), Quaternion.identity, "Cover");
                for (int i = -3; i <= 3; i++)
                {
                    float z = i * 6.2f;
                    OrdiaT4StageBuilder.Cube(stageRoot, "WallPanel_EW" + s, new Vector3(xs + sgn * 0.06f, 5.1f, z), new Vector3(0.12f, 2.6f, 4.6f), Quaternion.identity, "Platform");
                    OrdiaT4StageBuilder.Cube(stageRoot, "WallConduit_EW" + s, new Vector3(xs + sgn * 0.16f, 5.2f, z + 3.1f), new Vector3(0.22f, 7.4f, 0.22f), Quaternion.identity, "Cover");
                }
                AddGlowBar("WallLight_EW" + s, new Vector3(xs + sgn * 0.1f, 8.15f, 0f), new Vector3(0.06f, 0.12f, 43f), new Color(0.55f, 0.85f, 1f), 1.3f);
            }
            // 区画壁 H1（z=-11.5）: 巾木 + ゲート上部のライン灯 + ゲート脇のジャム灯
            float[] h1SegX = { -11.2f, 9.5f, -21.75f, 20.75f };
            float[] h1SegW = { 14.4f, 11.0f, 0.5f, 2.5f };
            for (int i = 0; i < h1SegX.Length; i++)
            {
                OrdiaT4StageBuilder.Cube(stageRoot, "H1Base" + i, new Vector3(h1SegX[i], 0.35f, -11.73f), new Vector3(h1SegW[i], 0.7f, 0.08f), Quaternion.identity, "Cover");
                OrdiaT4StageBuilder.Cube(stageRoot, "H1BaseN" + i, new Vector3(h1SegX[i], 0.35f, -11.27f), new Vector3(h1SegW[i], 0.7f, 0.08f), Quaternion.identity, "Cover");
            }
            AddGlowBar("GateLightMain", new Vector3(0f, 2.95f, -11.73f), new Vector3(7.6f, 0.1f, 0.06f), new Color(1f, 0.8f, 0.35f), 1.6f);
            AddGlowBar("GateLightW", new Vector3(-19.95f, 2.95f, -11.73f), new Vector3(2.9f, 0.1f, 0.06f), new Color(1f, 0.8f, 0.35f), 1.6f);
            AddGlowBar("GateLightE", new Vector3(17.25f, 2.95f, -11.73f), new Vector3(4.2f, 0.1f, 0.06f), new Color(1f, 0.8f, 0.35f), 1.6f);
            // 区画壁 V_W（x=-7.5）: 中央側フェースのパネル + 巾木
            OrdiaT4StageBuilder.Cube(stageRoot, "VWPanelA", new Vector3(-7.24f, 3.3f, 3.2f), new Vector3(0.1f, 2.2f, 6.4f), Quaternion.identity, "Platform");
            OrdiaT4StageBuilder.Cube(stageRoot, "VWPanelB", new Vector3(-7.24f, 3.3f, -4.8f), new Vector3(0.1f, 2.2f, 6.4f), Quaternion.identity, "Platform");
            OrdiaT4StageBuilder.Cube(stageRoot, "VWPanelC", new Vector3(-7.24f, 3.3f, 18.6f), new Vector3(0.1f, 2.2f, 4.4f), Quaternion.identity, "Platform");
            AddGlowBar("VWDoorLight", new Vector3(-7.48f, 2.95f, 14.75f), new Vector3(0.06f, 0.1f, 3.3f), new Color(1f, 0.8f, 0.35f), 1.6f);
            // 区画壁 V_E（x=13.25）: 中央側フェースのパネル + ドア灯
            OrdiaT4StageBuilder.Cube(stageRoot, "VEPanelA", new Vector3(12.99f, 3.3f, 1.8f), new Vector3(0.1f, 2.2f, 6.0f), Quaternion.identity, "Platform");
            OrdiaT4StageBuilder.Cube(stageRoot, "VEPanelB", new Vector3(12.99f, 3.3f, 12.4f), new Vector3(0.1f, 2.2f, 6.0f), Quaternion.identity, "Platform");
            AddGlowBar("VEDoorLightS", new Vector3(13.0f, 2.95f, -6.25f), new Vector3(0.06f, 0.1f, 3.3f), new Color(1f, 0.8f, 0.35f), 1.6f);
            AddGlowBar("VEDoorLightN", new Vector3(13.0f, 2.95f, 20.3f), new Vector3(0.06f, 0.1f, 3.2f), new Color(1f, 0.8f, 0.35f), 1.6f);
        }

        /// <summary>司令室（入口ホール）の追加プロップ：司令卓・壁モニタ・ルームランナー。</summary>
        private void AddCommandRoom()
        {
            // 司令卓2台（スポーン地点の後方、正面は部屋を見据える）
            AddEnvProp("prop_command_table", new Vector3(-2.4f, 0f, -19.6f), 0f, 1.05f);
            AddEnvProp("prop_command_table", new Vector3(2.4f, 0f, -19.6f), 0f, 1.05f);
            AddEnvProp("workstation", new Vector3(5.6f, 0f, -21.0f), 0f, 1.15f);
            AddEnvProp("prop_cable_spool", new Vector3(-11.6f, 0f, -20.8f), 10f, 1.0f);
            // H1 区画壁（南面）に壁モニタ（開始時の正面＝メインゲート上に1枚＋左右4枚）
            AddEnvProp("prop_wall_screen", new Vector3(0f, 3.15f, -11.88f), 180f, 1.8f, false);
            AddEnvProp("prop_wall_screen", new Vector3(-14.6f, 2.95f, -11.88f), 180f, 1.5f, false);
            AddEnvProp("prop_wall_screen", new Vector3(-8.4f, 2.95f, -11.88f), 180f, 1.5f, false);
            AddEnvProp("prop_wall_screen", new Vector3(8.6f, 2.95f, -11.88f), 180f, 1.5f, false);
            AddEnvProp("prop_wall_screen", new Vector3(14.6f, 2.95f, -11.88f), 180f, 1.5f, false);
            // 南壁の大型モニタ（背後の壁）
            AddEnvProp("prop_wall_screen", new Vector3(0f, 3.0f, -21.84f), 0f, 2.2f, false);
            // ルームランナー（当たり判定なし・踏んでいるかを判定）
            treadmillCenter = new Vector3(4.4f, 0f, -18.3f);
            treadmillHalfExtents = new Vector3(1.25f, 1.6f, 0.5f);
            AddEnvProp("prop_treadmill", treadmillCenter, 90f, 0.85f, false);
            AddGroundProp("fx_scorch_b", new Vector3(4.4f, 0.03f, -16.4f), 0f, 1.6f);
        }

        /// <summary>世界観の情景プロップ +20個（区画ごとに配置）。</summary>
        private void AddWorldProps()
        {
            // INGRESS（司令室）外周
            AddEnvProp("prop_cable_spool", new Vector3(-20.6f, 0f, -19.4f), 20f, 1.0f);
            AddEnvProp("stage_crates", new Vector3(-19.2f, 0f, -13.4f), 30f, 1.5f);
            AddEnvProp("comm_antenna", new Vector3(-20.4f, 0f, -17.0f), 0f, 1.8f);
            // WEST（制御ブロック・地上）
            AddEnvProp("stage_crates", new Vector3(-20.9f, 0f, 10.6f), 30f, 1.5f);
            AddEnvProp("stage_pipes", new Vector3(-19.6f, 0f, 18.8f), 90f, 2.4f);
            AddEnvProp("stage_console", new Vector3(-10.2f, 0f, 19.2f), 0f, 1.25f);
            // CONTROL（L2 室内）
            AddEnvProp("prop_cable_spool", new Vector3(-16.2f, 4.4f, -0.4f), 0f, 1.0f);
            AddEnvProp("comm_antenna", new Vector3(-9.8f, 4.4f, -2.6f), 20f, 1.8f);
            // POWER
            AddEnvProp("prop_cable_spool", new Vector3(18.8f, 0f, 13.0f), 30f, 1.0f);
            AddEnvProp("stage_crates", new Vector3(20.2f, 0f, -1.9f), 25f, 1.5f);
            AddEnvProp("comm_antenna", new Vector3(15.0f, 0f, -9.6f), 10f, 1.8f);
            AddEnvProp("stage_pipes", new Vector3(18.0f, 0f, 16.4f), 0f, 2.4f);
            // CENTRAL（地上）
            AddEnvProp("stage_pipes", new Vector3(11.4f, 0f, 6.2f), 90f, 2.4f);
            AddEnvProp("prop_cable_spool", new Vector3(-4.8f, 0f, 6.4f), 40f, 1.0f);
            AddEnvProp("stage_crates", new Vector3(-4.9f, 0f, 18.8f), 10f, 1.5f);
            AddEnvProp("comm_antenna", new Vector3(12.2f, 0f, 4.2f), 0f, 1.8f);
            // CENTRAL（L1 室内）
            AddEnvProp("stage_pipes", new Vector3(1.4f, 2.8f, 10.8f), 90f, 2.4f);
            AddEnvProp("prop_cable_spool", new Vector3(10.6f, 2.8f, 10.2f), 20f, 1.0f);
            // CENTRAL 北
            AddEnvProp("stage_crates", new Vector3(8.2f, 0f, 21.0f), -15f, 1.5f);
            // WEST 北
            AddEnvProp("stage_console", new Vector3(-16.4f, 0f, 20.4f), 0f, 1.25f);
        }

        /// <summary>ゾーン効果を遮るのは壁・構造物（Stage 直下の構造キューブ）だけ。プロップの当たり判定では遮らない。</summary>
        private bool IsSightBlocker(Collider col)
        {
            if (col == null) return false;
            Transform t = col.transform;
            if (t.parent != stageRoot) return false;
            string n = t.name;
            return n.StartsWith("Wall") || n.StartsWith("H1_") || n.StartsWith("VW_") || n.StartsWith("VE_")
                || n.StartsWith("L1Room") || n.StartsWith("L2Room") || n.StartsWith("L1Skirt") || n.StartsWith("L2Skirt")
                || n.StartsWith("RampL1_Cor") || n.StartsWith("RampL2_Cor") || n.StartsWith("PlatformL");
        }

        private void AddPartition(string name, Vector3 pos, Vector3 size)
        {
            OrdiaT4StageBuilder.Cube(stageRoot, name, pos, size, Quaternion.identity, "Platform");
        }

        private void AddLintel(string name, Vector3 pos, Vector3 size)
        {
            OrdiaT4StageBuilder.Cube(stageRoot, name, pos, size, Quaternion.identity, "Cover");
        }

        /// <summary>SOL の待機ベイ（入口ホール東側）。SOL は出動までここに立っている。</summary>
        private void AddSolBay()
        {
            solBayPos = new Vector3(8.5f, 0f, -18.2f);
            Transform bay = new GameObject("SolStandbyBay").transform;
            bay.SetParent(stageRoot, false);
            bay.position = solBayPos;
            OrdiaT4StageBuilder.Cylinder(bay, "Pad", new Vector3(0f, 0.03f, 0f), new Vector3(2.8f, 0.03f, 2.8f), "Cover");
            OrdiaT4StageBuilder.Cube(bay, "Stripe", new Vector3(0f, 0.075f, 1.32f), new Vector3(2.6f, 0.02f, 0.2f), Quaternion.identity, "AccentAmber");
            OrdiaT4StageBuilder.Cube(bay, "Stripe2", new Vector3(0f, 0.075f, -1.32f), new Vector3(2.6f, 0.02f, 0.2f), Quaternion.identity, "AccentAmber");
            OrdiaT4StageBuilder.Cube(bay, "Back", new Vector3(0f, 1.35f, -1.55f), new Vector3(3.2f, 2.7f, 0.22f), Quaternion.identity, "Platform");
            OrdiaT4StageBuilder.Cube(bay, "PostW", new Vector3(-1.65f, 1.45f, -1.5f), new Vector3(0.26f, 2.9f, 0.4f), Quaternion.identity, "Cover");
            OrdiaT4StageBuilder.Cube(bay, "PostE", new Vector3(1.65f, 1.45f, -1.5f), new Vector3(0.26f, 2.9f, 0.4f), Quaternion.identity, "Cover");
            OrdiaT4StageBuilder.Cube(bay, "Top", new Vector3(0f, 2.82f, -1.5f), new Vector3(3.6f, 0.28f, 0.44f), Quaternion.identity, "Cover");
            OrdiaT4StageBuilder.Cube(bay, "LightBar", new Vector3(0f, 2.62f, -1.32f), new Vector3(2.6f, 0.14f, 0.1f), Quaternion.identity, "AccentAmber");
            GameObject l = new GameObject("BayLight");
            l.transform.SetParent(bay, false);
            l.transform.localPosition = new Vector3(0f, 2.3f, 0.4f);
            var li = l.AddComponent<Light>();
            li.type = LightType.Point;
            li.color = new Color(1f, 0.78f, 0.35f);
            li.range = 7.5f;
            li.intensity = 1.3f;
            li.shadows = LightShadows.None;
        }

        private void AddGroundProp(string key, Vector3 pos, float yaw, float footprint)
        {
            GameObject go = OrdiaT4StageBuilder.GroundPropVisual(key, pos, yaw, footprint);
            if (go != null) go.transform.SetParent(stageRoot, true);
        }

        private void AddEnvProp(string key, Vector3 pos, float yaw, float height, bool collide = true)
        {
            GameObject go = OrdiaT4StageBuilder.EnvVisual(key, pos, yaw, height);
            go.transform.SetParent(stageRoot, true);
            if (collide) OrdiaT4StageBuilder.AddFitCollider(go);
        }

        /// <summary>
        /// ランプを片面壁＋天井付きの通路（トンネル）にする。frame のローカル座標（ランプ中心・スロープ回転）で
        /// 側壁と天井を置くので、勾配に沿って平行に伸びる。wallDepth は壁の下端を床上から伸ばす量（埋まる分を含む）。
        /// </summary>
        private void AddRampCorridor(string tag, Vector3 rampCenter, Quaternion rampRot, float zMin, float zMax, float roofClearance, float wallDepth)
        {
            Transform frame = new GameObject(tag + "_Corridor").transform;
            frame.SetParent(stageRoot, false);
            frame.position = rampCenter;
            frame.rotation = rampRot;
            float len = zMax - zMin;
            float zc = (zMin + zMax) * 0.5f;
            float roofBottom = 0.15f + roofClearance;   // ランプ表面(ローカル y=0.15)から天井裏面まで
            float roofThick = 0.25f;
            float wallTop = roofBottom + roofThick;
            float wallH = wallTop + wallDepth;
            float wallCenter = (wallTop - wallDepth) * 0.5f;
            OrdiaT4StageBuilder.Cube(frame, tag + "_CorWallW", new Vector3(-2.1f, wallCenter, zc), new Vector3(0.4f, wallH, len), Quaternion.identity, "Platform");
            OrdiaT4StageBuilder.Cube(frame, tag + "_CorWallE", new Vector3(2.1f, wallCenter, zc), new Vector3(0.4f, wallH, len), Quaternion.identity, "Platform");
            OrdiaT4StageBuilder.Cube(frame, tag + "_CorRoof", new Vector3(0f, roofBottom + roofThick * 0.5f, zc), new Vector3(4.7f, roofThick, len), Quaternion.identity, "Platform");
            // 天井の縁にアンバーのライン（通路の入口が読めるように）
            OrdiaT4StageBuilder.Cube(frame, tag + "_CorTrimW", new Vector3(-2.33f, roofBottom - 0.03f, zc), new Vector3(0.05f, 0.09f, len), Quaternion.identity, "AccentAmber");
            OrdiaT4StageBuilder.Cube(frame, tag + "_CorTrimE", new Vector3(2.33f, roofBottom - 0.03f, zc), new Vector3(0.05f, 0.09f, len), Quaternion.identity, "AccentAmber");
            // 内部灯（天井裏に2灯）
            for (int i = 0; i < 2; i++)
            {
                GameObject l = new GameObject(tag + "_CorLight" + i);
                l.transform.SetParent(frame, false);
                l.transform.localPosition = new Vector3(0f, roofBottom - 0.18f, zMin + len * (0.27f + 0.46f * i));
                var li = l.AddComponent<Light>();
                li.type = LightType.Point;
                li.color = new Color(1f, 0.93f, 0.82f);
                li.range = 6.5f;
                li.intensity = 1.15f;
                li.shadows = LightShadows.None;
            }
        }

        private AgentMachine CreateAgent(string agentName, string cap, float moveSpeed, float rate, bool temporary, Vector3 dock, string visualKey, string accentMat, float visualYaw = 0f)
        {
            GameObject go = new GameObject(agentName);
            go.transform.position = dock;
            var agent = go.AddComponent<AgentMachine>();
            GameObject visual = OrdiaT4StageBuilder.AgentVisual(visualKey, accentMat, 1.7f);
            agent.Init(agentName, cap, moveSpeed, rate, temporary, dock, visual, OrdiaT4StageBuilder.AccentColor(accentMat), visualYaw);
            return agent;
        }

        private IncidentSite AddRoot(string id, string title, string subtitle, Vector3 pos, string accentMat, string modelKey = "", float modelHeight = 1.2f, float modelYaw = 0f)
        {
            GameObject go = new GameObject("Root_" + id);
            go.transform.position = pos;
            var site = go.AddComponent<IncidentSite>();
            site.id = id;
            site.title = title;
            site.isCascade = false;
            site.workNeeded = RootWork;
            site.zoneRadius = 0f;

            float beaconY = 1.7f;
            GameObject model = null;
            if (!string.IsNullOrEmpty(modelKey))
            {
                model = OrdiaT4StageBuilder.EnvVisual(modelKey, pos, modelYaw, modelHeight);
                if (model != null && model.GetComponentInChildren<Renderer>() != null)
                {
                    model.transform.SetParent(stageRoot, true);
                    OrdiaT4StageBuilder.AddFitCollider(model);
                    beaconY = modelHeight + 0.35f;
                }
                else
                {
                    if (model != null) Object.Destroy(model);
                    model = null;
                }
            }
            if (model == null)
            {
                GameObject pillar = OrdiaT4StageBuilder.Cylinder(go.transform, "Marker", new Vector3(0f, 0.6f, 0f), new Vector3(0.5f, 0.6f, 0.5f), accentMat);
                pillar.transform.localRotation = Quaternion.identity;
            }
            OrdiaT4StageBuilder.Cube(go.transform, "Beacon", new Vector3(0f, beaconY, 0f), new Vector3(0.55f, 0.12f, 0.55f), Quaternion.Euler(0f, 45f, 0f), accentMat);

            site.standPoint = ComputeStandPoint(pos);
            site.level = LevelOf(MarkerGroundY(pos));
            AddLevelShaft(site, pos, accentMat);

            // accident effect at the root site (always on while the incident is open)
            AccidentKind fxKind = id == "A" ? AccidentKind.Cold
                : (id == "B" ? AccidentKind.Fire
                : (id == "C" ? AccidentKind.NoOxygen : AccidentKind.SystemLock));
            IncidentFx.Create(go.transform, fxKind, 1.35f, beaconY + 0.2f, OrdiaT4StageBuilder.Mat(accentMat));

            roots.Add(site);
            humanHelped.Add(false);
            return site;
        }

        private IncidentSite AddCascade(string id, string title, AccidentKind kind, IncidentSite parent, Vector3 pos, float delay, string accentMat)
        {
            GameObject go = new GameObject("Cascade_" + id);
            go.transform.position = pos;
            var site = go.AddComponent<IncidentSite>();
            site.id = id;
            site.title = title;
            site.isCascade = true;
            site.kind = kind;
            site.parent = parent;
            site.triggerDelay = delay;
            site.cascadeAt = delay;
            site.workNeeded = CascadeWork;
            site.zoneRadius = 4.5f;

            GameObject pillar = OrdiaT4StageBuilder.Cylinder(go.transform, "Marker", new Vector3(0f, 0.45f, 0f), new Vector3(0.35f, 0.45f, 0.35f), accentMat);
            pillar.transform.localRotation = Quaternion.identity;
            OrdiaT4StageBuilder.Cube(go.transform, "Beacon", new Vector3(0f, 1.25f, 0f), new Vector3(0.4f, 0.1f, 0.4f), Quaternion.Euler(0f, 45f, 0f), accentMat);

            site.standPoint = ComputeStandPoint(pos);
            site.level = LevelOf(MarkerGroundY(pos));
            AddLevelShaft(site, pos, accentMat);

            // accident effect: hidden until this cascade activates. Cascades are bigger, brighter and pass through walls' sight lines.
            IncidentFx cfx = IncidentFx.Create(go.transform, kind, 3.1f, 2.8f, OrdiaT4StageBuilder.Mat(accentMat), 0, true);
            cfx.gameObject.SetActive(false);
            cascadeFx.Add(cfx);
            if (kind == AccidentKind.NoOxygen)
            {
                // the zone itself reads as NO OXYGEN before the push-back even triggers.
                // 見た目のシェルは押し戻し境界より少し内側にして、境界に立っても画面が覆われないようにする
                HazardZoneFx.Create(cfx.transform, Mathf.Max(1f, site.zoneRadius - 0.25f), 2.3f, new Color(0.62f, 0.36f, 1f));
            }

            cascades.Add(site);
            return site;
        }

        /// <summary>高所のマーカーが「地上のどこにあるか」を示す縦線と床のリング。</summary>
        private void AddLevelShaft(IncidentSite site, Vector3 markerPos, string accentMat)
        {
            float groundY = MarkerGroundY(markerPos);
            if (markerPos.y - groundY < 0.3f) return;
            LineRenderer lr = OrdiaT4StageBuilder.CreateLine(stageRoot, "LevelShaft_" + site.id, 0.07f);
            lr.positionCount = 2;
            lr.enabled = true;
            lr.sharedMaterial = OrdiaT4StageBuilder.Mat(accentMat);
            lr.startColor = Color.white;
            lr.endColor = Color.white;
            lr.SetPosition(0, new Vector3(markerPos.x, groundY + 0.02f, markerPos.z));
            lr.SetPosition(1, markerPos);
            OrdiaT4StageBuilder.Cylinder(stageRoot, "LevelRing_" + site.id,
                new Vector3(markerPos.x, groundY + 0.03f, markerPos.z), new Vector3(1.6f, 0.015f, 1.6f), accentMat);
        }

        private void AddPickup(ItemKind kind, Vector3 pos)
        {
            GameObject go = new GameObject("Pickup_" + kind);
            go.transform.position = pos;
            go.transform.SetParent(stageRoot, false);
            go.transform.position = pos;
            string mat = ItemMat(kind);
            OrdiaT4StageBuilder.Cylinder(go.transform, "Pad", new Vector3(0f, 0.06f, 0f), new Vector3(0.9f, 0.05f, 0.9f), mat);
            GameObject artRoot = new GameObject("Art");
            artRoot.transform.SetParent(go.transform, false);
            artRoot.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            GameObject art = OrdiaT4StageBuilder.PickupVisual(ItemArtKey(kind), 0.6f);
            if (art != null)
            {
                art.transform.SetParent(artRoot.transform, false);
                art.transform.localPosition = Vector3.zero;
            }
            else
            {
                OrdiaT4StageBuilder.Cube(artRoot.transform, "Item", new Vector3(0f, 0.12f, 0f), new Vector3(0.34f, 0.34f, 0.34f), Quaternion.Euler(25f, 35f, 0f), mat);
            }
            pickupArt.Add(artRoot.transform);
            pickupObjects.Add(go);
            pickupKinds.Add(kind);
            pickupTaken.Add(false);
        }

        private void BuildNavMesh()
        {
            try
            {
                Physics.SyncTransforms();
                Bounds bounds = new Bounds(new Vector3(0f, 4f, 0f), new Vector3(52f, 16f, 52f));
                NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
                settings.agentRadius = 0.45f;
                settings.agentHeight = 1.7f;
                settings.agentSlope = 45f;
                settings.agentClimb = 0.5f;
                settings.minRegionArea = 2f;
                var sources = new List<NavMeshBuildSource>();
                var markups = new List<NavMeshBuildMarkup>();
                NavMeshBuilder.CollectSources(bounds, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, markups, sources);
                navData = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
                if (navData != null)
                {
                    navInstance = NavMesh.AddNavMeshData(navData);
                    Debug.Log("ORDIA_NAV: built, sources=" + sources.Count);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("ORDIA_NAV: bake failed (agents fall back to direct movement): " + e.Message);
            }
        }

        private static int LevelOf(float groundY)
        {
            if (groundY < 1.0f) return 0;
            if (groundY < 3.2f) return 1;
            return 2;
        }

        /// <summary>地面の高さをレイで実測する（y 基準は originY）。</summary>
        private static float SampleGroundBelow(Vector3 xz, float originY)
        {
            Physics.SyncTransforms();
            RaycastHit hit;
            if (Physics.Raycast(new Vector3(xz.x, originY, xz.z), Vector3.down, out hit, 30f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point.y;
            return originY;
        }

        /// <summary>インシデントのそば（障害物を避けた平地）にエージェントロボの立ち位置を作る。</summary>
        private static float MarkerGroundY(Vector3 markerPos)
        {
            return SampleGroundBelow(markerPos, markerPos.y + 0.1f);
        }

        private static Vector3 ComputeStandPoint(Vector3 markerPos)
        {
            float groundY = MarkerGroundY(markerPos);
            Vector3 toCenter = new Vector3(-markerPos.x, 0f, -markerPos.z);
            if (toCenter.sqrMagnitude < 0.01f) toCenter = Vector3.forward;
            toCenter.Normalize();
            float[] yaws = { 0f, 45f, -45f, 90f, -90f, 135f, -135f, 180f };
            for (int i = 0; i < yaws.Length; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, yaws[i], 0f) * toCenter;
                Vector3 flat = markerPos + dir * 1.4f;
                float y = SampleGroundBelow(flat, groundY + 2.5f);
                if (Mathf.Abs(y - groundY) < 0.75f) return new Vector3(flat.x, y, flat.z);
            }
            return new Vector3(markerPos.x, groundY, markerPos.z);
        }

        private bool AssignAgent(AgentMachine agent, IncidentSite site)
        {
            if (compute < agent.dispatchCost) return false;
            compute -= agent.dispatchCost;
            agent.Assign(site);
            site.assignedAgent = agent;
            site.phase = IncidentPhase.AgentEnRoute;
            return true;
        }

        // ------------------------------------------------------------------ flow

        private void StartRun()
        {
            phase = Phase.Playing;
            elapsed = 0f;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            AgentMachine.SimulationRunning = true;
            for (int i = 0; i < agents.Count && i < roots.Count; i++)
            {
                if (agents[i].target == null) AssignAgent(agents[i], roots[i]);
            }
            ShowBanner(OrdiaT4Loc.T("b_start"));
        }

        private void StartDebugMode()
        {
            debugMode = true;
            phase = Phase.Playing;
            elapsed = 0f;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            AgentMachine.SimulationRunning = false;
            if (player != null) player.InputEnabled = true;
            ShowBanner(OrdiaT4Loc.T("debug_banner"));
            Debug.Log("ORDIA_DEBUG: free walk mode entered");
        }

        private static readonly string[] ThanksLines =
        {
            "Thanks, Admin. I couldn't have cleared this one alone.",
            "Appreciate the backup. Systems are nominal again.",
            "Clean save, Admin. Logging it as a joint fix.",
            "Thanks for watching my back. Resuming patrol.",
            "Good call, Admin. That saved the sector."
        };

        /// <summary>プレイヤーが支援・救助してインシデントが解決したとき、エージェントロボから EN で感謝のひとこと。</summary>
        private void SayThanks(AgentMachine agent)
        {
            if (agent == null) return;
            string line = ThanksLines[thanksCounter % ThanksLines.Length];
            thanksCounter++;
            thanksAgent = agent;
            thanksText = agent.agentName + ": \"" + line + "\"";
            thanksUntil = Time.time + 4.5f;
            Debug.Log("ORDIA_THANKS: " + thanksText);
        }

        private void Restart()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void ApplyMenuState()
        {
            if (menuPage != 0)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                if (player != null) player.InputEnabled = false;
            }
            else if (phase == Phase.Playing)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        void Update()
        {
            var kb = Keyboard.current;
            float dt = Time.deltaTime;

            if (kb != null && kb.tabKey.wasPressedThisFrame)
            {
                menuPage = (menuPage + 1) % 3;
                ApplyMenuState();
            }
            if (kb != null && kb.lKey.wasPressedThisFrame) OrdiaT4Loc.Toggle();
            if (menuPage != 0)
            {
                if (kb != null)
                {
                    if (kb.digit1Key.wasPressedThisFrame) { menuPage = 1; ApplyMenuState(); }
                    else if (kb.digit2Key.wasPressedThisFrame) { menuPage = 2; ApplyMenuState(); }
                    else if (kb.tKey.wasPressedThisFrame) { Restart(); return; }
                    else if (kb.leftArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame
                             || kb.qKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame)
                    {
                        menuPage = menuPage == 1 ? 2 : 1;
                        ApplyMenuState();
                    }
                }
                if (player != null) player.InputEnabled = false;
                return;
            }

            if (phase == Phase.Title)
            {
                if (kb != null && kb.dKey.wasPressedThisFrame)
                {
                    StartDebugMode();
                    return;
                }
                if ((kb != null && kb.enterKey.wasPressedThisFrame)
                    || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame))
                {
                    StartRun();
                }
                return;
            }

            if (phase == Phase.Cleared || phase == Phase.TimeUp || phase == Phase.AdminDown)
            {
                AgentMachine.SimulationRunning = false;
                if (kb != null && kb.rKey.wasPressedThisFrame) Restart();
                return;
            }

            if (kb != null && kb.rKey.wasPressedThisFrame) { Restart(); return; }
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            if (!DebugAutoRun && Cursor.lockState != CursorLockMode.Locked)
            {
                if (player != null) player.InputEnabled = false;
                if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
                return;
            }

            if (player != null) player.InputEnabled = true;

            if (debugMode)
            {
                if (kb != null && kb.rKey.wasPressedThisFrame) Restart();
                return;
            }
            elapsed += dt;

            // ---- verification log: player position / A-L0 and C4-L0 proximity ----
            playerLogTimer -= dt;
            if (playerLogTimer <= 0f && player != null)
            {
                playerLogTimer = 1.5f;
                Vector3 lp = player.transform.position;
                bool underL1 = lp.x > -1f && lp.x < 13f && lp.z > 8f && lp.z < 18f && lp.y < 2f;
                Debug.Log("ORDIA_PLAYER: t=" + elapsed.ToString("F1")
                    + " pos=(" + lp.x.ToString("F1") + "," + lp.y.ToString("F1") + "," + lp.z.ToString("F1") + ")"
                    + " underL1=" + (underL1 ? "Y" : "N")
                    + " nearC4=" + (Vector3.Distance(lp, new Vector3(2f, 0.05f, 12f)) < 3f ? "Y" : "N")
                    + " nearA=" + (Vector3.Distance(lp, new Vector3(10f, 0.05f, 19f)) < 3f ? "Y" : "N"));
            }

            // ---- temporary agent (SOL) deployment ----
            if (!tempDeployed && elapsed >= TempActivateAt)
            {
                IncidentSite target = null;
                for (int i = 0; i < roots.Count; i++)
                {
                    if (!roots[i].resolved && roots[i].assignedAgent == null) { target = roots[i]; break; }
                }
                if (target != null)
                {
                    if (compute >= tempAgent.dispatchCost)
                    {
                        tempDeployed = true;
                        tempRemaining = TempLifeSeconds;
                        AssignAgent(tempAgent, target);
                        Debug.Log("ORDIA_SOL: deployed from standby bay to " + target.id);
                        ShowBanner(OrdiaT4Loc.F("b_temp_deployed", target.id));
                    }
                    else if (!tempBlockedNotified)
                    {
                        tempBlockedNotified = true;
                        ShowBanner(OrdiaT4Loc.T("b_sol_hold"));
                    }
                }
            }
            if (tempDeployed && tempRemaining > 0f)
            {
                tempRemaining -= dt;
                if (tempRemaining <= 0f)
                {
                    if (tempAgent.phase != AgentPhase.Stopped)
                    {
                        if (tempAgent.target != null && !tempAgent.target.resolved && tempAgent.target.assignedAgent == tempAgent)
                        {
                            tempAgent.target.assignedAgent = null;
                        }
                        tempAgent.Withdraw();
                        Debug.Log("ORDIA_SOL: shift over, returning to standby bay");
                        ShowBanner(OrdiaT4Loc.T("b_sol_withdrawn"));
                    }
                }
            }

            // ---- player focus ----
            Vector3 ppos = player != null ? player.transform.position : Vector3.zero;
            focusRoot = null;
            float best = SupportRadius;
            for (int i = 0; i < roots.Count; i++)
            {
                if (roots[i].resolved) continue;
                float d = Vector3.Distance(ppos + Vector3.up * 0.8f, roots[i].MarkerPosition + Vector3.up * 0.7f);
                if (d < best) { best = d; focusRoot = roots[i]; }
            }
            focusCascade = null;
            best = UseRadius;
            for (int i = 0; i < cascades.Count; i++)
            {
                var c = cascades[i];
                if (c.prevented || c.resolved || !c.cascadeActive) continue;
                float d = Vector3.Distance(ppos + Vector3.up * 0.8f, c.MarkerPosition + Vector3.up * 0.5f);
                if (d < best) { best = d; focusCascade = c; }
            }

            bool eHeld = kb != null && kb.eKey.isPressed;
            bool fPressed = kb != null && kb.fKey.wasPressedThisFrame;

            // ---- system lock effect ----
            bool systemLockActive = false;
            for (int i = 0; i < cascades.Count; i++)
            {
                if (cascades[i].kind == AccidentKind.SystemLock && cascades[i].cascadeActive && !cascades[i].resolved)
                    systemLockActive = true;
            }

            // ---- energy runner（ルームランナー）: 乗っている間は演算余力の充填が倍率アップ ----
            Vector3 tp = player.transform.position;
            onTreadmill = Mathf.Abs(tp.x - treadmillCenter.x) <= treadmillHalfExtents.x
                && Mathf.Abs(tp.z - treadmillCenter.z) <= treadmillHalfExtents.z
                && Mathf.Abs(tp.y - treadmillCenter.y) <= 0.8f;

            // 演算余力の回復（システムロック中は半減、ランナー乗車中はブースト）
            compute = Mathf.Min(ComputeMax, compute + ComputeRegenPerSecond * dt * (systemLockActive ? 0.5f : 1f) * (onTreadmill ? ComputeRegenMulOnTreadmill : 1f));

            // ---- root incidents ----
            for (int i = 0; i < roots.Count; i++)
            {
                var r = roots[i];
                if (r.resolved) continue;
                var ag = r.assignedAgent;
                float rate = 0f;
                if (ag != null && ag.hasArrived && ag.phase != AgentPhase.Stopped)
                {
                    rate += ag.workRate;
                    ag.phase = AgentPhase.Working;
                }
                if (r == focusRoot && eHeld)
                {
                    rate += HumanWorkRate;
                    if (!eHeldFirst[i]) { eHeldFirst[i] = true; supportOps++; }
                    if (i < humanHelped.Count) humanHelped[i] = true;
                }
                if (systemLockActive) rate *= 0.5f;
                r.progress += rate * dt;
                if (r.progress >= r.workNeeded)
                {
                    r.progress = r.workNeeded;
                    r.resolved = true;
                    clearedRoots++;
                    bool helped = i < humanHelped.Count && humanHelped[i];
                    if (ag != null && ag.phase != AgentPhase.Stopped) ag.SendHome();
                    if (helped) SayThanks(ag);
                    // prevent pending cascades
                    for (int k = 0; k < cascades.Count; k++)
                    {
                        var c = cascades[k];
                        if (c.parent == r && !c.cascadeActive && !c.resolved && !c.prevented)
                        {
                            c.prevented = true;
                            preventedCount++;
                            ShowBanner(OrdiaT4Loc.F("b_prevented", c.id, OrdiaT4Loc.Incident(c.id, c.title)));
                        }
                    }
                    ShowBanner(OrdiaT4Loc.F("b_root_resolved", r.id));
                }
            }

            // ---- cascades ----
            for (int i = 0; i < cascades.Count; i++)
            {
                var c = cascades[i];
                if (c.prevented || c.resolved) continue;

                if (!c.cascadeActive)
                {
                    if (elapsed >= c.cascadeAt) ActivateCascade(c);
                    continue;
                }

                // agent work on this cascade
                var ag = c.assignedAgent;
                if (ag != null && ag.phase != AgentPhase.Stopped)
                {
                    if (ag.hasArrived)
                    {
                        ag.phase = AgentPhase.Working;
                        c.progress += ag.workRate * dt;
                        if (c.progress >= c.workNeeded)
                        {
                            c.progress = c.workNeeded;
                            ResolveCascade(c, false);
                        }
                    }
                }
            }

            // ---- dispatch idle agents to active cascades ----
            for (int i = 0; i < cascades.Count; i++)
            {
                var c = cascades[i];
                if (!c.cascadeActive || c.resolved || c.prevented || c.assignedAgent != null) continue;
                AgentMachine idle = null;
                for (int a = 0; a < agents.Count; a++)
                {
                    if (agents[a].phase == AgentPhase.Docked || agents[a].phase == AgentPhase.Done) { idle = agents[a]; break; }
                }
                if (idle == null && tempAgent != null && tempDeployed && tempRemaining > 0f
                    && (tempAgent.phase == AgentPhase.Docked || tempAgent.phase == AgentPhase.Done))
                {
                    idle = tempAgent;
                }
                if (idle != null) AssignAgent(idle, c);
            }

            // ---- item use (F) ----
            if (fPressed && focusCascade != null)
            {
                ItemKind need = RequiredItem(focusCascade.kind);
                int idx = inventory.IndexOf(need);
                if (idx >= 0)
                {
                    inventory.RemoveAt(idx);
                    ResolveCascade(focusCascade, true);
                }
                else
                {
                    ShowBanner(OrdiaT4Loc.F("b_item_required", ItemName(need)));
                }
            }

            // ---- pickup spin ----
            for (int i = 0; i < pickupArt.Count && i < pickupObjects.Count; i++)
            {
                if (pickupTaken[i] || pickupArt[i] == null) continue;
                pickupArt[i].Rotate(0f, 45f * dt, 0f, Space.World);
            }

            // ---- pickups: stand near one and press [E] ----
            nearPickupIndex = -1;
            float nearBest = 2.2f;
            for (int i = 0; i < pickupObjects.Count; i++)
            {
                if (pickupTaken[i] || pickupObjects[i] == null) continue;
                Vector3 pp = pickupObjects[i].transform.position;
                float d = Vector3.Distance(new Vector3(ppos.x, 0f, ppos.z), new Vector3(pp.x, 0f, pp.z));
                if (d < nearBest && Mathf.Abs(ppos.y - pp.y) < 2.5f)
                {
                    nearBest = d;
                    nearPickupIndex = i;
                }
            }
            if (kb != null && kb.eKey.wasPressedThisFrame && nearPickupIndex >= 0)
            {
                if (inventory.Count < MaxItems)
                {
                    int i = nearPickupIndex;
                    pickupTaken[i] = true;
                    pickupObjects[i].SetActive(false);
                    inventory.Add(pickupKinds[i]);
                    ShowBanner(OrdiaT4Loc.F("b_picked_up", ItemName(pickupKinds[i]), inventory.Count, MaxItems));
                    nearPickupIndex = -1;
                }
                else
                {
                    ShowBanner(OrdiaT4Loc.T("b_inventory_full"));
                }
            }

            // ---- player debuffs from active cascades ----
            float speedMul = 1f;
            bool hasOxygen = inventory.Contains(ItemKind.OxygenTank);
            for (int i = 0; i < cascades.Count; i++)
            {
                var c = cascades[i];
                if (!c.cascadeActive || c.resolved || c.prevented) continue;
                float d = Vector3.Distance(ppos, c.MarkerPosition);
                // partition walls shield the zones: a hazard only affects you on its own side (line of sight).
                // 遮るのは「壁・構造物」だけ。プロップの当たり判定まで遮る扱いにすると、柱の陰から無酸素域に踏み込めてしまう。
                RaycastHit zhit;
                if (Physics.Linecast(ppos + Vector3.up * 1.15f, c.MarkerPosition + Vector3.up * 0.6f, out zhit, ~0, QueryTriggerInteraction.Ignore)
                    && !zhit.collider.transform.IsChildOf(c.transform) && IsSightBlocker(zhit.collider))
                {
                    continue;
                }
                switch (c.kind)
                {
                    case AccidentKind.Fire:
                        if (d < c.zoneRadius)
                        {
                            hp -= FireDps * dt;
                            if (hp <= 0f)
                            {
                                hp = 0f;
                                EnterAdminDown();
                                return;
                            }
                        }
                        break;
                    case AccidentKind.Cold:
                        if (d < c.zoneRadius) speedMul = Mathf.Min(speedMul, ColdSpeedMul);
                        break;
                    case AccidentKind.NoOxygen:
                        if (d < c.zoneRadius && !hasOxygen)
                        {
                            Vector3 pushDir = ppos - c.MarkerPosition;
                            pushDir.y = 0f;
                            if (pushDir.sqrMagnitude < 0.01f) pushDir = Vector3.back;
                            Vector3 target = c.MarkerPosition + pushDir.normalized * (c.zoneRadius + 0.4f);
                            target.y = ppos.y;
                            player.Teleport(target, player.transform.eulerAngles.y);
                            ShowBanner(OrdiaT4Loc.T("b_no_oxygen"));
                        }
                        break;
                }
            }
            if (player != null) player.SpeedMultiplier = speedMul;

            // ---- wave lines ----
            for (int i = 0; i < cascades.Count; i++)
            {
                var c = cascades[i];
                LineRenderer lr = lines[i];
                Transform[] arrows = i < waveArrows.Count ? waveArrows[i] : null;
                bool show = !c.prevented && !c.resolved && !c.cascadeActive && (c.parent == null || !c.parent.resolved);
                if (!show)
                {
                    if (lr.enabled) lr.enabled = false;
                    if (arrows != null)
                    {
                        for (int a = 0; a < arrows.Length; a++)
                            if (arrows[a].gameObject.activeSelf) arrows[a].gameObject.SetActive(false);
                    }
                    continue;
                }
                if (!lr.enabled) lr.enabled = true;
                float remaining = c.cascadeAt - elapsed;
                float ratio = c.triggerDelay > 0f ? remaining / c.triggerDelay : 0f;
                Material m = ratio > 0.5f ? lineGreen : (ratio > 0.2f ? lineYellow : lineRed);
                if (m != null && lr.sharedMaterial != m) lr.sharedMaterial = m;

                Vector3 from = c.parent != null ? c.parent.MarkerPosition + Vector3.up * 0.9f : c.MarkerPosition;
                Vector3 to = c.MarkerPosition + Vector3.up * 0.6f;
                if (c.kind == AccidentKind.AgentDown && c.parent != null && c.parent.assignedAgent != null)
                {
                    to = c.parent.assignedAgent.transform.position;
                }
                float dist = Vector3.Distance(from, to);
                float arc = 1.8f + dist * 0.14f;
                int n = lr.positionCount;
                for (int k = 0; k < n; k++)
                {
                    float t = k / (float)(n - 1);
                    lr.SetPosition(k, ArcPoint(from, to, arc, t));
                }

                // direction arrows along the arc (billboarded towards the camera, pointing from -> to)
                if (arrows != null)
                {
                    Vector3 camPos = playerCamera != null ? playerCamera.transform.position : Vector3.zero;
                    for (int a = 0; a < arrows.Length; a++)
                    {
                        if (!arrows[a].gameObject.activeSelf) arrows[a].gameObject.SetActive(true);
                        float t = a == 0 ? 0.42f : 0.68f;
                        Vector3 p = ArcPoint(from, to, arc, t);
                        Vector3 p2 = ArcPoint(from, to, arc, Mathf.Min(1f, t + 0.05f));
                        Vector3 tangent = p2 - p;
                        Vector3 away = p - camPos;
                        if (away.sqrMagnitude < 0.0001f) away = Vector3.forward;
                        if (tangent.sqrMagnitude < 0.0001f) tangent = Vector3.up;
                        arrows[a].position = p;
                        arrows[a].rotation = Quaternion.LookRotation(away.normalized, tangent);
                        var mr = arrows[a].GetComponent<MeshRenderer>();
                        if (mr != null && m != null && mr.sharedMaterial != m) mr.sharedMaterial = m;
                    }
                }
            }

            // ---- end conditions ----
            bool allRootsResolved = clearedRoots >= roots.Count;
            bool allCascadesSettled = true;
            for (int i = 0; i < cascades.Count; i++)
            {
                var c = cascades[i];
                if (!c.resolved && !c.prevented) { allCascadesSettled = false; break; }
            }
            if (allRootsResolved && allCascadesSettled)
            {
                phase = Phase.Cleared;
                clearTime = elapsed;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                if (player != null) player.InputEnabled = false;
                return;
            }

            if (elapsed >= SessionSeconds)
            {
                phase = Phase.TimeUp;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                if (player != null) player.InputEnabled = false;
            }
        }

        private bool[] eHeldFirst = new bool[4];

        private void EnterAdminDown()
        {
            phase = Phase.AdminDown;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (player != null) player.InputEnabled = false;
        }

        private void ActivateCascade(IncidentSite c)
        {
            c.cascadeActive = true;
            int fxIndex = cascades.IndexOf(c);
            if (fxIndex >= 0 && fxIndex < cascadeFx.Count && cascadeFx[fxIndex] != null) cascadeFx[fxIndex].gameObject.SetActive(true);
            ShowBanner(OrdiaT4Loc.F("b_cascade", c.id, OrdiaT4Loc.Incident(c.id, c.title)));
            cascadeAlertText = OrdiaT4Loc.F("cascade_alert", c.id, OrdiaT4Loc.Incident(c.id, c.title));
            cascadeAlertUntil = Time.unscaledTime + 3.4f;

            switch (c.kind)
            {
                case AccidentKind.Shutter:
                    if (shutterDoor != null) shutterDoor.Lower();
                    break;
                case AccidentKind.SystemLock:
                    for (int i = 0; i < cascades.Count; i++)
                    {
                        var other = cascades[i];
                        if (other == c || other.cascadeActive || other.resolved || other.prevented) continue;
                        other.cascadeAt = Mathf.Max(elapsed + 3f, other.cascadeAt - 8f);
                    }
                    break;
                case AccidentKind.AgentDown:
                    AgentMachine victim = null;
                    if (c.parent != null && c.parent.assignedAgent != null && c.parent.assignedAgent.phase != AgentPhase.Stopped)
                    {
                        victim = c.parent.assignedAgent;
                    }
                    if (victim == null)
                    {
                        for (int a = 0; a < agents.Count; a++)
                        {
                            if (agents[a].phase == AgentPhase.Working || agents[a].phase == AgentPhase.EnRoute) { victim = agents[a]; break; }
                        }
                    }
                    if (victim != null)
                    {
                        agentDownVictim = victim;
                        victim.StopWorking();
                        c.transform.position = victim.transform.position;
                        ShowBanner(OrdiaT4Loc.F("b_agent_stopped", victim.agentName));
                    }
                    break;
            }
        }

        private void ResolveCascade(IncidentSite c, bool byHumanItem)
        {
            c.resolved = true;
            clearedCascades++;
            int fxIndex = cascades.IndexOf(c);
            if (fxIndex >= 0 && fxIndex < cascadeFx.Count && cascadeFx[fxIndex] != null) cascadeFx[fxIndex].gameObject.SetActive(false);
            if (c.kind == AccidentKind.Shutter && shutterDoor != null) shutterDoor.Raise();
            if (c.kind == AccidentKind.AgentDown && agentDownVictim != null)
            {
                AgentMachine revived = agentDownVictim;
                revived.Revive();
                agentDownVictim = null;
                if (byHumanItem) SayThanks(revived);
            }
            if (byHumanItem && c.assignedAgent != null) SayThanks(c.assignedAgent);
            if (c.assignedAgent != null && c.assignedAgent.phase != AgentPhase.Stopped) c.assignedAgent.SendHome();
            c.assignedAgent = null;
            ShowBanner(byHumanItem
                ? OrdiaT4Loc.F("b_item_cleared", c.id, OrdiaT4Loc.Incident(c.id, c.title))
                : OrdiaT4Loc.F("b_agent_cleared", c.id, OrdiaT4Loc.Incident(c.id, c.title)));
        }

        // ------------------------------------------------------------------ HUD

        private GUIStyle _label;
        private GUIStyle _small;
        private GUIStyle _big;
        private GUIStyle _title;
        private GUIStyle _bigLeft;
        private GUIStyle _nameTag;
        private GUIStyle _tab;
        private Font _fontRegular;
        private Font _fontBold;

        private void EnsureStyles()
        {
            if (_label != null) return;
            _fontRegular = Resources.Load<Font>("Fonts/NotoSansJP-Regular");
            _fontBold = Resources.Load<Font>("Fonts/NotoSansJP-Bold");
            int h = Mathf.Max(16, Screen.height / 40);
            _label = new GUIStyle(GUI.skin.label);
            _label.fontSize = h;
            _label.normal.textColor = Color.white;
            if (_fontRegular != null) _label.font = _fontRegular;
            _small = new GUIStyle(_label);
            _small.fontSize = Mathf.Max(13, h - 3);
            _big = new GUIStyle(_label);
            _big.fontSize = h * 2;
            _big.fontStyle = FontStyle.Bold;
            _big.alignment = TextAnchor.MiddleCenter;
            if (_fontBold != null) { _big.font = _fontBold; _big.fontStyle = FontStyle.Normal; }
            _bigLeft = new GUIStyle(_big);
            _bigLeft.alignment = TextAnchor.MiddleLeft;
            _title = new GUIStyle(_big);
            _title.fontSize = h * 3;
            _title.alignment = TextAnchor.MiddleCenter;
            _nameTag = new GUIStyle(_label);
            _nameTag.fontSize = Mathf.Max(14, h - 2);
            _nameTag.alignment = TextAnchor.MiddleCenter;
            _nameTag.fontStyle = FontStyle.Bold;
            if (_fontBold != null) { _nameTag.font = _fontBold; _nameTag.fontStyle = FontStyle.Normal; }
            _tab = new GUIStyle(_nameTag);
            _tab.fontSize = Mathf.Max(15, h - 1);
            _button = new GUIStyle(GUI.skin.button);
            _button.fontSize = h;
            _button.alignment = TextAnchor.MiddleCenter;
            _button.normal.textColor = Color.white;
            _button.hover.textColor = Color.white;
            _button.active.textColor = Color.white;
            _button.normal.background = Texture2D.whiteTexture;
            _button.hover.background = Texture2D.whiteTexture;
            _button.active.background = Texture2D.whiteTexture;
            if (_fontBold != null) _button.font = _fontBold;
        }

        private static void Bar(Rect r, float fill, Color color)
        {
            Color prev = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.65f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = color;
            GUI.DrawTexture(new Rect(r.x + 1f, r.y + 1f, (r.width - 2f) * Mathf.Clamp01(fill), r.height - 2f), Texture2D.whiteTexture);
            GUI.color = prev;
        }

        /// <summary>ワールド座標に名前タグを描く（エージェントロボ名・アイテム名）。</summary>
        private void DrawWorldTag(Vector3 worldPos, string text, Color color, float h, int fs, float maxDist)
        {
            if (playerCamera == null || string.IsNullOrEmpty(text)) return;
            Vector3 sp = playerCamera.WorldToScreenPoint(worldPos);
            if (sp.z <= 0.2f) return;
            if (maxDist > 0f && Vector3.Distance(playerCamera.transform.position, worldPos) > maxDist) return;
            float cw = fs * (text.Length * 0.85f + 1.8f);
            float ch = fs * 1.65f;
            float left = sp.x - cw * 0.5f;
            float top = h - sp.y - ch;
            if (top < -ch || top > h || left > Screen.width || left + cw < 0f) return;
            Rect tagRect = new Rect(left, top, cw, ch);
            if (tagRect.Overlaps(tagBlock) || tagRect.Overlaps(tagBlockLeft)) return;
            GUI.color = new Color(0f, 0f, 0f, 0.62f);
            GUI.DrawTexture(new Rect(left + cw * 0.08f, top, cw * 0.84f, ch), Texture2D.whiteTexture);
            GUI.color = color;
            GUI.Label(new Rect(left, top, cw, ch), text, _nameTag);
            GUI.color = Color.white;
        }

        private void DrawAgentName(AgentMachine a, float h, int fs)
        {
            if (a == null || !a.gameObject.activeInHierarchy) return;
            DrawWorldTag(a.transform.position + Vector3.up * 1.95f, a.agentName, Color.white, h, fs, 60f);
        }

        private void DrawLevelTag(float x, float y, int level, int fs)
        {
            Color c = level == 0 ? new Color(0.75f, 0.85f, 0.95f) : (level == 1 ? new Color(0.45f, 0.9f, 1f) : new Color(1f, 0.8f, 0.4f));
            Color prev = GUI.color;
            GUI.color = c;
            GUI.Label(new Rect(x, y, fs * 3.6f, fs * 1.6f), "[L" + level + "]", _small);
            GUI.color = prev;
        }

        /// <summary>左上パネルの1行：エージェントロボ名・担当・ステータス。</summary>
        private void DrawAgentRow(AgentMachine a, float x, float y, float wdt, int fs)
        {
            if (a == null) return;
            Color prev = GUI.color;

            GUI.color = Color.white;
            GUI.Label(new Rect(x, y, wdt * 0.32f, fs * 1.7f), a.agentName, _label);

            string assign;
            if (a.target != null)
            {
                assign = a.target.id + " " + OrdiaT4Loc.Incident(a.target.id, a.target.title)
                         + "  [" + OrdiaT4Loc.T("lv_" + a.target.level) + "]";
            }
            else
            {
                assign = OrdiaT4Loc.T("ag_no_target");
            }
            GUI.color = a.target != null ? new Color(0.70f, 0.95f, 1f) : new Color(0.55f, 0.60f, 0.68f);
            GUI.Label(new Rect(x + wdt * 0.32f, y + fs * 0.12f, wdt * 0.68f, fs * 1.6f), assign, _small);

            string status;
            Color sc;
            switch (a.phase)
            {
                case AgentPhase.EnRoute:
                    status = OrdiaT4Loc.T("ag_enroute");
                    sc = new Color(1f, 0.88f, 0.45f);
                    break;
                case AgentPhase.Working:
                case AgentPhase.Waiting:
                    int pct = a.target != null ? Mathf.RoundToInt(a.target.Progress01 * 100f) : 0;
                    status = OrdiaT4Loc.F("ag_working", pct);
                    sc = new Color(0.45f, 0.95f, 0.55f);
                    break;
                case AgentPhase.Stopped:
                    status = OrdiaT4Loc.T("ag_stopped");
                    sc = new Color(1f, 0.42f, 0.32f);
                    break;
                case AgentPhase.Done:
                    status = OrdiaT4Loc.T("ag_done");
                    sc = new Color(0.70f, 0.85f, 1f);
                    break;
                default:
                    status = OrdiaT4Loc.T("ag_standby");
                    sc = new Color(0.62f, 0.68f, 0.76f);
                    break;
            }
            GUI.color = sc;
            GUI.Label(new Rect(x + fs * 0.2f, y + fs * 1.02f, wdt, fs * 1.4f), "- " + status, _small);
            GUI.color = prev;
        }

        private void DrawTab(float x, float y, float w, float h, string label, bool active)
        {
            GUI.color = active ? new Color(0.20f, 0.55f, 0.70f, 0.95f) : new Color(0.12f, 0.16f, 0.22f, 0.92f);
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
            GUI.color = active ? Color.white : new Color(0.70f, 0.78f, 0.86f);
            GUI.Label(new Rect(x, y, w, h), label, _tab);
            GUI.color = Color.white;
        }

        private void DrawMenu(float w, float h, int fs)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.78f);
            GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float pw = Mathf.Min(w * 0.88f, fs * 42f);
            float ph = Mathf.Min(h * 0.95f, fs * 30.5f);
            Rect panel = new Rect((w - pw) * 0.5f, (h - ph) * 0.5f, pw, ph);
            GUI.color = new Color(0.06f, 0.09f, 0.13f, 0.96f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = new Color(0.35f, 0.55f, 0.65f, 0.9f);
            GUI.DrawTexture(new Rect(panel.x, panel.y, panel.width, 2f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float x = panel.x + fs;
            float y = panel.y + fs * 0.7f;
            float cw = panel.width - fs * 2f;
            float tabW = cw * 0.42f;
            DrawTab(x, y, tabW, fs * 2.2f, OrdiaT4Loc.T("tab_settings"), menuPage == 1);
            DrawTab(x + tabW + fs * 0.4f, y, tabW, fs * 2.2f, OrdiaT4Loc.T("tab_inventory"), menuPage == 2);
            y += fs * 3.0f;

            if (menuPage == 1) DrawSettingsBody(x, y, cw, fs);
            else DrawInventoryBody(x, y, cw, fs);

            GUI.color = new Color(0.8f, 0.88f, 0.95f);
            GUI.Label(new Rect(x, panel.y + panel.height - fs * 1.8f, cw, fs * 1.5f), OrdiaT4Loc.T("inv_footer"), _small);
            GUI.color = Color.white;
        }

        private void DrawSettingsBody(float x, float y, float cw, int fs)
        {
            GUI.color = Color.white;
            GUI.Label(new Rect(x, y, cw, fs * 2.8f), OrdiaT4Loc.T("set_title"), _bigLeft);
            y += fs * 2.7f;

            string langName = OrdiaT4Loc.Japanese ? OrdiaT4Loc.T("set_lang_ja") : OrdiaT4Loc.T("set_lang_en");
            GUI.color = new Color(0.55f, 0.95f, 1f);
            GUI.Label(new Rect(x, y, cw, fs * 1.9f), OrdiaT4Loc.F("set_lang", langName), _label);
            y += fs * 2.0f;
            GUI.color = new Color(0.85f, 0.92f, 1f);
            GUI.Label(new Rect(x, y, cw, fs * 1.5f), OrdiaT4Loc.T("set_lang_hint"), _small);
            y += fs * 2.6f;
            GUI.Label(new Rect(x, y, cw, fs * 4.6f), OrdiaT4Loc.T("set_controls"), _small);
            y += fs * 5.0f;
            GUI.color = Color.white;
            GUI.Label(new Rect(x, y, cw, fs * 1.6f), OrdiaT4Loc.T("set_close"), _small);
            y += fs * 2.4f;

            Rect btn = new Rect(x, y, Mathf.Min(cw * 0.5f, fs * 22f), fs * 2.8f);
            Color prevBg = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.16f, 0.42f, 0.55f, 1f);
            GUI.color = Color.white;
            if (GUI.Button(btn, OrdiaT4Loc.T("set_to_title"), _button))
            {
                GUI.backgroundColor = prevBg;
                Restart();
                return;
            }
            GUI.backgroundColor = prevBg;
            GUI.color = new Color(0.78f, 0.88f, 0.95f);
            GUI.Label(new Rect(btn.x + btn.width + fs * 0.5f, y + fs * 0.55f, cw, fs * 1.6f), OrdiaT4Loc.T("set_to_title_hint"), _small);
            GUI.color = Color.white;
        }

        private void DrawInventoryBody(float x, float y, float cw, int fs)
        {
            GUI.color = Color.white;
            GUI.Label(new Rect(x, y, cw, fs * 2.4f), OrdiaT4Loc.F("inv_held", inventory.Count, MaxItems), _bigLeft);
            y += fs * 2.3f;

            for (int i = 0; i < MaxItems; i++)
            {
                GUI.color = new Color(0f, 0f, 0f, 0.45f);
                GUI.DrawTexture(new Rect(x, y, cw, fs * 2.85f), Texture2D.whiteTexture);
                if (i < inventory.Count)
                {
                    GUI.color = Color.white;
                    GUI.Label(new Rect(x + fs * 0.4f, y + fs * 0.05f, cw, fs * 1.9f), "\u25CF " + ItemName(inventory[i]), _label);
                    GUI.color = new Color(0.75f, 0.9f, 1f);
                    GUI.Label(new Rect(x + fs * 1.1f, y + fs * 1.7f, cw, fs * 1.5f), ItemEffect(inventory[i]), _small);
                }
                else
                {
                    GUI.color = new Color(0.55f, 0.6f, 0.68f);
                    GUI.Label(new Rect(x + fs * 0.4f, y + fs * 0.1f, cw, fs * 1.9f), OrdiaT4Loc.T("inv_empty"), _small);
                }
                y += fs * 3.05f;
            }

            y += fs * 0.4f;
            GUI.color = new Color(0.85f, 0.92f, 1f);
            GUI.Label(new Rect(x, y, cw, fs * 1.7f), OrdiaT4Loc.T("inv_all"), _label);
            y += fs * 1.8f;

            for (int i = 0; i < AllItems.Length; i++)
            {
                ItemKind k = AllItems[i];
                bool held = inventory.Contains(k);
                GUI.color = held ? new Color(0.60f, 1f, 0.80f) : new Color(0.85f, 0.88f, 0.92f);
                string line = (held ? "\u25CF " : "\u25CB ") + ItemName(k) + "  \u2014  " + ItemEffect(k);
                GUI.Label(new Rect(x, y, cw, fs * 1.6f), line, _small);
                y += fs * 1.7f;
            }
            GUI.color = Color.white;
        }

        private void OnGUI()
        {
            EnsureStyles();
            float w = Screen.width;
            float h = Screen.height;
            int fs = Mathf.Max(16, Screen.height / 40);

            if (phase == Phase.Title)
            {
                GUI.color = new Color(0f, 0f, 0f, 0.72f);
                GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(0f, h * 0.15f, w, fs * 4), "ORDIA T4", _title);
                GUI.Label(new Rect(0f, h * 0.29f, w, fs * 3.2f), OrdiaT4Loc.T("title_sub"), _big);
                GUI.Label(new Rect(0f, h * 0.41f, w, fs * 3.2f), OrdiaT4Loc.T("start"), _big);
                GUI.Label(new Rect(0f, h * 0.56f, w, fs * 8.5f), OrdiaT4Loc.T("title_help"), _small);
                GUI.Label(new Rect(0f, h * 0.87f, w, fs * 2.2f), OrdiaT4Loc.T("title_hint"), _small);
                if (menuPage != 0) DrawMenu(w, h, fs);
                return;
            }

            // top bar
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(new Rect(0f, 0f, w, fs * 2.5f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            int tl = Mathf.CeilToInt(TimeLeft);
            GUI.Label(new Rect(fs * 0.7f, fs * 0.45f, w * 0.27f, fs * 1.7f), OrdiaT4Loc.T("sector"), _label);
            GUI.Label(new Rect(w * 0.29f, fs * 0.45f, w * 0.14f, fs * 1.7f), OrdiaT4Loc.F("time", (tl / 60).ToString("00") + ":" + (tl % 60).ToString("00")), _label);
            GUI.Label(new Rect(w * 0.44f, fs * 0.45f, w * 0.10f, fs * 1.7f), OrdiaT4Loc.F("hp", Mathf.CeilToInt(hp)), _label);
            GUI.Label(new Rect(w * 0.53f, fs * 0.45f, w * 0.14f, fs * 1.7f), OrdiaT4Loc.F("cp", Mathf.CeilToInt(compute), (int)ComputeMax), _label);
            if (onTreadmill && phase == Phase.Playing)
            {
                GUI.color = new Color(0.45f, 0.95f, 1f);
                GUI.Label(new Rect(w * 0.53f, fs * 1.9f, w * 0.3f, fs * 1.6f), OrdiaT4Loc.T("treadmill_boost"), _label);
                GUI.color = Color.white;
            }
            GUI.Label(new Rect(w * 0.67f, fs * 0.45f, w * 0.33f, fs * 1.7f),
                OrdiaT4Loc.F("summary", clearedRoots, roots.Count, preventedCount, clearedCascades), _label);

            // root list (right top) — bigger text
            float panelW = Mathf.Max(400f, w * 0.36f);
            float listX = w - panelW;

            // ---- agent robot panel (top-left): name / assignment / status ----
            float apW = Mathf.Min(Mathf.Max(360f, w * 0.31f), listX - fs * 2f);
            float apX = 8f;
            float apY = fs * 2.9f;
            int apRows = agents.Count + ((tempAgent != null && tempAgent.gameObject.activeInHierarchy) ? 1 : 0);
            float apH = fs * (2.0f + apRows * 2.15f + 0.35f);
            GUI.color = new Color(0f, 0f, 0f, 0.52f);
            GUI.DrawTexture(new Rect(apX, apY, apW, apH), Texture2D.whiteTexture);
            GUI.color = new Color(0.55f, 0.92f, 1f);
            GUI.Label(new Rect(apX + fs * 0.5f, apY + fs * 0.15f, apW, fs * 1.7f), OrdiaT4Loc.T("agents_title"), _label);
            GUI.color = Color.white;
            float apRowY = apY + fs * 2.0f;
            for (int i = 0; i < agents.Count; i++)
            {
                DrawAgentRow(agents[i], apX + fs * 0.5f, apRowY, apW - fs, fs);
                apRowY += fs * 2.15f;
            }
            if (tempAgent != null && tempAgent.gameObject.activeInHierarchy)
            {
                DrawAgentRow(tempAgent, apX + fs * 0.5f, apRowY, apW - fs, fs);
            }
            tagBlockLeft = new Rect(0f, apY - 4f, apW + 16f, apH + 8f);

            float y = fs * 2.9f;
            float rowH = fs * 4.0f;
            for (int i = 0; i < roots.Count; i++)
            {
                var r = roots[i];
                GUI.color = new Color(0f, 0f, 0f, 0.5f);
                GUI.DrawTexture(new Rect(listX, y, panelW - 8f, rowH - 4f), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(listX + fs * 0.5f, y, panelW - fs * 4.2f, fs * 1.7f), r.id + "  " + OrdiaT4Loc.Incident(r.id, r.title), _label);
                DrawLevelTag(listX + panelW - fs * 3.9f, y + fs * 0.05f, r.level, fs);
                GUI.Label(new Rect(listX + fs * 0.5f, y + fs * 1.6f, panelW * 0.75f, fs * 1.5f), r.StatusLabel, _small);
                Color c = r.resolved ? new Color(0.3f, 0.9f, 0.5f) : new Color(0.3f, 0.75f, 0.95f);
                Bar(new Rect(listX + fs * 0.5f, y + rowH - fs * 1.1f, panelW - fs * 1.4f, fs * 0.5f), r.Progress01, c);
                y += rowH;
            }

            // cascade list
            y += fs * 0.4f;
            for (int i = 0; i < cascades.Count; i++)
            {
                var c = cascades[i];
                Color col = Color.white;
                string label = c.id + "  " + OrdiaT4Loc.Incident(c.id, c.title) + "  " + OrdiaT4Loc.T("lv_" + c.level) + "  ";
                if (c.prevented) { col = new Color(0.55f, 0.9f, 0.6f); label += OrdiaT4Loc.T("st_prevented"); }
                else if (c.resolved) { col = new Color(0.55f, 0.9f, 0.6f); label += OrdiaT4Loc.T("st_cleared"); }
                else if (!c.cascadeActive)
                {
                    float rem = Mathf.Max(0f, c.cascadeAt - elapsed);
                    label += OrdiaT4Loc.F("st_tminus", Mathf.CeilToInt(rem));
                    float ratio = c.triggerDelay > 0f ? rem / c.triggerDelay : 0f;
                    col = ratio > 0.5f ? new Color(0.45f, 0.95f, 0.5f) : (ratio > 0.2f ? new Color(1f, 0.9f, 0.35f) : new Color(1f, 0.4f, 0.3f));
                }
                else { col = new Color(1f, 0.35f, 0.25f); label += OrdiaT4Loc.T("st_active"); }
                GUI.color = col;
                GUI.Label(new Rect(listX + fs * 0.5f, y, panelW - fs, fs * 1.7f), label, _label);
                y += fs * 1.8f;
            }
            GUI.color = Color.white;

            // world tags: agents + item pads
            tagBlock = new Rect(listX - fs, 0f, w - listX + fs, y + fs * 0.6f);
            if (phase == Phase.Playing)
            {
                for (int i = 0; i < agents.Count; i++) DrawAgentName(agents[i], h, fs);
                DrawAgentName(tempAgent, h, fs);
                for (int i = 0; i < pickupObjects.Count; i++)
                {
                    if (pickupTaken[i] || pickupObjects[i] == null) continue;
                    DrawWorldTag(pickupObjects[i].transform.position + Vector3.up * 1.65f,
                        ItemName(pickupKinds[i]), new Color(1f, 0.94f, 0.62f), h, fs, 26f);
                }
                for (int i = 0; i < roots.Count; i++)
                {
                    var r = roots[i];
                    if (r.resolved) continue;
                    DrawWorldTag(r.transform.position + Vector3.up * 2.35f,
                        r.id + " " + OrdiaT4Loc.Incident(r.id, r.title) + " " + OrdiaT4Loc.T("lv_" + r.level),
                        new Color(0.85f, 0.95f, 1f), h, fs, 24f);
                }
                for (int i = 0; i < cascades.Count; i++)
                {
                    var c = cascades[i];
                    if (c.resolved || c.prevented) continue;
                    DrawWorldTag(c.transform.position + Vector3.up * 1.85f,
                        c.id + " " + OrdiaT4Loc.Incident(c.id, c.title) + " " + OrdiaT4Loc.T("lv_" + c.level),
                        new Color(1f, 0.9f, 0.8f), h, fs, 22f);
                }
                // sector names above the gate lintels
                DrawWorldTag(new Vector3(0f, 3.35f, -11.4f), OrdiaT4Loc.T("sec_central"), new Color(0.55f, 0.9f, 1f), h, fs, 45f);
                DrawWorldTag(new Vector3(-19.95f, 3.35f, -11.4f), OrdiaT4Loc.T("sec_west"), new Color(1f, 0.85f, 0.5f), h, fs, 45f);
                DrawWorldTag(new Vector3(17.25f, 3.35f, -11.4f), OrdiaT4Loc.T("sec_east"), new Color(1f, 0.7f, 0.45f), h, fs, 45f);
                DrawWorldTag(new Vector3(0f, 4.3f, -21.8f), OrdiaT4Loc.T("sec_ingress"), new Color(0.8f, 0.88f, 1f), h, fs, 50f);
                // SOL standby bay marker
                DrawWorldTag(solBayPos + Vector3.up * 3.15f, OrdiaT4Loc.T("sol_bay"), new Color(1f, 0.85f, 0.4f), h, fs, 42f);
                // energy runner marker
                DrawWorldTag(treadmillCenter + Vector3.up * 1.5f, OrdiaT4Loc.T("treadmill_tag"), new Color(0.5f, 0.95f, 1f), h, fs, 30f);
                // blinking oxygen-deficiency warning above the active zone
                for (int i = 0; i < cascades.Count; i++)
                {
                    var cz = cascades[i];
                    if (cz.kind != AccidentKind.NoOxygen || !cz.cascadeActive || cz.resolved || cz.prevented) continue;
                    float blink = 0.62f + 0.38f * Mathf.Sin(Time.time * 5f);
                    DrawWorldTag(cz.transform.position + Vector3.up * 3.2f, OrdiaT4Loc.T("zone_nooxygen"),
                        new Color(0.86f, 0.62f, 1f, blink), h, fs, 36f);
                }
            }

            // inventory (bottom left)
            GUI.Label(new Rect(fs, h - fs * 3.5f, w * 0.6f, fs * 1.7f), OrdiaT4Loc.F("items", inventory.Count, MaxItems), _label);
            string inv = "";
            for (int i = 0; i < inventory.Count; i++) inv += (i > 0 ? "  |  " : "") + ItemName(inventory[i]);
            if (inv.Length > 0) GUI.Label(new Rect(fs, h - fs * 2.1f, w * 0.6f, fs * 1.6f), inv, _small);

            // menu hint (bottom right)
            GUI.Label(new Rect(w - fs * 20f, h - fs * 1.9f, fs * 19f, fs * 1.5f), OrdiaT4Loc.T("hud_help"), _small);

            // center prompt / crosshair
            GUI.color = new Color(1f, 1f, 1f, 0.85f);
            GUI.Label(new Rect(w * 0.5f - fs, h * 0.5f - fs, fs * 2f, fs * 2f), "+", _label);
            GUI.color = Color.white;

            if (phase == Phase.Playing && nearPickupIndex >= 0 && nearPickupIndex < pickupKinds.Count)
            {
                GUI.Label(new Rect(0f, h * 0.70f, w, fs * 3.2f),
                    OrdiaT4Loc.F("p_pickup", ItemName(pickupKinds[nearPickupIndex])), _big);
            }
            else if (focusRoot != null && phase == Phase.Playing)
            {
                GUI.Label(new Rect(0f, h * 0.70f, w, fs * 3.2f),
                    OrdiaT4Loc.F("p_support", focusRoot.id, Mathf.RoundToInt(focusRoot.Progress01 * 100f)), _big);
            }
            else if (focusCascade != null && phase == Phase.Playing)
            {
                ItemKind need = RequiredItem(focusCascade.kind);
                bool have = inventory.Contains(need);
                string t = have ? OrdiaT4Loc.F("p_use_item", ItemName(need)) : OrdiaT4Loc.F("p_need_item", ItemName(need));
                GUI.Label(new Rect(0f, h * 0.70f, w, fs * 3.2f), t, _big);
            }

            // banner
            if (!string.IsNullOrEmpty(banner) && Time.unscaledTime < bannerUntil)
            {
                GUI.Label(new Rect(0f, h * 0.12f, w, fs * 3.2f), banner, _big);
            }

            // ---- cascade alert: red frame flash + off-screen pointers to active cascades ----
            if (phase == Phase.Playing && Time.unscaledTime < cascadeAlertUntil)
            {
                float k = Mathf.Clamp01((cascadeAlertUntil - Time.unscaledTime) / 3.4f);
                float a = (0.25f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 10f))) * (0.35f + 0.65f * k);
                GUI.color = new Color(1f, 0.16f, 0.10f, a);
                float bt = fs * 0.8f;
                GUI.DrawTexture(new Rect(0f, 0f, w, bt), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(0f, h - bt, w, bt), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(0f, 0f, bt, h), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(w - bt, 0f, bt, h), Texture2D.whiteTexture);
                GUI.color = new Color(1f, 0.45f, 0.30f, 0.65f + 0.35f * k);
                GUI.Label(new Rect(0f, h * 0.185f, w, fs * 3f), cascadeAlertText, _big);
                GUI.color = Color.white;
            }
            if (phase == Phase.Playing && playerCamera != null && menuPage == 0)
            {
                Vector3 camP = playerCamera.transform.position;
                float mx = fs * 4.5f;
                float my = fs * 3.4f;
                for (int i = 0; i < cascades.Count; i++)
                {
                    var c = cascades[i];
                    if (!c.cascadeActive || c.resolved || c.prevented) continue;
                    Vector3 sp = playerCamera.WorldToScreenPoint(c.MarkerPosition + Vector3.up * 2.2f);
                    bool behind = sp.z <= 0.2f;
                    float sx = sp.x;
                    float sy = h - sp.y;
                    if (behind) { sx = w - sx; sy = h * 0.55f; }
                    if (!behind && sx > mx && sx < w - mx && sy > my && sy < h - my) continue;
                    float cx = Mathf.Clamp(sx, mx, w - mx);
                    float cy = Mathf.Clamp(sy, my, h - my);
                    int distM = Mathf.RoundToInt(Vector3.Distance(camP, c.MarkerPosition));
                    string label = c.id + " " + OrdiaT4Loc.Incident(c.id, c.title) + "  " + distM + "m";
                    float tw = fs * (label.Length * 0.72f + 2.2f);
                    Rect r = new Rect(cx - tw * 0.5f, cy - fs * 1.15f, tw, fs * 2.1f);
                    GUI.color = new Color(0.55f, 0.06f, 0.04f, 0.88f);
                    GUI.DrawTexture(r, Texture2D.whiteTexture);
                    GUI.color = new Color(1f, 0.68f, 0.40f);
                    GUI.Label(r, label, _nameTag);
                    GUI.color = Color.white;
                }
            }

            // debug mode badge
            if (debugMode)
            {
                float dbW = fs * 23f;
                GUI.color = new Color(0f, 0f, 0f, 0.55f);
                GUI.DrawTexture(new Rect(w - dbW - fs * 1.2f, h - fs * 4.4f, dbW + fs * 1.2f, fs * 2.1f), Texture2D.whiteTexture);
                GUI.color = new Color(1f, 0.88f, 0.35f);
                GUI.Label(new Rect(w - dbW - fs * 0.6f, h - fs * 4.15f, dbW, fs * 1.7f), OrdiaT4Loc.T("debug_hud"), _label);
                GUI.color = Color.white;
            }

            // agent robot thank-you (always English)
            if (thanksAgent != null && Time.time < thanksUntil && !string.IsNullOrEmpty(thanksText))
            {
                bool bubbleDrawn = false;
                if (playerCamera != null)
                {
                    Vector3 wp = thanksAgent.transform.position + Vector3.up * 2.55f;
                    Vector3 sp = playerCamera.WorldToScreenPoint(wp);
                    if (sp.z > 0.2f)
                    {
                        float bw = Mathf.Min(w * 0.6f, fs * (thanksText.Length * 0.60f + 3f));
                        float bh = fs * 2.2f;
                        float bx = Mathf.Clamp(sp.x - bw * 0.5f, fs, w - bw - fs);
                        float by = Mathf.Clamp(h - sp.y - bh, fs * 3f, h * 0.62f);
                        GUI.color = new Color(0.05f, 0.20f, 0.28f, 0.94f);
                        GUI.DrawTexture(new Rect(bx, by, bw, bh), Texture2D.whiteTexture);
                        GUI.color = new Color(0.86f, 1f, 0.90f);
                        GUI.Label(new Rect(bx + fs * 0.45f, by + fs * 0.18f, bw - fs * 0.9f, bh), thanksText, _small);
                        GUI.color = Color.white;
                        bubbleDrawn = true;
                    }
                }
                if (!bubbleDrawn)
                {
                    GUI.color = new Color(0f, 0f, 0f, 0.55f);
                    GUI.DrawTexture(new Rect(0f, h * 0.22f, w, fs * 2.4f), Texture2D.whiteTexture);
                    GUI.color = new Color(0.86f, 1f, 0.90f);
                    GUI.Label(new Rect(0f, h * 0.22f + fs * 0.3f, w, fs * 1.9f), thanksText, _label);
                    GUI.color = Color.white;
                }
            }

            // end overlays
            if (phase == Phase.Cleared || phase == Phase.TimeUp || phase == Phase.AdminDown)
            {
                GUI.color = new Color(0f, 0f, 0f, 0.62f);
                GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
                GUI.color = Color.white;
                if (phase == Phase.Cleared)
                {
                    GUI.Label(new Rect(0f, h * 0.28f, w, fs * 4f), OrdiaT4Loc.T("e_cleared"), _title);
                    GUI.Label(new Rect(0f, h * 0.46f, w, fs * 3.2f),
                        OrdiaT4Loc.F("e_cleared_sum", clearTime.ToString("0.0"), clearedRoots, preventedCount, clearedCascades), _big);
                }
                else if (phase == Phase.TimeUp)
                {
                    GUI.Label(new Rect(0f, h * 0.28f, w, fs * 4f), OrdiaT4Loc.T("e_timeup"), _title);
                    GUI.Label(new Rect(0f, h * 0.46f, w, fs * 3.2f),
                        OrdiaT4Loc.F("e_timeup_sum", clearedRoots, roots.Count, preventedCount, clearedCascades), _big);
                }
                else
                {
                    GUI.Label(new Rect(0f, h * 0.28f, w, fs * 4f), OrdiaT4Loc.T("e_admindown"), _title);
                    GUI.Label(new Rect(0f, h * 0.46f, w, fs * 3.2f), OrdiaT4Loc.T("e_admindown_sub"), _big);
                }
                GUI.Label(new Rect(0f, h * 0.66f, w, fs * 3.2f), OrdiaT4Loc.T("e_retry"), _big);
            }

            if (phase == Phase.Playing && menuPage == 0 && Cursor.lockState != CursorLockMode.Locked)
            {
                GUI.color = new Color(0f, 0f, 0f, 0.5f);
                GUI.DrawTexture(new Rect(0f, h * 0.42f, w, fs * 3f), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(0f, h * 0.44f, w, fs * 3.2f), OrdiaT4Loc.T("e_resume"), _big);
            }

            if (menuPage != 0) DrawMenu(w, h, fs);
        }
    }
}
