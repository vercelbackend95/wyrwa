using System;

namespace Wyrwa
{
    /// <summary>
    /// Water that behaves like water: small parcels that push each other apart, fall, run down slopes, fill craters, pour over edges and splash off walls.
    /// It reads the ground of the match as it is right now, so a fresh hole fills up at once.
    /// Only for the eyes: nothing in the rules knows about it, every machine runs its own, and two pictures may differ in a drop.
    /// (Method: double density relaxation, Clavet, Beaudoin and Poulin 2005.)
    /// </summary>
    public sealed class WaterSim
    {
        /// <summary>Most parcels at once, the distance they keep, and how far they feel each other. A square unit of water is about 31 of them.</summary>
        public const int Max = 2200; public const float Gap = .18f; const float Reach = .34f, Step = 1 / 120f;
        const float Fall = 30, Rest = 1.55f, Stiff = 420, Near = 900, Top = 34;
        const int GX = (int)(Terrain.Width / Reach) + 3, GY = (int)(Terrain.HeightU / Reach) + 3;

        /// <summary>How many parcels there may be at once: Max, or fewer on a phone.</summary>
        public int limit = Max;
        public int n; public readonly float[] x = new float[Max], y = new float[Max], vx = new float[Max], vy = new float[Max];
        /// <summary>foam: 0 clear .. 1 white. life: seconds until the ground has drunk it. crowd: how much water is around it, about 1.5 inside a body of water, 0 for a single drop.</summary>
        public readonly float[] foam = new float[Max], life = new float[Max], crowd = new float[Max];
        readonly float[] ox = new float[Max], oy = new float[Max]; readonly int[] next = new int[Max], cell = new int[Max], head = new int[GX * GY]; int spare; float owed; uint seed = 7;
        readonly int[] near = new int[96]; readonly float[] nq = new float[96], nx = new float[96], ny = new float[96];

        /// <summary>Somebody who stands or runs in the water. It parts around him and he drags it along.</summary>
        public struct Body { public float x, y, vx, vy; }
        public readonly Body[] bodies = new Body[Tune.MaxPlayers]; public int bodyCount;
        readonly Terrain t;

        public WaterSim(Terrain terrain) { t = terrain; for (int i = 0; i < head.Length; i++) head[i] = -1; }
        float Rnd() { seed = seed * 1664525u + 1013904223u; return (seed >> 8) * (1f / 16777216f); }

        public void Add(float px, float py, float u, float v, float white, float seconds)
        {
            int i; if (n < limit) i = n++; else { i = spare = (spare + 7) % limit; }          // full: the oldest places are used again, spread over the picture so that no hole shows
            x[i] = px; y[i] = py; vx[i] = u; vy[i] = v; foam[i] = white; life[i] = seconds; crowd[i] = 1;
        }
        void Remove(int i) { int l = --n; if (i == l) return; x[i] = x[l]; y[i] = y[l]; vx[i] = vx[l]; vy[i] = vy[l]; foam[i] = foam[l]; life[i] = life[l]; crowd[i] = crowd[l]; }

        /// <summary>The ground at a place, 128 and more is solid. The same reading as Terrain.Density, without its checks at the edge.</summary>
        float Den(float px, float py)
        {
            float gx = px * 4, gy = py * 4; if (gx < 0) gx = 0; else if (gx > Terrain.NX - 1.01f) gx = Terrain.NX - 1.01f; if (gy < 0) gy = 0; else if (gy > Terrain.NY - 1.01f) return 0;
            int ix = (int)gx, iy = (int)gy, k = iy * Terrain.NX + ix; float fx = gx - ix, fy = gy - iy; var d = t.dens; float a = d[k] + (d[k + 1] - d[k]) * fx, b = d[k + Terrain.NX] + (d[k + Terrain.NX + 1] - d[k + Terrain.NX]) * fx; return a + (b - a) * fy;
        }

        /// <summary>Moves the water on. Always in steps of the same length, so it behaves the same at 30 and at 120 pictures a second.</summary>
        public void Run(float dt)
        {
            if (n == 0) { owed = 0; return; } owed = Math.Min(owed + dt, Step * 5); while (owed >= Step) { owed -= Step; One(); }
        }

