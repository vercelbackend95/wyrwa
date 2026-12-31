using System;

namespace Wyrwa
{
    /// <summary>
    /// Two people at one screen, with one picture for both. This is the rule that keeps them in it: they may be Wide x High apart,
    /// which is about half of the map each way. Whoever runs further than that has Grace seconds to come back, then the pit
    /// swallows him and he climbs out near the other one. Nobody is ever stopped by an invisible wall.
    /// </summary>
    public sealed class Duo
    {
        public const float Wide = 48f, High = 24f, Grace = 2f;
        /// <summary>Seconds without harm after climbing out, so that nobody lands straight in an explosion.</summary>
        public const float Shield = 0.6f;
        public readonly int a, b;
        /// <summary>Who is outside the picture, -1 when both are in it, and for how long already.</summary>
        public int leaver = -1; public float strain;
        /// <summary>How often each of them was brought back. For tests and tuning.</summary>
        public int hops;
        float awayA, awayB;

        public Duo(int a, int b) { this.a = a; this.b = b; }
        public bool Has(int i) => i == a || i == b;
        public int Other(int i) => i == a ? b : a;
        public static bool Far(V2 p, V2 q) => Math.Abs(p.x - q.x) > Wide || Math.Abs(p.y - q.y) > High;

        public void Step(World w, float dt)
        {
            ref var p = ref w.players[a]; ref var q = ref w.players[b];
            if (!p.alive || !q.alive) { strain = 0; leaver = -1; awayA = awayB = 0; return; }
            // Who is running off: the one who moved away more in about the last second and a half
            var n = new V2((q.pos.x - p.pos.x) / (Wide * Wide), (q.pos.y - p.pos.y) / (High * High)).Norm; float fade = (float)Math.Exp(-dt / 1.5f);
            awayA = awayA * fade - V2.Dot(p.vel, n) * dt; awayB = awayB * fade + V2.Dot(q.vel, n) * dt;
            if (!Far(p.pos, q.pos)) { strain = Math.Max(0, strain - dt * 2); leaver = -1; return; }
            // Changes its mind only when it is clear, so the picture does not jump from one to the other
            if (leaver < 0) leaver = awayB > awayA ? b : a; else if ((leaver == a ? awayB - awayA : awayA - awayB) > 4) leaver = Other(leaver);
            if (p.flag != q.flag) leaver = p.flag ? b : a;      // whoever has a flag stays, the other one comes to him
            strain += dt; if (strain < Grace) return;
            w.Bring(leaver, Other(leaver)); hops++; strain = 0; leaver = -1; awayA = awayB = 0;
        }
    }

    /// <summary>The one picture two people share: moves and widens so that both are in it, and comes closer when they meet.</summary>
    public sealed class DuoCamera
    {
        /// <summary>Half of the picture's height, in map units: the closest view, and room kept around a hero.</summary>
        public const float Near = 9.6f, RoomX = 4f, RoomY = 3.6f;
        public V2 at; public float half = Near; bool started; V2 lastA, lastB;

        /// <summary>Half of the height that shows two heroes this far apart.</summary>
        public static float Need(V2 d, float aspect) => Math.Max(Near, Math.Max(Math.Abs(d.y) * 0.5f + RoomY, (Math.Abs(d.x) * 0.5f + RoomX) / aspect));

        public void Step(PlayerState[] players, Duo duo, float aspect, float dt)
        {
            ref var p = ref players[duo.a]; ref var q = ref players[duo.b]; V2 u = p.pos, v = q.pos;
            // A dead hero stays in the picture where he fell until he is back, unless the other one walks away from there
            if (p.alive) lastA = u; else u = lastA; if (q.alive) lastB = v; else v = lastB;
            if (!p.alive && q.alive) u = v; else if (!q.alive && p.alive) v = u;
            // In the vault the picture shows all of it and stands still. In and out it jumps with them
            if (HoardTune.Inside(u) || HoardTune.Inside(v)) { at = HoardTune.Eye; half = HoardTune.Half(aspect); started = false; return; }
            // Whoever ran too far is let out of the picture, the other one never is
            var d = v - u; var h = new V2(M.Clamp(d.x, -Duo.Wide, Duo.Wide), M.Clamp(d.y, -Duo.High, Duo.High)); if (duo.leaver == duo.a) u = v - h; else v = u + h; d = h;
            float want = Need(d, aspect); var mid = (u + v) * 0.5f + new V2(0, 1.2f);
            if (p.alive && q.alive) mid = mid + (V2.FromAngle(p.aim) + V2.FromAngle(q.aim)) * 0.8f; else mid = mid + V2.FromAngle(p.alive ? p.aim : q.aim) * 1.6f;
            float hw = want * aspect; mid.x = hw * 2 > Terrain.Width - 2 ? Terrain.Width / 2 : M.Clamp(mid.x, hw + 0.4f, Terrain.Width - hw - 0.4f); mid.y = M.Clamp(mid.y, want + 0.3f, 68 - want * 0.5f);
            if (!started) { started = true; at = mid; half = want; return; }
            // Opens quickly, closes slowly: a picture that keeps pumping makes people sick. In a hurry when somebody has just come in outside of it
            float rush = duo.leaver < 0 && !(Shows(u, aspect) && Shows(v, aspect)) ? 2 : 1;
            half += (want - half) * (1 - (float)Math.Exp(-dt * (want > half ? 9f * rush : 1.1f))); at = V2.Lerp(at, mid, 1 - (float)Math.Exp(-dt * 7f * rush));
        }
        /// <summary>True when a hero's body is inside the picture.</summary>
        public bool Shows(V2 feet, float aspect) => Math.Abs(feet.x - at.x) < half * aspect && Math.Abs(feet.y + 0.85f - at.y) < half;
    }
}
