using System;
using System.Collections.Generic;

namespace Wyrwa
{
    /// <summary>How many play in one team, and who the bots play. Every kind of match (alone, wifi, two pads, both modes) takes its size from here.</summary>
    public static class Teams
    {
        /// <summary>Players in one team. Tune.MaxPlayers has to hold two teams of them.</summary>
        public const int Size = 4;
        /// <summary>Players in one match.</summary>
        public const int All = Size * 2;

        /// <summary>Gives every bot a hero that nobody in his team has yet, as long as there are enough heroes. People keep what they chose.</summary>
        public static void Cast(IList<PlayerSetup> l, uint seed)
        {
            var cast = Heroes.Cast(seed); int next = 0; if (cast.Length == 0) return;
            for (int i = 0; i < l.Count; i++)
            {
                if (!l[i].bot) continue; int pick = 0, least = int.MaxValue;
                for (int k = 0; k < cast.Length; k++)
                {   // the one this team has least often, in the order of the cast
                    byte h = cast[(next + k) % cast.Length]; int n = 0; for (int j = 0; j < l.Count; j++) if (j != i && l[j].team == l[i].team && (j < i || !l[j].bot) && l[j].hero == h) n++;
                    if (n < least) { least = n; pick = (next + k) % cast.Length; }
                }
                var s = l[i]; s.hero = cast[pick]; l[i] = s; next = (pick + 1) % cast.Length;
            }
        }
    }

    public sealed partial class World
    {
        /// <summary>For tests with a few people on a stage: everybody from this seat on is out and stays out.</summary>
        public void Bench(int from) { for (int i = from; i < players.Length; i++) if (players[i].used) { ReplaceIdle(i); inputs[i] = default; players[i].alive = false; players[i].respawn = 1e6f; } }
    }
}
