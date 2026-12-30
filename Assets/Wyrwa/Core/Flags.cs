using System;

namespace Wyrwa
{
    public enum FlagState : byte { Home, Carried, Dropped }

    /// <summary>The flag of one team. pos is where its pole stands: on its own stand, at the feet of whoever has it, or on the ground.</summary>
    public struct Flag
    {
        public FlagState state; public V2 pos, vel;
        /// <summary>Who has it, -1 when nobody does.</summary>
        public sbyte by;
        /// <summary>On the ground: seconds until it goes home by itself.</summary>
        public float left;
        /// <summary>Seconds it may still be carried before it goes home by itself. Being dropped and taken again does not make it longer.</summary>
        public float hold;
    }

    /// <summary>
    /// Two castles, a flag in each. Take the other team's flag and carry it to the place beside your own stand (MapData.flagDrop): a point, but only while your own flag is at home.
    /// Whoever falls drops it. The first touch of a team mate sends a fallen flag home, and so does time; nobody can hide with a flag for longer than a minute. Where both flags are is no secret to anyone.
    /// </summary>
    public sealed class CaptureTheFlag : GameMode
    {
        public int target = 3;
        /// <summary>Time was up with an even score: the next flag wins.</summary>
        public bool overtime;
        public override string Name => "Zdobądź flagę";
        public override float Duration => 420;
        public override bool Flags => true;
        public override float Respawn => Tune.FlagRespawn;

        public override void Start(World w) { for (int t = 0; t < 2; t++) w.flags[t] = new Flag { pos = w.map.flagBase[t], by = -1 }; }
        /// <summary>Everybody comes in at home, somewhere in the castle.</summary>
        public override bool Home(World w, int team, out float x0, out float x1, out float y0, out float y1)
        {
            var h = w.map.home; x0 = x1 = y0 = y1 = 0; if (h == null) return false;
            x0 = team == 0 ? h[0] : Terrain.Width - h[2]; x1 = team == 0 ? h[2] : Terrain.Width - h[0]; y0 = h[1]; y1 = h[3]; return true;
        }
        /// <summary>He died, or the shared picture carried him away: the flag stays where he was.</summary>
        public override void Leaves(World w, int i)
        {
            ref var p = ref w.players[i]; if (!p.flag) return; p.flag = false; int t = 1 - p.team;
            w.flags[t] = new Flag { state = FlagState.Dropped, by = -1, hold = w.flags[t].hold, pos = p.pos + new V2(0, 0.3f), vel = new V2(M.Clamp(p.vel.x * 0.3f, -4, 4), 6), left = Tune.FlagReturn };
            w.events.Add(new GameEvent { type = Ev.FlagDropped, a = (sbyte)i, b = (sbyte)t, pos = p.pos });
        }

