using System;

namespace Wyrwa
{
    /// <summary>Numbers of the vault behind the smith. First proposal, meant to be tuned by playing.</summary>
    public static class HoardTune
    {
        /// <summary>Seconds a team has to be in the vault without an enemy. While one is there the time stands still; when nobody is there it runs back, Ebb times as fast.</summary>
        public const float Loot = 10f, Ebb = 2f;
        /// <summary>How far from the middle of the round door one may stand to go through it.</summary>
        public const float DoorHalf = 1.7f;
        // Nobody can harm him for a moment after he went through the door, and longer when the vault put him out
        public const float Shield = 0.8f, OutShield = 1.5f, Again = 0.5f;
        /// <summary>The room itself, high above the map where nobody else ever gets: x0, floor, x1, ceiling. Everything around it is iron.</summary>
        public const float X0 = 48.5f, X1 = 63.5f, Floor = 78f, Ceiling = 84.6f, Mid = Terrain.Width / 2;
        /// <summary>The ledge at each end: how far it sticks out, and its upper side.</summary>
        public const float Ledge = 2.6f, LedgeY = Floor + 2.7f, LedgeThick = 0.5f;
        /// <summary>PlayerState.shots of the golden weapon: it never runs out. Death takes it.</summary>
        public const byte Endless = 255;
        /// <summary>The picture of the vault: its middle, and half of its height so that both ends are in it.</summary>
        public static readonly V2 Eye = new V2(Mid, Floor + 3.05f);
        public static float Half(float aspect) => Math.Max(4.7f, 8.3f / aspect);
        /// <summary>He is in the vault.</summary>
        public static bool Inside(V2 p) => p.y > Terrain.Loft;
    }

    public partial struct PlayerState
    {
        /// <summary>He looted the vault: the best version of his weapon, without end, until he dies.</summary>
        public bool Golden => weapon > 0 && shots == HoardTune.Endless;
        public bool InHoard => HoardTune.Inside(pos);
    }

    public static partial class MapBuilder
    {
        /// <summary>The vault: a small room of iron that lies above the sky. Call it last, when the map is mirrored and has its grass: nothing of the map may notice it.</summary>
        static void HoardRoom(Painter p, MapData map)
        {
            p.Rect(HoardTune.X0 - 9, HoardTune.Floor - 4.5f, HoardTune.X1 + 9, Terrain.Top - 0.5f, Mat.Metal, 0.05f); p.CutRect(HoardTune.X0, HoardTune.Floor, HoardTune.X1, HoardTune.Ceiling, 0.05f);
            p.Rect(HoardTune.X0 - 1, HoardTune.LedgeY - HoardTune.LedgeThick, HoardTune.X0 + HoardTune.Ledge, HoardTune.LedgeY, Mat.Metal, 0.12f); p.Rect(HoardTune.X1 - HoardTune.Ledge, HoardTune.LedgeY - HoardTune.LedgeThick, HoardTune.X1 + 1, HoardTune.LedgeY, Mat.Metal, 0.12f);
            for (int y = (int)(Terrain.Loft / C); y < NY; y++) for (int x = 0; x < NX; x++) if (x * C > HoardTune.X0 - 9 && x * C < HoardTune.X1 + 9) map.keep[Terrain.Idx(x, y)] = map.hull[Terrain.Idx(x, y)] = 255;
        }
    }

    public sealed partial class World
    {
        /// <summary>The door behind the smith is open: from his end until somebody has looted the vault or he is back (smithIn).</summary>
        public bool hoardOpen;
        /// <summary>Who has been looting and for how long, 0 to HoardTune.Loot. hoardTeam -1: nobody. hoardHeld: both teams are inside, the time stands still.</summary>
        public float hoardTime; public sbyte hoardTeam = -1; public bool hoardHeld;
        readonly float[] hoardStay = new float[Tune.MaxPlayers], hoardWait = new float[Tune.MaxPlayers]; int hoardDown;

        /// <summary>Where one stands to go in.</summary>
        public V2 HoardDoor => new V2(HoardTune.Mid, map.hall[1]);
        /// <summary>In front of the round door, on either side of it.</summary>
        public static bool AtDoor(MapData map, V2 p) => map.hall != null && Math.Abs(p.x - HoardTune.Mid) < HoardTune.DoorHalf && (HoardTune.Inside(p) ? p.y < HoardTune.Floor + 1 : p.y > map.hall[1] - 0.3f && p.y < map.hall[1] + 1);

