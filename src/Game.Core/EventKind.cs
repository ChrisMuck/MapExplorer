using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{

public enum EventKind
{
    LocationDiscovery,
    ScoutReport,
    ScoutOverdue,
    WarningSign,
    FactionReaction,
    FoundObject,
    WorldConsequence,
    Hunger
}
}