        public override void Tick(World w, float dt)
        {
            for (int t = 0; t < 2; t++)
            {
                ref var f = ref w.flags[t];
                if (f.state == FlagState.Carried) { f.pos = w.players[f.by].pos; f.vel = w.players[f.by].vel; if ((f.hold -= dt) <= 0) { w.players[f.by].flag = false; Return(w, t, -1); } continue; }
                if (f.state == FlagState.Dropped) { Fall(w.terrain, ref f, dt); f.left -= dt; if (f.left <= 0) { Return(w, t, -1); continue; } }
                // Its own team first: when two arrive in the same moment, the flag is safe
                int thief = -1; bool back = false;
                for (int i = 0; i < w.players.Length && !back; i++)
                {
                    if (!w.players[i].alive || !Near(w.players[i], f.pos)) continue;
                    if (w.players[i].team == t) { if (f.state == FlagState.Dropped) { w.players[i].returns++; Return(w, t, i); back = true; } }
                    else if (thief < 0) thief = i;
                }
                if (back || thief < 0) continue;
                bool stand = f.state == FlagState.Home; f.state = FlagState.Carried; f.by = (sbyte)thief; f.left = 0; if (stand) f.hold = Tune.FlagHold; else f.hold = Math.Max(f.hold, 8); f.pos = w.players[thief].pos; w.players[thief].flag = true;
                w.events.Add(new GameEvent { type = Ev.FlagTaken, a = (sbyte)thief, b = (sbyte)t, kind = (byte)(stand ? 1 : 0), pos = f.pos });
            }
            for (int t = 0; t < 2; t++)
            {   // somebody of team t hands in the other flag, beside his own
                ref var f = ref w.flags[1 - t]; if (f.state != FlagState.Carried || w.flags[t].state != FlagState.Home || !Near(w.players[f.by], w.map.flagDrop[t])) continue;
                int i = f.by; w.players[i].flag = false; w.players[i].caps++; w.score[t]++; f = new Flag { pos = w.map.flagBase[1 - t], by = -1 };
                w.events.Add(new GameEvent { type = Ev.FlagScored, a = (sbyte)i, b = (sbyte)t, pos = w.map.flagDrop[t], value = w.score[t] });
            }
            if (w.timer <= 0 && !overtime && w.score[0] == w.score[1]) { overtime = true; w.timer = Tune.FlagOvertime; w.events.Add(new GameEvent { type = Ev.Overtime, value = Tune.FlagOvertime, pos = new V2(Terrain.Width / 2, 30) }); }
        }
        public static bool Near(in PlayerState p, V2 at) => Math.Abs(p.pos.x - at.x) < Tune.FlagReachX && Math.Abs(p.pos.y + 0.5f - at.y) < Tune.FlagReachY;
        static void Return(World w, int t, int by) { var was = w.flags[t].pos; w.flags[t] = new Flag { pos = w.map.flagBase[t], by = -1 }; w.events.Add(new GameEvent { type = Ev.FlagHome, a = (sbyte)by, b = (sbyte)t, pos = was }); }
        /// <summary>A flag on the ground falls until something holds it, and climbs out of ground that grows around it.</summary>
        static void Fall(Terrain t, ref Flag f, float dt)
        {
            if (t.Solid(f.pos.x, f.pos.y + 0.15f)) { f.pos.y += 6 * dt; f.vel = default; return; }
            f.vel.y = Math.Max(f.vel.y - 38 * dt, -20); f.vel.x = M.Approach(f.vel.x, 0, 5 * dt);
            float nx = M.Clamp(f.pos.x + f.vel.x * dt, 1.6f, Terrain.Width - 1.6f); if (t.Solid(nx + Math.Sign(f.vel.x) * 0.3f, f.pos.y + 0.4f)) f.vel.x = 0; else f.pos.x = nx;
            float dy = f.vel.y * dt; int n = Math.Max(1, (int)Math.Ceiling(Math.Abs(dy) / 0.1f));
            for (int i = 0; i < n; i++) { float ny = f.pos.y + dy / n; if (dy < 0 && t.Solid(f.pos.x, ny) || dy > 0 && t.Solid(f.pos.x, ny + 1.6f)) { f.vel.y = 0; if (dy < 0) f.vel.x = M.Approach(f.vel.x, 0, 40 * dt); break; } f.pos.y = ny; }
        }

        public override int Result(World w, bool timeUp)
        {
            if (w.score[0] >= target) return 0;
            if (w.score[1] >= target) return 1;
            if (w.score[0] != w.score[1] && (timeUp || overtime)) return w.score[0] > w.score[1] ? 0 : 1;
            return timeUp ? 2 : -1;
        }
    }

    public partial struct PlayerState
    {
        /// <summary>He has the other team's flag. He runs a little slower with it (Movement), and everybody knows where he is.</summary>
        public bool flag;
        /// <summary>Flags brought home, and own flags sent home, in this match.</summary>
        public byte caps, returns;
    }

    public sealed partial class World
    {
        /// <summary>By team. Only modes with GameMode.Flags use them.</summary>
        public readonly Flag[] flags = new Flag[2];
    }
}
