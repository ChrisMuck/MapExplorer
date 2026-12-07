using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{

public enum ScoutMissionFocus
{
    Survey,
    Route,
    Resources,
    FactionSigns,
    Ruins,
    /// <summary>Weather and dangerous paths (core concept 6.3).</summary>
    Hazards,
    /// <summary>Signs of missing scouts; pinpoints where they lie (core concept 6.3).</summary>
    MissingPersons
}
}
