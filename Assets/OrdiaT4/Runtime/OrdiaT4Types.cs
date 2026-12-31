namespace Ordia.T4
{
    public enum AgentPhase
    {
        Docked,
        EnRoute,
        Working,
        Waiting,
        Stopped,
        Done
    }

    public enum IncidentPhase
    {
        Unassigned,
        AgentEnRoute,
        AgentWorking,
        NeedsSupport,
        Resolved
    }

    public enum AccidentKind
    {
        None,
        Fire,
        Cold,
        NoOxygen,
        Shutter,
        SystemLock,
        AgentDown
    }

    public enum ItemKind
    {
        None,
        Extinguisher,
        ColdSuit,
        OxygenTank,
        Wrench,
        CardKey,
        EnergyCan
    }
}
