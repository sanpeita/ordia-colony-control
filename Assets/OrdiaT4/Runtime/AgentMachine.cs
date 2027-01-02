using UnityEngine;
using UnityEngine.AI;

namespace Ordia.T4
{
    public class AgentMachine : MonoBehaviour
    {
        /// <summary>タイトル画面・結果画面では false。エージェントロボを止める。</summary>
        public static bool SimulationRunning = true;

        public string agentName = "AGENT";
        public string capability = "FREE";
        public float speed = 4.6f;
        public float workRate = 4f;
        public float dispatchCost = 0f;
        public bool isTemporary;
        public AgentPhase phase = AgentPhase.Docked;
        public IncidentSite target;
        public bool hasArrived;

        private Vector3 dockPosition;
        private float bobSeed;
        private Transform visualRoot;
        private NavMeshAgent nav;
        private Vector3 lastGoal;
        private bool hasGoal;

        public void Init(string displayName, string cap, float moveSpeed, float rate, bool temporary, Vector3 dock, GameObject visual)
        {
            Init(displayName, cap, moveSpeed, rate, temporary, dock, visual, Color.white, 0f);
        }

        public void Init(string displayName, string cap, float moveSpeed, float rate, bool temporary, Vector3 dock, GameObject visual, Color accentColor, float visualYaw = 0f)
        {
            agentName = displayName;
            capability = cap;
            speed = moveSpeed;
            workRate = rate;
            isTemporary = temporary;
            dockPosition = dock;
            bobSeed = Random.value * 10f;
            transform.position = dock;
            phase = AgentPhase.Docked;
            hasArrived = false;
            hasGoal = false;

            nav = GetComponent<NavMeshAgent>();
            if (nav == null) nav = gameObject.AddComponent<NavMeshAgent>();
            nav.radius = 0.45f;
            nav.height = 1.7f;
            nav.speed = speed;
            nav.acceleration = 30f;
            nav.angularSpeed = 720f;
            nav.stoppingDistance = 0.6f;
            nav.autoBraking = true;
            nav.updateRotation = false;
            nav.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;

            NavMeshHit hit;
            if (NavMesh.SamplePosition(dock, out hit, 8f, NavMesh.AllAreas))
            {
                nav.Warp(hit.position);
            }

            if (visual != null)
            {
                visual.transform.SetParent(transform, false);
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.Euler(0f, visualYaw, 0f);
                visualRoot = visual.transform;
                // 壁の向こう側にいるときはワイヤーフレームのゴーストを重ねる
                AgentWireGhost.Attach(gameObject, visual, accentColor);
            }
        }

        public void Assign(IncidentSite site)
        {
            target = site;
            hasArrived = false;
            hasGoal = false;
            phase = AgentPhase.EnRoute;
        }

        public void Withdraw()
        {
            target = null;
            hasArrived = false;
            hasGoal = false;
            phase = AgentPhase.Docked;
        }

        public void SendHome()
        {
            target = null;
            hasGoal = false;
            phase = AgentPhase.Done;
        }

        public void StopWorking()
        {
            phase = AgentPhase.Stopped;
            if (nav != null && nav.enabled && nav.isOnNavMesh) nav.isStopped = true;
        }

        public void Revive()
        {
            if (phase != AgentPhase.Stopped) return;
            if (nav != null && nav.enabled && nav.isOnNavMesh) nav.isStopped = false;
            hasGoal = false;
            if (target != null) phase = hasArrived ? AgentPhase.Working : AgentPhase.EnRoute;
            else phase = AgentPhase.Docked;
        }

        void Update()
        {
            if (!SimulationRunning) return;
            if (phase == AgentPhase.Stopped) return;

            bobSeed += Time.deltaTime;
            if (visualRoot != null)
            {
                float bob = (Mathf.Sin(bobSeed * 2.1f) * 0.5f + 0.5f) * 0.05f;
                visualRoot.localPosition = new Vector3(0f, bob, 0f);
            }

            Vector3 goal;
            float spd;
            switch (phase)
            {
                case AgentPhase.EnRoute:
                    if (target == null) { phase = AgentPhase.Docked; return; }
                    goal = target.StandPoint;
                    spd = speed;
                    break;
                case AgentPhase.Working:
                case AgentPhase.Waiting:
                    if (target == null) { phase = AgentPhase.Docked; return; }
                    goal = target.StandPoint;
                    spd = 2.4f;
                    break;
                case AgentPhase.Done:
                case AgentPhase.Docked:
                    goal = dockPosition;
                    spd = speed;
                    break;
                default:
                    return;
            }

            bool navReady = nav != null && nav.enabled && nav.isOnNavMesh;

            if (navReady)
            {
                nav.speed = spd;
                if (!hasGoal || (goal - lastGoal).sqrMagnitude > 0.04f)
                {
                    nav.SetDestination(goal);
                    lastGoal = goal;
                    hasGoal = true;
                }

                if (phase == AgentPhase.EnRoute && target != null)
                {
                    bool arrivedByNav = !nav.pathPending && nav.remainingDistance <= 1.0f;
                    bool arrivedByDistance = Vector3.Distance(transform.position, goal) < 1.0f;
                    // 階が違う場所（デッキ下など）を「到着」と誤認しないよう、高さも一致を要求する
                    bool sameLevel = Mathf.Abs(transform.position.y - goal.y) < 1.5f;
                    if ((arrivedByNav && sameLevel) || arrivedByDistance)
                    {
                        hasArrived = true;
                        phase = AgentPhase.Working;
                        hasGoal = false;
                        Debug.Log("ORDIA_AGENT_ARRIVED: " + agentName + " pos=" + transform.position.ToString("F1")
                            + " remaining=" + nav.remainingDistance.ToString("F2") + " target=" + (target != null ? target.id : "-"));
                    }
                }

                Vector3 look;
                if (phase == AgentPhase.Working || phase == AgentPhase.Waiting) look = target.MarkerPosition - transform.position;
                else look = nav.desiredVelocity;
                look.y = 0f;
                if (look.sqrMagnitude > 0.02f)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look.normalized), Time.deltaTime * 5f);
                }
                return;
            }

            // ---- fallback (NavMesh が無いとき): 直線移動 ----
            Vector3 pos = Vector3.MoveTowards(transform.position, goal, spd * Time.deltaTime);
            transform.position = pos;

            if (phase == AgentPhase.EnRoute && target != null)
            {
                if (Vector3.Distance(transform.position, target.StandPoint) < 0.9f)
                {
                    hasArrived = true;
                    phase = AgentPhase.Working;
                }
            }
            if ((phase == AgentPhase.Working || phase == AgentPhase.Waiting) && target != null)
            {
                Vector3 look = target.MarkerPosition - transform.position;
                look.y = 0f;
                if (look.sqrMagnitude > 0.01f)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look.normalized), Time.deltaTime * 4f);
                }
            }
        }
    }
}
