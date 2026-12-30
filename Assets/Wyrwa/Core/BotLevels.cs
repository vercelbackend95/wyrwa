using System;

namespace Wyrwa
{
    /// <summary>
    /// What a difficulty level changes: only how a bot plays. Health, damage, speed and cooldowns are the same
    /// for everyone, and no level lets a bot know more than it sees.
    /// </summary>
    public sealed class BotTuning
    {
        public float skillMin, skillMax;    // every bot draws its own value from this range: steadier aim, better lead on moving targets
        public float spread;                // aim error in radians added to what the skill value gives
        public float reaction;              // seconds added between seeing an enemy and the first shot
        public float pause;                 // up to this many seconds added between shots
        public float turn;                  // how fast the aim follows, 1 = normal
        public float skillReaction;         // seconds an enemy must be in view before a skill is used
        public float fire, doom, slam;      // chance per tick to use the skill once it would work
        public float use;                   // the same for the skills of every other hero
        public float hop;                   // chance per tick to jump aside in a close fight
        public float dodge = 99;            // steps out of the way of a rocket it can see, this many seconds after the shot
    }

    public static class BotLevels
    {
        public const int Easy = 0, Medium = 1, Hard = 2;

        static readonly BotTuning easy = new BotTuning { skillMin = 0.05f, skillMax = 0.25f, spread = 0.14f, reaction = 0.45f, pause = 1.3f, turn = 0.35f, skillReaction = 1.1f, fire = 0.015f, doom = 0.004f, slam = 0.008f, use = 0.008f, hop = 0.006f };
        static readonly BotTuning medium = new BotTuning { skillMin = 0.4f, skillMax = 0.75f, spread = 0, reaction = 0, pause = 0, turn = 1, skillReaction = 0.3f, fire = 1, doom = 0.05f, slam = 0.10f, use = 0.06f, hop = 0.02f };
        static readonly BotTuning hard = new BotTuning { skillMin = 0.92f, skillMax = 1f, spread = 0, reaction = 0, pause = 0, turn = 1.7f, skillReaction = 0.12f, fire = 1, doom = 0.4f, slam = 0.5f, use = 0.35f, hop = 0.045f, dodge = 0.06f };

        /// <summary>Any other number means medium.</summary>
        public static BotTuning Get(int level) => level == Easy ? easy : level == Hard ? hard : medium;
    }

    /// <summary>What only good bots do. It uses things in plain view, never anything behind a wall.</summary>
    public static class BotTricks
    {
        /// <summary>-1 or 1: which way to step because a visible enemy rocket is about to land here. 0 when safe.</summary>
        public static int Danger(World w, int me, in PlayerState p, float age, out bool low)
        {
            low = false; const float dt = 1f / 30;
            foreach (var r in w.rockets)
            {
                bool doom = r.weapon == Weapons.Doom; if (w.players[r.owner].team == p.team || (doom ? Tune.DoomLife : 3) - r.life < age) continue;
                var d = r.pos - p.Center; if (d.LenSq > 400) continue; w.terrain.Ray(p.Center, d.Norm, d.Len, out bool wall); if (wall) continue;
                var at = r.pos; var v = r.vel; float g = doom ? 0 : Weapons.All[r.weapon].gravity, reach = doom ? 1.4f : Weapons.All[r.weapon].blast + 0.9f;
                for (float t = 0; t < 0.6f; t += dt)
                {
                    v.y -= g * dt; at = at + v * dt; bool end = w.terrain.Solid(at); var o = p.Center + p.vel * Math.Min(t, 0.15f) - at;
                    if (o.Len < reach) { low = at.y < p.Center.y + 0.3f; return o.x >= 0 ? 1 : -1; }
                    if (end) break;
                }
            }
            return 0;
        }
    }
}
