using UnityEngine;

namespace Ordia.T4
{
    public class AgentMachine : MonoBehaviour
    {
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

        public void Init(string displayName, string cap, float moveSpeed, float rate, bool temporary, Vector3 dock, GameObject visual)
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
            if (visual != null)
            {
                visual.transform.SetParent(transform, false);
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
            }
        }

        public void Assign(IncidentSite site)
        {
            target = site;
            hasArrived = false;
            phase = AgentPhase.EnRoute;
        }

        public void Withdraw()
        {
            target = null;
            hasArrived = false;
            phase = AgentPhase.Docked;
        }

        public void SendHome()
        {
            phase = AgentPhase.Done;
        }

        public void StopWorking()
        {
            phase = AgentPhase.Stopped;
        }

        public void Revive()
        {
            if (phase != AgentPhase.Stopped) return;
            if (target != null) phase = hasArrived ? AgentPhase.Working : AgentPhase.EnRoute;
            else phase = AgentPhase.Docked;
        }

        void Update()
        {
            if (phase == AgentPhase.Stopped) return;
            bobSeed += Time.deltaTime;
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

            Vector3 pos = Vector3.MoveTowards(transform.position, goal, spd * Time.deltaTime);
            float bob = (Mathf.Sin(bobSeed * 2.1f) * 0.5f + 0.5f) * 0.05f;
            transform.position = new Vector3(pos.x, pos.y + bob, pos.z);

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
