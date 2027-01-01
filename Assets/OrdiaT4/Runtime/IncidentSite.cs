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
        public int level;

        public float workNeeded = 100f;
        public float progress;
        public bool resolved;
        public AgentMachine assignedAgent;
        public IncidentPhase phase = IncidentPhase.Unassigned;

        public Vector3 standPoint;
        public Vector3 MarkerPosition { get { return transform.position; } }
        public Vector3 StandPoint { get { return standPoint == Vector3.zero ? transform.position : standPoint; } }
        public float Progress01 { get { return workNeeded <= 0f ? 0f : Mathf.Clamp01(progress / workNeeded); } }

        public bool IsBlocked { get { return false; } }

        public string StatusLabel
        {
            get
            {
                if (isCascade)
                {
                    if (prevented) return OrdiaT4Loc.T("st_prevented");
                    if (resolved) return OrdiaT4Loc.T("st_cleared");
                    if (!cascadeActive) return OrdiaT4Loc.F("st_tminus", Mathf.Max(0, Mathf.CeilToInt(cascadeAt - 0f)));
                    if (assignedAgent != null && assignedAgent.hasArrived) return OrdiaT4Loc.F("st_agent", assignedAgent.agentName);
                    return OrdiaT4Loc.T("st_active");
                }
                if (resolved) return OrdiaT4Loc.T("st_resolved");
                if (assignedAgent == null) return OrdiaT4Loc.T("st_unassigned");
                if (assignedAgent.phase == AgentPhase.Stopped) return OrdiaT4Loc.T("st_agent_stopped");
                if (!assignedAgent.hasArrived) return OrdiaT4Loc.F("st_en_route", assignedAgent.agentName);
                return OrdiaT4Loc.F("st_working", Mathf.RoundToInt(Progress01 * 100f));
            }
        }
    }
}
