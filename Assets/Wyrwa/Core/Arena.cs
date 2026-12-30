using System;

namespace Wyrwa
{
    /// <summary>What can be played: a map together with the mode it was made for.</summary>
    public sealed class Arena
    {
        public delegate Terrain Builder(out MapData map);
        /// <summary>name: the map. mode and goal: what one reads before the match.</summary>
        public string name, mode, goal;
        public Builder build; public Func<GameMode> rules;
        /// <summary>The picture of two people at one screen spans half of the map: a mode that sends rivals to opposite ends does not fit in it.</summary>
        public bool rivalsAtOneScreen = true;
        /// <summary>Its mode is played for flags. Everybody knows it before the first news from the host.</summary>
        public bool flags;
        public Terrain Build(out MapData map) { var t = build(out map); map.arena = Array.IndexOf(Arenas.All, this); return t; }
    }

    public static class Arenas
    {
        public const int Mine = 0, Castles = 1;
        /// <summary>The place in this list is the number sent over the network: always add at the end.</summary>
        public static readonly Arena[] All =
        {
            new Arena { name = "Kopalnia Zmierzch", mode = "Drużynowy deathmatch", goal = $"Wygrywa drużyna, która pierwsza zdobędzie {TeamDeathmatch.Goal} eliminacji", build = MapBuilder.Build, rules = () => new TeamDeathmatch() },
            new Arena { name = "Dwa Zamki", mode = "Zdobądź flagę", goal = "Zabierz flagę wroga i oddaj ją na polu obok swojej. Wygrywają trzy flagi", build = MapBuilder.BuildCastles, rules = () => new CaptureTheFlag(), flags = true, rivalsAtOneScreen = false },
        };
        /// <summary>Any other number means the first one.</summary>
        public static Arena Get(int i) => i >= 0 && i < All.Length ? All[i] : All[0];
    }
}