        void One()
        {
            const float dt = Step, R = Reach, IR = 1 / Reach;
            for (int i = n - 1; i >= 0; i--) { life[i] -= dt; if (life[i] <= 0 || y[i] < -1 || x[i] < -1 || x[i] > Terrain.Width + 1) Remove(i); }
            for (int i = 0; i < n; i++)
            {
                float u = vx[i], v = vy[i] - Fall * dt;
                for (int b = 0; b < bodyCount; b++)
                {   // water has room to pass in front of him and behind him, so he slows it down and parts it, but he is no wall
                    ref var q = ref bodies[b]; float dx = x[i] - q.x, dy = y[i] - q.y; if (dx > .62f || dx < -.62f || dy < -.1f || dy > 1.9f) continue; float k = 1 - Math.Abs(dx) / .62f;
                    u += ((q.vx - u) * 9 * k + (dx >= 0 ? 1 : -1) * k * (20 + Math.Abs(q.vx - u) * 5)) * dt; v += ((q.vy - v) * 2 + Math.Abs(q.vx - u) * 3.2f) * k * dt; if (Math.Abs(q.vx - u) > 4) foam[i] = Math.Min(1, foam[i] + 2.5f * k * dt);
                }
                float s = u * u + v * v; if (s > Top * Top) { s = Top / (float)Math.Sqrt(s); u *= s; v *= s; }
                float air = crowd[i] < .35f ? 1 - .9f * dt : 1; u *= air; v *= air; vx[i] = u; vy[i] = v; ox[i] = x[i]; oy[i] = y[i]; x[i] += u * dt; y[i] += v * dt;
            }
            for (int i = 0; i < n; i++) { int c = Cell(x[i], y[i]); cell[i] = c; next[i] = head[c]; head[c] = i; }

            // Pressure: whoever stands too close is pushed away, whoever flies past is held back a little
            for (int i = 0; i < n; i++)
            {
                float px = x[i], py = y[i], rho = 0, tight = 0; int m = 0, c0 = cell[i];
                for (int r = -1; r <= 1; r++) for (int c = -1; c <= 1; c++)
                    for (int j = head[c0 + r * GX + c]; j >= 0; j = next[j])
                    {
                        if (j == i) continue; float dx = x[j] - px, dy = y[j] - py, d2 = dx * dx + dy * dy; if (d2 >= R * R || m >= near.Length) continue; float d = (float)Math.Sqrt(d2), q = 1 - d * IR; rho += q * q; tight += q * q * q;
                        if (d < 1e-4f) { dx = Rnd() - .5f; dy = Rnd() - .5f; d = (float)Math.Sqrt(dx * dx + dy * dy) + 1e-4f; } near[m] = j; nq[m] = q; nx[m] = dx / d; ny[m] = dy / d; m++;
                    }
                crowd[i] += (rho - crowd[i]) * .3f; float p = Stiff * (rho - Rest), pn = Near * tight; if (p < -60) p = -60;          // a little pull keeps a stream together
                float ax = 0, ay = 0, ui = vx[i], vi = vy[i];
                for (int k = 0; k < m; k++)
                {
                    int j = near[k]; float q = nq[k], move = dt * dt * (p * q + pn * q * q) * .5f, shut = (ui - vx[j]) * nx[k] + (vi - vy[j]) * ny[k]; if (shut > 0) move += Math.Min(dt * q * (.9f * shut + .10f * shut * shut), shut * dt * .5f) * .5f;
                    float mx = nx[k] * move, my = ny[k] * move; x[j] += mx; y[j] += my; ax -= mx; ay -= my;
                }
                x[i] += ax; y[i] += ay;
            }
            for (int i = 0; i < n; i++) head[cell[i]] = -1;

            for (int i = 0; i < n; i++)
            {
                float dx = x[i] - ox[i], dy = y[i] - oy[i], l = dx * dx + dy * dy; const float Far = .24f; if (l > Far * Far) { l = Far / (float)Math.Sqrt(l); dx *= l; dy *= l; x[i] = ox[i] + dx; y[i] = oy[i] + dy; }
                float u = dx / dt, v = dy / dt; float den = Den(x[i], y[i]); foam[i] *= 1 - 1.5f * dt;
                if (den > 112)
                {   // the ground: out along its slope; hard blows throw spray back
                    float gx = Den(x[i] - .13f, y[i]) - Den(x[i] + .13f, y[i]), gy = Den(x[i], y[i] - .13f) - Den(x[i], y[i] + .13f), g = (float)Math.Sqrt(gx * gx + gy * gy);
                    if (g < 6) { x[i] = ox[i]; y[i] = oy[i] + (Den(ox[i], oy[i]) > 128 ? .03f : 0); u *= -.1f; v = 1; life[i] -= .12f; }          // buried, or the hole has been closed: soaks away
                    else
                    {
                        gx /= g; gy /= g; float deep = Math.Min((den - 112) * .26f / g, .22f); x[i] += gx * deep; y[i] += gy * deep; float into = u * gx + v * gy;
                        if (into < 0) { float back = into < -4 ? 1.22f + .22f * Rnd() : 1; u -= gx * into * back; v -= gy * into * back; if (into < -4) { float side = (Rnd() - .5f) * -into * .55f; u += -gy * side; v += gx * side; foam[i] = Math.Min(1, foam[i] - into * .035f); } }
                        float rub = 1 - (gy > .5f ? 1.5f : .5f) * dt; u *= rub; v *= rub;
                    }
                }
                vx[i] = u; vy[i] = v;
            }
        }
        static int Cell(float px, float py) { int cx = (int)(px / Reach) + 1, cy = (int)(py / Reach) + 1; cx = cx < 1 ? 1 : cx > GX - 2 ? GX - 2 : cx; cy = cy < 1 ? 1 : cy > GY - 2 ? GY - 2 : cy; return cy * GX + cx; }
    }
}
