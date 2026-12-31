using UnityEngine;

namespace Wyrwa
{
    public sealed partial class AllyArrows
    {
        /// <summary>The vault lies far above the map, but nobody is to see that: from outside somebody who is in there is behind the round door, and the other way round.</summary>
        V2 Through(V2 w)
        {
            if (s.map.hall == null) return w; bool here = cam.transform.position.y > Terrain.Loft, there = HoardTune.Inside(w); if (here == there) return w; return new V2(HoardTune.Mid, here ? HoardTune.Floor : s.map.hall[1]);
        }
    }
}