        void HoardOpens() { hoardOpen = true; hoardTime = 0; hoardTeam = -1; hoardHeld = false; Array.Clear(hoardStay, 0, hoardStay.Length); Emit(Ev.HoardOpen, -1, -1, HoardDoor); }
        /// <summary>Shuts the door and puts out everybody who is still inside. far: to the ends of the hall, away from the smith.</summary>
        void HoardShuts(bool looted, bool far)
        {
            hoardOpen = false; hoardHeld = false; hoardTime = 0; hoardTeam = -1; Emit(Ev.HoardShut, -1, -1, HoardDoor, 0, (byte)(looted ? 1 : 0));
            for (int i = 0, n = 0; i < SmithTune.Seat; i++) if (players[i].used && players[i].alive && players[i].InHoard) { HoardGo(i, false, (n % 2 == 0 ? 1 : -1) * ((far ? 7.5f : 1.2f) + n / 2 * 1.3f)); players[i].shield = Math.Max(players[i].shield, HoardTune.OutShield); n++; }
        }

        /// <summary>Through the door, in or out. dx: how far from its middle he comes out.</summary>
        void HoardGo(int i, bool into, float dx)
        {
            ref var p = ref players[i]; var from = p.pos; p.pos = new V2(HoardTune.Mid + dx, (into ? HoardTune.Floor : map.hall[1]) + 0.05f); mode.Leaves(this, i); p.vel = default; p.stun = p.fire = 0; p.slam = 0; Loose(ref p); p.grounded = true; p.airJumps = Tune.AirJumps;
            p.shield = Math.Max(p.shield, HoardTune.Shield); hoardWait[i] = HoardTune.Again; hoardStay[i] = 0; Movement.Unstick(terrain, ref p); Emit(into ? Ev.HoardIn : Ev.HoardOut, i, p.team, p.pos, from.x);
        }

        internal void StepHoard(float dt)
        {
            if (!hasSmith) return; int was = hoardDown; hoardDown = 0;
            for (int i = 0; i < SmithTune.Seat; i++)
            {
                hoardWait[i] = Math.Max(0, hoardWait[i] - dt); ref var p = ref players[i]; if (!p.used || !p.alive) { hoardStay[i] = 0; continue; }
                if ((p.prev & Btn.Down) != 0) hoardDown |= 1 << i; if (phase != Phase.Playing || !hoardOpen || (hoardDown & ~was & 1 << i) == 0 || hoardWait[i] > 0 || !p.grounded || p.Held || p.stun > 0 || p.Busy || p.slam != 0 || !AtDoor(map, p.pos)) continue;
                bool into = !p.InHoard; float dx = p.pos.x - HoardTune.Mid; HoardGo(i, into, dx);
                // Two people at one screen go together, or their picture would tear
                if (duo != null && duo.Has(i)) { int k = duo.Other(i); if (players[k].alive && players[k].InHoard != into) HoardGo(k, into, dx + (dx > 0 ? -1.1f : 1.1f)); }
            }
            if (!hoardOpen || phase != Phase.Playing) return;
            int in0 = 0, in1 = 0; for (int i = 0; i < SmithTune.Seat; i++) if (players[i].used && players[i].alive) { if (!players[i].InHoard) hoardStay[i] = 0; else if (players[i].team == 0) in0++; else in1++; }
            hoardHeld = in0 > 0 && in1 > 0; if (hoardHeld) return;
            if (in0 + in1 == 0) { hoardTime = Math.Max(0, hoardTime - dt * HoardTune.Ebb); if (hoardTime == 0) hoardTeam = -1; return; }
            int t = in0 > 0 ? 0 : 1; if (hoardTeam != t) { hoardTeam = (sbyte)t; hoardTime = 0; Emit(Ev.HoardLoot, -1, t, HoardDoor); }
            hoardTime += dt; int who = -1; for (int i = 0; i < SmithTune.Seat; i++) if (players[i].used && players[i].alive && players[i].InHoard) { hoardStay[i] += dt; if (who < 0 || hoardStay[i] > hoardStay[who]) who = i; }
            if (hoardTime >= HoardTune.Loot) HoardLooted(who, t);
        }

        /// <summary>The golden weapon for the one who was in there longest, full health and every skill for his whole team.</summary>
        void HoardLooted(int who, int team)
        {
            for (int i = 0; i < SmithTune.Seat; i++) { ref var p = ref players[i]; if (!p.used || !p.alive || p.team != team) continue; p.hp = Tune.MaxHp; p.cd1 = p.cd2 = p.cd3 = p.silence = 0; }
            players[who].weapon = (byte)(Weapons.Versions - 1); players[who].shots = HoardTune.Endless; Emit(Ev.HoardLooted, who, team, players[who].Center); HoardShuts(true, false);
        }
    }
}
