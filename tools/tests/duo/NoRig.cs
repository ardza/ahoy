namespace Ahoy.AtSea { sealed class RigShow { internal RigShow(LegSea s) { } internal void End() { } internal void Tick(in LegState s, float dt) { } }
    sealed class RaftHarm { internal static int Shown; internal RaftHarm(LegSea s) { } internal void End() { } internal void Tick(in RaftState s, in RaftWear w, float dt) { Shown++; } } }
