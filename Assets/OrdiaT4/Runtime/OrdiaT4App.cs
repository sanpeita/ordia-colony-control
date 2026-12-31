using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Ordia.T4
{
    public class OrdiaT4App : MonoBehaviour
    {
        public enum Phase { Title, Playing, Cleared, TimeUp, AdminDown }

        public const float SessionSeconds = 150f;
        public const float TempActivateAt = 45f;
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

        private AgentMachine tempAgent;
        private AgentMachine agentDownVictim;
        private PlayerFpsController player;
        private GameObject shutterBarrier;
        private Transform stageRoot;
        private Material lineGreen;
        private Material lineYellow;
        private Material lineRed;
        private bool worldBuilt;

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
                case ItemKind.Extinguisher: return "EXTINGUISHER";
                case ItemKind.ColdSuit: return "COLD SUIT";
                case ItemKind.OxygenTank: return "OXYGEN TANK";
                case ItemKind.Wrench: return "WRENCH";
                case ItemKind.CardKey: return "CARD KEY";
                case ItemKind.EnergyCan: return "ENERGY CAN";
                default: return "-";
            }
        }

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
            RenderSettings.ambientLight = new Color(0.36f, 0.42f, 0.52f, 1f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.05f, 0.07f, 0.10f, 1f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 28f;
            RenderSettings.fogEndDistance = 90f;

            stageRoot = new GameObject("Stage").transform;

            OrdiaT4StageBuilder.Cube(stageRoot, "Ground", new Vector3(0f, -0.25f, 0f), new Vector3(46f, 0.5f, 46f), Quaternion.identity, "Floor");
            OrdiaT4StageBuilder.Cube(stageRoot, "WallNorth", new Vector3(0f, 3f, 22.5f), new Vector3(46f, 6f, 1f), Quaternion.identity, "Wall");
            OrdiaT4StageBuilder.Cube(stageRoot, "WallSouth", new Vector3(0f, 3f, -22.5f), new Vector3(46f, 6f, 1f), Quaternion.identity, "Wall");
            OrdiaT4StageBuilder.Cube(stageRoot, "WallEast", new Vector3(22.5f, 3f, 0f), new Vector3(1f, 6f, 46f), Quaternion.identity, "Wall");
            OrdiaT4StageBuilder.Cube(stageRoot, "WallWest", new Vector3(-22.5f, 3f, 0f), new Vector3(1f, 6f, 46f), Quaternion.identity, "Wall");

            OrdiaT4StageBuilder.Cube(stageRoot, "PlatformL1", new Vector3(6f, 2.0f, 13f), new Vector3(14f, 0.4f, 10f), Quaternion.identity, "Platform");
            OrdiaT4StageBuilder.Cube(stageRoot, "RampL1", new Vector3(6f, 1.02f, 6f), new Vector3(4f, 0.3f, 4.9f), Quaternion.Euler(-28.8f, 0f, 0f), "Ramp");

            OrdiaT4StageBuilder.Cube(stageRoot, "PlatformL2", new Vector3(-13f, 4.2f, -5f), new Vector3(10f, 0.4f, 12f), Quaternion.identity, "Platform");
            OrdiaT4StageBuilder.Cube(stageRoot, "RampL2", new Vector3(-13f, 2.12f, 5f), new Vector3(4f, 0.3f, 9.6f), Quaternion.Euler(28.8f, 0f, 0f), "Ramp");
            OrdiaT4StageBuilder.Cube(stageRoot, "PillarL2", new Vector3(-13f, 2.1f, -6f), new Vector3(1.2f, 4.2f, 1.2f), Quaternion.identity, "Cover");

            OrdiaT4StageBuilder.Cube(stageRoot, "Cover1", new Vector3(-4f, 0.75f, -4f), new Vector3(2f, 1.5f, 2f), Quaternion.identity, "Cover");
            OrdiaT4StageBuilder.Cube(stageRoot, "Cover2", new Vector3(13.5f, 0.75f, 4f), new Vector3(2.4f, 1.5f, 2.4f), Quaternion.identity, "Cover");
            OrdiaT4StageBuilder.Cube(stageRoot, "Cover3", new Vector3(3f, 0.6f, 1.5f), new Vector3(3f, 1.2f, 1.5f), Quaternion.identity, "Cover");
            OrdiaT4StageBuilder.Cube(stageRoot, "Cover4", new Vector3(16f, 0.75f, -3f), new Vector3(2f, 1.5f, 2f), Quaternion.identity, "Cover");
            OrdiaT4StageBuilder.Cube(stageRoot, "Cover5", new Vector3(-4f, 0.75f, 13f), new Vector3(2f, 1.5f, 2f), Quaternion.identity, "Cover");
            OrdiaT4StageBuilder.Cube(stageRoot, "Cover6", new Vector3(1f, 0.9f, 17.5f), new Vector3(1.6f, 1.8f, 1.6f), Quaternion.identity, "Cover");
            OrdiaT4StageBuilder.Cube(stageRoot, "GantryBox", new Vector3(-17f, 5.15f, -9.5f), new Vector3(1.4f, 1.5f, 1.4f), Quaternion.identity, "Cover");
            OrdiaT4StageBuilder.Cube(stageRoot, "L1Box", new Vector3(11f, 2.8f, 16f), new Vector3(1.4f, 1.2f, 1.4f), Quaternion.identity, "Cover");

            // ---- environment props (Day2 Tripo prefabs; greybox fallback when missing) ----
            AddEnvProps();

            // emergency shutter barrier (blocked until a Shutter cascade activates)
            shutterBarrier = OrdiaT4StageBuilder.Cube(stageRoot, "ShutterBarrier", new Vector3(-13f, 3.1f, 4.5f), new Vector3(4.4f, 2.6f, 0.5f), Quaternion.identity, "Wall");
            shutterBarrier.SetActive(false);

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
            camGo.tag = "MainCamera";
            camGo.AddComponent<AudioListener>();
            player.Init(camGo.transform);

            // ---- root incidents ----
            IncidentSite rootA = AddRoot("A", "COOLANT LEVEL LOW", "Coolant dropped below spec", new Vector3(10f, 0.05f, 19f), "AccentCyan");
            IncidentSite rootB = AddRoot("B", "POWER LOAD RISING", "Grid load increasing", new Vector3(17f, 0.05f, 0f), "AccentOrange");
            IncidentSite rootC = AddRoot("C", "VENTILATION STOPPED", "Air circulation halted", new Vector3(5f, 2.25f, 14f), "AccentViolet");
            IncidentSite rootD = AddRoot("D", "CONTROL SYSTEM STOPPED", "Control unit offline", new Vector3(-13f, 4.45f, -8f), "AccentAmber");

            // ---- cascade accidents (kind, parent root, position, delay from session start) ----
            AddCascade("C1", "FREEZE ZONE", AccidentKind.Cold, rootA, new Vector3(8f, 2.25f, 12f), 22f, "AccentCyan");
            AddCascade("C2", "FIRE", AccidentKind.Fire, rootB, new Vector3(15f, 0.05f, 4f), 28f, "AccentOrange");
            AddCascade("C3", "EMERGENCY SHUTTER", AccidentKind.Shutter, rootB, new Vector3(-13f, 3.5f, 4.5f), 34f, "AccentAmber");
            AddCascade("C4", "NO OXYGEN", AccidentKind.NoOxygen, rootC, new Vector3(2f, 0.05f, 12f), 30f, "AccentViolet");
            AddCascade("C5", "SYSTEM LOCK", AccidentKind.SystemLock, rootD, new Vector3(-15.5f, 4.45f, -4f), 36f, "AccentAmber");
            AddCascade("C6", "AGENT DOWN", AccidentKind.AgentDown, rootD, new Vector3(-13f, 4.45f, -8f), 48f, "AccentWhite");

            // ---- item pickups (6 kinds, 3 can be carried) ----
            AddPickup(ItemKind.Extinguisher, new Vector3(-5f, 0.05f, -14f));
            AddPickup(ItemKind.ColdSuit, new Vector3(-3f, 0.05f, -14f));
            AddPickup(ItemKind.OxygenTank, new Vector3(-1f, 0.05f, -14f));
            AddPickup(ItemKind.Wrench, new Vector3(1f, 0.05f, -14f));
            AddPickup(ItemKind.CardKey, new Vector3(3f, 0.05f, -14f));
            AddPickup(ItemKind.EnergyCan, new Vector3(5f, 0.05f, -14f));

            // ---- agents: FILLA (high cost / slow / high reasoning), TERRA (mid), LUNA (low / fast / low) ----
            AgentMachine filla = CreateAgent("FILLA", "REASONING-HIGH", 2.8f, 4.0f, false, new Vector3(-2.5f, 1.2f, -12f), "agent_filla", "AccentCyan");
            AgentMachine terra = CreateAgent("TERRA", "REASONING-MID", 3.8f, 3.0f, false, new Vector3(0f, 1.2f, -12f), "agent_terra", "AccentOrange");
            AgentMachine luna = CreateAgent("LUNA", "REASONING-LOW", 5.6f, 2.0f, false, new Vector3(2.5f, 1.2f, -12f), "agent_luna", "AccentViolet");
            tempAgent = CreateAgent("SOL-TEMP", "OMNI / ULTRA-COST", 4.5f, 8.0f, true, new Vector3(20f, 8f, -20f), "agent_temp", "AccentAmber");
            tempAgent.gameObject.SetActive(false);

            filla.dispatchCost = CostFilla;
            terra.dispatchCost = CostTerra;
            luna.dispatchCost = CostLuna;
            tempAgent.dispatchCost = CostSol;

            agents.Add(filla);
            agents.Add(terra);
            agents.Add(luna);

            AssignAgent(filla, rootA);
            AssignAgent(terra, rootB);
            AssignAgent(luna, rootC);

            // ---- wave lines (root -> cascade) ----
            for (int i = 0; i < cascades.Count; i++)
            {
                LineRenderer lr = OrdiaT4StageBuilder.CreateLine(stageRoot, "WaveLine_" + cascades[i].id, 0.14f);
                lines.Add(lr);
            }
        }

        private void AddEnvProps()
        {
            AddEnvProp("workstation", new Vector3(-15.2f, 4.4f, -9.6f), 0f, 1.1f);
            AddEnvProp("incident_beacon", new Vector3(10.9f, 0f, 20.6f), 0f, 1.9f);
            AddEnvProp("supply_crate", new Vector3(8.0f, 0f, -13.5f), 20f, 1.3f);
            AddEnvProp("cooling_tower", new Vector3(14.6f, 0f, 17.2f), -30f, 2.1f);
            AddEnvProp("habitat_module", new Vector3(-8.6f, 0f, 19.6f), 15f, 1.9f);
            AddEnvProp("comm_antenna", new Vector3(11.6f, 2.2f, 12.8f), -20f, 1.8f);
            AddEnvProp("greenhouse_dome", new Vector3(1.6f, 0f, 20.6f), 0f, 1.6f);
            AddEnvProp("oxygen_tank", new Vector3(5.2f, 0f, 9.6f), 90f, 0.9f);
        }

        private void AddEnvProp(string key, Vector3 pos, float yaw, float height)
        {
            GameObject go = OrdiaT4StageBuilder.EnvVisual(key, pos, yaw, height);
            go.transform.SetParent(stageRoot, true);
        }

        private AgentMachine CreateAgent(string agentName, string cap, float moveSpeed, float rate, bool temporary, Vector3 dock, string visualKey, string accentMat)
        {
            GameObject go = new GameObject(agentName);
            go.transform.position = dock;
            var agent = go.AddComponent<AgentMachine>();
            GameObject visual = OrdiaT4StageBuilder.AgentVisual(visualKey, accentMat, 1.7f);
            agent.Init(agentName, cap, moveSpeed, rate, temporary, dock, visual);
            return agent;
        }

        private IncidentSite AddRoot(string id, string title, string subtitle, Vector3 pos, string accentMat)
        {
            GameObject go = new GameObject("Root_" + id);
            go.transform.position = pos;
            var site = go.AddComponent<IncidentSite>();
            site.id = id;
            site.title = title;
            site.isCascade = false;
            site.workNeeded = RootWork;
            site.zoneRadius = 0f;

            GameObject pillar = OrdiaT4StageBuilder.Cylinder(go.transform, "Marker", new Vector3(0f, 0.6f, 0f), new Vector3(0.5f, 0.6f, 0.5f), accentMat);
            pillar.transform.localRotation = Quaternion.identity;
            OrdiaT4StageBuilder.Cube(go.transform, "Beacon", new Vector3(0f, 1.7f, 0f), new Vector3(0.55f, 0.12f, 0.55f), Quaternion.Euler(0f, 45f, 0f), accentMat);

            roots.Add(site);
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

            cascades.Add(site);
            return site;
        }

        private void AddPickup(ItemKind kind, Vector3 pos)
        {
            GameObject go = new GameObject("Pickup_" + kind);
            go.transform.position = pos;
            go.transform.SetParent(stageRoot, false);
            go.transform.position = pos;
            string mat = ItemMat(kind);
            OrdiaT4StageBuilder.Cylinder(go.transform, "Pad", new Vector3(0f, 0.06f, 0f), new Vector3(0.9f, 0.05f, 0.9f), mat);
            OrdiaT4StageBuilder.Cube(go.transform, "Item", new Vector3(0f, 0.85f, 0f), new Vector3(0.34f, 0.34f, 0.34f), Quaternion.Euler(25f, 35f, 0f), mat);
            pickupObjects.Add(go);
            pickupKinds.Add(kind);
            pickupTaken.Add(false);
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
            ShowBanner("SECTOR 04 // TRACE THE WAVE LINES");
        }

        private void Restart()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void Update()
        {
            var kb = Keyboard.current;
            float dt = Time.deltaTime;

            if (phase == Phase.Title)
            {
                if ((kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                    || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame))
                {
                    StartRun();
                }
                return;
            }

            if (phase == Phase.Cleared || phase == Phase.TimeUp || phase == Phase.AdminDown)
            {
                if (kb != null && kb.rKey.wasPressedThisFrame) Restart();
                return;
            }

            if (kb != null && kb.rKey.wasPressedThisFrame) { Restart(); return; }
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            if (Cursor.lockState != CursorLockMode.Locked)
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
            elapsed += dt;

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
                        tempAgent.gameObject.SetActive(true);
                        AssignAgent(tempAgent, target);
                        ShowBanner("TEMP AGENT SOL DEPLOYED // " + target.id);
                    }
                    else if (!tempBlockedNotified)
                    {
                        tempBlockedNotified = true;
                        ShowBanner("SOL HOLD // INSUFFICIENT COMPUTE");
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
                        tempAgent.gameObject.SetActive(false);
                        ShowBanner("TEMP AGENT SOL WITHDRAWN");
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

            // 演算余力の回復（システムロック中は半減）
            compute = Mathf.Min(ComputeMax, compute + ComputeRegenPerSecond * dt * (systemLockActive ? 0.5f : 1f));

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
                }
                if (systemLockActive) rate *= 0.5f;
                r.progress += rate * dt;
                if (r.progress >= r.workNeeded)
                {
                    r.progress = r.workNeeded;
                    r.resolved = true;
                    clearedRoots++;
                    if (ag != null && ag.phase != AgentPhase.Stopped) ag.SendHome();
                    // prevent pending cascades
                    for (int k = 0; k < cascades.Count; k++)
                    {
                        var c = cascades[k];
                        if (c.parent == r && !c.cascadeActive && !c.resolved && !c.prevented)
                        {
                            c.prevented = true;
                            preventedCount++;
                            ShowBanner("PREVENTED // " + c.id + " " + c.title);
                        }
                    }
                    ShowBanner("ROOT RESOLVED // " + r.id);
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
                if (idle == null && tempAgent != null && tempAgent.gameObject.activeSelf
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
                    ShowBanner("ITEM REQUIRED // " + ItemName(need));
                }
            }

            // ---- pickups ----
            for (int i = 0; i < pickupObjects.Count; i++)
            {
                if (pickupTaken[i]) continue;
                if (inventory.Count >= MaxItems) continue;
                float d = Vector3.Distance(new Vector3(ppos.x, 0f, ppos.z), new Vector3(pickupObjects[i].transform.position.x, 0f, pickupObjects[i].transform.position.z));
                float dy = Mathf.Abs(ppos.y - pickupObjects[i].transform.position.y);
                if (d < 1.5f && dy < 2f)
                {
                    pickupTaken[i] = true;
                    pickupObjects[i].SetActive(false);
                    inventory.Add(pickupKinds[i]);
                    ShowBanner("PICKED UP // " + ItemName(pickupKinds[i]) + " (" + inventory.Count + "/" + MaxItems + ")");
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
                            ShowBanner("NO OXYGEN // BLOCKED");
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
                bool show = !c.prevented && !c.resolved && !c.cascadeActive && (c.parent == null || !c.parent.resolved);
                if (!show)
                {
                    if (lr.enabled) lr.enabled = false;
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
                    Vector3 p = Vector3.Lerp(from, to, t);
                    p.y += 4f * t * (1f - t) * arc;
                    lr.SetPosition(k, p);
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
            ShowBanner("CASCADE // " + c.id + " " + c.title);

            switch (c.kind)
            {
                case AccidentKind.Shutter:
                    if (shutterBarrier != null) shutterBarrier.SetActive(true);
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
                        ShowBanner("AGENT STOPPED // " + victim.agentName);
                    }
                    break;
            }
        }

        private void ResolveCascade(IncidentSite c, bool byHumanItem)
        {
            c.resolved = true;
            clearedCascades++;
            if (c.kind == AccidentKind.Shutter && shutterBarrier != null) shutterBarrier.SetActive(false);
            if (c.kind == AccidentKind.AgentDown && agentDownVictim != null)
            {
                agentDownVictim.Revive();
                agentDownVictim = null;
            }
            if (c.assignedAgent != null && c.assignedAgent.phase != AgentPhase.Stopped) c.assignedAgent.SendHome();
            c.assignedAgent = null;
            ShowBanner((byHumanItem ? "ITEM CLEARED // " : "AGENT CLEARED // ") + c.id + " " + c.title);
        }

        // ------------------------------------------------------------------ HUD

        private GUIStyle _label;
        private GUIStyle _small;
        private GUIStyle _big;
        private GUIStyle _title;

        private void EnsureStyles()
        {
            if (_label != null) return;
            int h = Mathf.Max(14, Screen.height / 48);
            _label = new GUIStyle(GUI.skin.label);
            _label.fontSize = h;
            _label.normal.textColor = Color.white;
            _small = new GUIStyle(_label);
            _small.fontSize = Mathf.Max(11, h - 4);
            _big = new GUIStyle(_label);
            _big.fontSize = h * 2;
            _big.fontStyle = FontStyle.Bold;
            _title = new GUIStyle(_label);
            _title.fontSize = h * 3;
            _title.fontStyle = FontStyle.Bold;
            _title.alignment = TextAnchor.MiddleCenter;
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

        private void OnGUI()
        {
            EnsureStyles();
            float w = Screen.width;
            float h = Screen.height;
            int fs = Mathf.Max(14, Screen.height / 48);

            if (phase == Phase.Title)
            {
                GUI.color = new Color(0f, 0f, 0f, 0.72f);
                GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(0f, h * 0.22f, w, fs * 4), "ORDIA T4", _title);
                GUI.Label(new Rect(0f, h * 0.36f, w, fs * 2), "OPERATIONAL TEST SECTOR 04  //  ADMINISTRATOR FPS", _big);
                GUI.Label(new Rect(0f, h * 0.50f, w, fs * 2), "CLICK OR PRESS ENTER TO START", _big);
                GUI.Label(new Rect(0f, h * 0.66f, w, fs * 5),
                    "ROOT INCIDENTS (A-D): AGENTS + YOUR [E] SUPPORT\nDISPATCH COSTS COMPUTE (CP) - IT REGENERATES OVER TIME\nWAVE LINES: GREEN / YELLOW / RED = TIME UNTIL CASCADE\nCASCADES: USE [F] WITH THE RIGHT ITEM, OR LET AN AGENT CLEAR IT\nWASD MOVE  MOUSE LOOK  SPACE JUMP  SHIFT SPRINT  R RESTART",
                    _small);
                return;
            }

            // top bar
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(new Rect(0f, 0f, w, fs * 2.4f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            int tl = Mathf.CeilToInt(TimeLeft);
            GUI.Label(new Rect(fs, fs * 0.5f, w * 0.34f, fs * 1.6f), "ORDIA T4 // SECTOR 04", _label);
            GUI.Label(new Rect(w * 0.30f, fs * 0.5f, w * 0.16f, fs * 1.6f), "TIME " + (tl / 60).ToString("00") + ":" + (tl % 60).ToString("00"), _label);
            GUI.Label(new Rect(w * 0.46f, fs * 0.5f, w * 0.12f, fs * 1.6f), "HP " + Mathf.CeilToInt(hp), _label);
            GUI.Label(new Rect(w * 0.54f, fs * 0.5f, w * 0.16f, fs * 1.6f), "CP " + Mathf.CeilToInt(compute) + "/" + (int)ComputeMax, _label);
            GUI.Label(new Rect(w * 0.70f, fs * 0.5f, w * 0.30f, fs * 1.6f),
                "ROOT " + clearedRoots + "/" + roots.Count + "   PREVENTED " + preventedCount + "   CLEARED " + clearedCascades, _label);

            // root list (right top)
            float panelW = Mathf.Max(320f, w * 0.28f);
            float listX = w - panelW;
            float y = fs * 3.0f;
            float rowH = fs * 3.2f;
            for (int i = 0; i < roots.Count; i++)
            {
                var r = roots[i];
                GUI.color = new Color(0f, 0f, 0f, 0.5f);
                GUI.DrawTexture(new Rect(listX, y, panelW - 8f, rowH - 4f), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(listX + fs * 0.5f, y + 2f, panelW, fs * 1.5f), r.id + "  " + r.title, _small);
                GUI.Label(new Rect(listX + fs * 0.5f, y + fs * 1.3f, panelW * 0.7f, fs * 1.5f), r.StatusLabel, _small);
                Color c = r.resolved ? new Color(0.3f, 0.9f, 0.5f) : new Color(0.3f, 0.75f, 0.95f);
                Bar(new Rect(listX + fs * 0.5f, y + rowH - fs * 1.15f, panelW - fs * 1.4f, fs * 0.55f), r.Progress01, c);
                y += rowH;
            }

            // cascade list
            y += fs * 0.4f;
            for (int i = 0; i < cascades.Count; i++)
            {
                var c = cascades[i];
                Color col = Color.white;
                string label = c.id + "  " + c.title + "  ";
                if (c.prevented) { col = new Color(0.55f, 0.9f, 0.6f); label += "PREVENTED"; }
                else if (c.resolved) { col = new Color(0.55f, 0.9f, 0.6f); label += "CLEARED"; }
                else if (!c.cascadeActive)
                {
                    float rem = Mathf.Max(0f, c.cascadeAt - elapsed);
                    label += "T-" + Mathf.CeilToInt(rem) + "s";
                    float ratio = c.triggerDelay > 0f ? rem / c.triggerDelay : 0f;
                    col = ratio > 0.5f ? new Color(0.45f, 0.95f, 0.5f) : (ratio > 0.2f ? new Color(1f, 0.9f, 0.35f) : new Color(1f, 0.4f, 0.3f));
                }
                else { col = new Color(1f, 0.35f, 0.25f); label += "ACTIVE"; }
                GUI.color = col;
                GUI.Label(new Rect(listX + fs * 0.5f, y, panelW, fs * 1.4f), label, _small);
                y += fs * 1.55f;
            }
            GUI.color = Color.white;

            // inventory (bottom left)
            GUI.Label(new Rect(fs, h - fs * 3.2f, w * 0.6f, fs * 1.5f), "ITEMS " + inventory.Count + "/" + MaxItems, _label);
            string inv = "";
            for (int i = 0; i < inventory.Count; i++) inv += (i > 0 ? "  |  " : "") + ItemName(inventory[i]);
            if (inv.Length > 0) GUI.Label(new Rect(fs, h - fs * 1.9f, w * 0.6f, fs * 1.5f), inv, _small);

            // center prompt / crosshair
            GUI.color = new Color(1f, 1f, 1f, 0.85f);
            GUI.Label(new Rect(w * 0.5f - fs, h * 0.5f - fs, fs * 2f, fs * 2f), "+", _label);
            GUI.color = Color.white;

            if (focusRoot != null && phase == Phase.Playing)
            {
                GUI.Label(new Rect(0f, h * 0.70f, w, fs * 2f), "[E] HOLD TO SUPPORT ROOT " + focusRoot.id + "  (" + Mathf.RoundToInt(focusRoot.Progress01 * 100f) + "%)", _big);
            }
            else if (focusCascade != null && phase == Phase.Playing)
            {
                ItemKind need = RequiredItem(focusCascade.kind);
                bool have = inventory.Contains(need);
                string t = have ? "[F] USE " + ItemName(need) : "NEED " + ItemName(need) + " - FIND ITEM PAD";
                GUI.Label(new Rect(0f, h * 0.70f, w, fs * 2f), t, _big);
            }

            // banner
            if (!string.IsNullOrEmpty(banner) && Time.unscaledTime < bannerUntil)
            {
                GUI.Label(new Rect(0f, h * 0.12f, w, fs * 2f), banner, _big);
            }

            // end overlays
            if (phase == Phase.Cleared || phase == Phase.TimeUp || phase == Phase.AdminDown)
            {
                GUI.color = new Color(0f, 0f, 0f, 0.62f);
                GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
                GUI.color = Color.white;
                if (phase == Phase.Cleared)
                {
                    GUI.Label(new Rect(0f, h * 0.28f, w, fs * 4f), "SECTOR CLEAR", _title);
                    GUI.Label(new Rect(0f, h * 0.46f, w, fs * 2f),
                        "TIME " + clearTime.ToString("0.0") + "s   ROOTS " + clearedRoots + "   PREVENTED " + preventedCount + "   CASCADES " + clearedCascades, _big);
                }
                else if (phase == Phase.TimeUp)
                {
                    GUI.Label(new Rect(0f, h * 0.28f, w, fs * 4f), "TIME UP", _title);
                    GUI.Label(new Rect(0f, h * 0.46f, w, fs * 2f),
                        "ROOTS " + clearedRoots + "/" + roots.Count + "   PREVENTED " + preventedCount + "   CASCADES " + clearedCascades, _big);
                }
                else
                {
                    GUI.Label(new Rect(0f, h * 0.28f, w, fs * 4f), "ADMIN DOWN", _title);
                    GUI.Label(new Rect(0f, h * 0.46f, w, fs * 2f), "FIRE DAMAGE - USE EXTINGUISHER OR STAY OUT", _big);
                }
                GUI.Label(new Rect(0f, h * 0.66f, w, fs * 2f), "PRESS R TO RETRY", _big);
            }

            if (phase == Phase.Playing && Cursor.lockState != CursorLockMode.Locked)
            {
                GUI.color = new Color(0f, 0f, 0f, 0.5f);
                GUI.DrawTexture(new Rect(0f, h * 0.42f, w, fs * 3f), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(0f, h * 0.44f, w, fs * 2f), "CLICK TO RESUME", _big);
            }
        }
    }
}
