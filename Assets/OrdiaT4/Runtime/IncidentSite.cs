using UnityEngine;

namespace Ordia.T4
{
    public class IncidentSite : MonoBehaviour
    {
        public string id = "A";
        public string title = "";
        public bool isCascade;
        public AccidentKind kind = AccidentKind.None;

        public IncidentSite parent;
        public float triggerDelay = 30f;
        public float cascadeAt;
        public bool cascadeActive;
        public bool prevented;
        public float zoneRadius = 4.5f;

        public float workNeeded = 100f;
        public float progress;
        public bool resolved;
        public AgentMachine assignedAgent;
        public IncidentPhase phase = IncidentPhase.Unassigned;

        public Vector3 MarkerPosition { get { return transform.position; } }
        public Vector3 StandPoint { get { return transform.position + Vector3.up * 1.5f; } }
        public float Progress01 { get { return workNeeded <= 0f ? 0f : Mathf.Clamp01(progress / workNeeded); } }

        public bool IsBlocked { get { return false; } }

        public string StatusLabel
        {
            get
            {
                if (isCascade)
                {
                    if (prevented) return "PREVENTED";
                    if (resolved) return "CLEARED";
                    if (!cascadeActive) return "T-" + Mathf.Max(0, Mathf.CeilToInt(cascadeAt - 0f)) + "s";
                    if (assignedAgent != null && assignedAgent.hasArrived) return "AGENT " + assignedAgent.agentName;
                    return "ACTIVE";
                }
                if (resolved) return "RESOLVED";
                if (assignedAgent == null) return "UNASSIGNED";
                if (assignedAgent.phase == AgentPhase.Stopped) return "AGENT STOPPED";
                if (!assignedAgent.hasArrived) return "EN ROUTE " + assignedAgent.agentName;
                return "WORKING " + Mathf.RoundToInt(Progress01 * 100f) + "%";
            }
        }
    }
}
