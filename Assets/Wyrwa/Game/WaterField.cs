using System.Collections.Generic;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>
    /// Draws all free water of a match as one body. Everything wet is poured into one grid: the parcels of WaterSim, and the breakers and swells Aqua makes, which have a shape of their own as long as he drives them.
    /// When he lets go, the shape is handed over to the simulation where it stands, with the speed it had. The grid goes to Flood.shader as two small pictures, drawn on a few sheets one behind the other.
    /// </summary>
    public sealed class WaterField : MonoBehaviour
    {
        const int W = 288, H = 160, Tile = 8; float fine = .125f; bool phone;
        /// <summary>Behind the heroes, and one sheet in front of them, just behind the front edge of the ground (-.40), so that the ground covers whatever reaches into it. A low-lying film shows on all of them, a high wave is thin in front so that nobody disappears in it.</summary>
        static readonly float[] Depth = { 1.7f, .50f, -.36f };

        /// <summary>A wave that still has somebody driving it. at: the ground under its crest. rise: height 0..1. curl: 0 a hump, 1 the lip hangs all the way over. dir: where it rolls.</summary>
        public sealed class Wave
        {
            public int id; public bool swell, seen, on; public Vector2 at; public float dir, high, rise, curl, speed, age, trail; internal readonly float[] h = new float[Columns + 1], open = new float[Columns + 1];
            internal const int Columns = 64; public float Back => swell ? 1.9f : 1.75f; public float Front => 1.7f; internal float Unit => (Back + Front) * high / Columns;
        }
        public readonly List<Wave> waves = new List<Wave>(); public WaterSim sim; Terrain t;
        readonly float[] den = new float[W * H], foam = new float[W * H], hx = new float[W * H], hy = new float[W * H], hollow = new float[W * H], bulk = new float[W * H], sx = new float[W * H], sy = new float[W * H], sd = new float[W * H]; readonly Color32[] a = new Color32[W * H], b = new Color32[W * H]; Texture2D texA, texB; Mesh mesh; Material mat; float flow; bool shown;
        readonly List<Vector3> pos = new List<Vector3>(); readonly List<Vector4> uv = new List<Vector4>(); readonly List<int> tri = new List<int>(); readonly float[] top = new float[W * Floors], thin = new float[W * Floors], low = new float[W * Floors], flat = new float[W * Floors], even = new float[W * Floors], shore = new float[W * Floors]; readonly int[] floors = new int[W], west = new int[W * Floors], east = new int[W * Floors]; const int Floors = 4; readonly bool[] used = new bool[(W / Tile) * (H / Tile)];
        static readonly int AId = Shader.PropertyToID("_FloodA"), BId = Shader.PropertyToID("_FloodB"), FlowId = Shader.PropertyToID("_Flow"), CellId = Shader.PropertyToID("_CellSize"); static Shader look;
        /// <summary>Milliseconds of the last frame, for the self test. cost: what the picture has to wait for. work: what the other core does meanwhile.</summary>
        public float cost, work; readonly System.Diagnostics.Stopwatch clock = new System.Diagnostics.Stopwatch(), main = new System.Diagnostics.Stopwatch();

        public void Init(Terrain terrain)
        {
            t = terrain; sim = new WaterSim(t); phone = Phone.On; if (phone) { sim.limit = 800; fine = .16f; }          // a phone gets half the parcels, a coarser grid and one sheet less
            if (!look) look = Resources.Load<Shader>("Shaders/Flood"); mat = new Material(look) { name = "Flood", renderQueue = 2990 };
            texA = Make("FloodA"); texB = Make("FloodB"); mat.SetTexture(AId, texA); mat.SetTexture(BId, texB); mesh = new Mesh { name = "Flood", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; mesh.MarkDynamic();
            var r = gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        }
        static Texture2D Make(string n) => new Texture2D(W, H, TextureFormat.RGBA32, false, true) { name = n, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        void OnDestroy() { Settle(); if (mesh) Destroy(mesh); if (mat) Destroy(mat); if (texA) Destroy(texA); if (texB) Destroy(texB); }

        // ---------- what the skills ask for ----------

        /// <summary>The wave with this number, or a new one.</summary>
        public Wave Get(int id, bool swell)
        {
            Settle(); Wave free = null; foreach (var w in waves) { if (w.on && w.id == id && w.swell == swell) return w; if (!w.on) free = w; } if (free == null) { free = new Wave(); waves.Add(free); }
            free.id = id; free.swell = swell; free.on = true; free.age = free.trail = free.rise = free.curl = free.speed = 0; return free;
        }
        /// <summary>Water thrown from one place: count parcels, along dir with this speed, spread like a fan (0 a jet .. 1 all around).</summary>
        public void Throw(Vector2 at, Vector2 dir, float speed, float spread, int count, float white, float seconds, float size = .2f)
        {
            Settle(); for (int i = 0; i < count; i++) { var d = (dir + Random.insideUnitCircle * spread).normalized; var p = at + Random.insideUnitCircle * size; if (!t.Solid(p.x, p.y)) sim.Add(p.x, p.y, d.x * speed * Random.Range(.35f, 1), d.y * speed * Random.Range(.35f, 1), white, seconds * Random.Range(.6f, 1.3f)); }
        }

        /// <summary>One parcel.</summary>
        public void Add(float px, float py, float u, float v, float white, float seconds) { Settle(); sim.Add(px, py, u, v, white, seconds); }

        // ---------- the shape of a wave ----------

        /// <summary>Water of a driven wave at a place, measured in wave heights from the ground under the crest, forward to the right. Returns how deep the place lies inside (below 0: outside), and what the water does there, in the frame of the wave.</summary>
        static float Shape(bool swell, float curl, float x, float y, out float white, out float u, out float v, out float back)
        {
            // the hollow turns around c. The lip grows out of the crest, bends over it, and at the end closes on the foot of the wave
            float grown = Mathf.Clamp01(curl), shut = Mathf.Clamp01(curl - 1), cx = (swell ? -.30f : .40f) + shut * .10f, cy = (swell ? .74f : .55f) - shut * .10f, R = (swell ? .20f : .37f) * (1 - shut * .55f), wide = swell ? .10f : .16f, tail = swell ? 1.05f : .86f;
            float qx = (x - cx) * (swell ? .85f : .92f), qy = y - cy, r = Mathf.Sqrt(qx * qx + qy * qy) + 1e-4f, th = Mathf.Atan2(qy, qx); if (th < -1.9f) th += 6.28319f;
            float x0 = cx - .05f, peak = cy + R + wide, e = Mathf.Max(0, x0 - x) / tail, top = peak * Mathf.Exp(-Mathf.Pow(e, 1.5f)); float f = Mathf.Clamp01((x - cx) / (swell ? 1.5f : 1.35f)), floor = swell ? (cy - R + .02f) * Mathf.Pow(1 - f, 1.7f) - .03f : .15f * (1 - f * f) * (1 - f) + .035f * Mathf.Sin(x * 9) * f - .03f;
            float tip = Mathf.Lerp(1.45f, swell ? .30f : -.62f - shut * .7f, grown), k = Mathf.Clamp01((1.5708f - th) / Mathf.Max(.05f, 1.5708f - tip)), lipW = wide * Mathf.Pow(1 - k * .92f, .65f), lip = th <= 1.9f && th > tip ? lipW * .5f - Mathf.Abs(r - (R + lipW * .5f)) : -Mathf.Min(1, r);
            float behind = Mathf.Min(top - y, Mathf.Max(r - R, floor - y)), breaker = x < x0 ? behind : Mathf.Max(lip, floor - y);
            // before the lip is there: a smooth hump that grows steeper in front
            float g = Mathf.Max(0, x - x0) / .42f, hump = (x < x0 ? top : peak * Mathf.Exp(-g * g)) - y, m = Mathf.SmoothStep(0, 1, grown * 1.7f), body = Mathf.Lerp(hump, breaker, m);
            // around the hollow it turns: up the face, over the crest, down in front, and back along the ground
            float turn = Mathf.SmoothStep(1, 0, (r - R - wide * .6f) / (wide * 2)) * m; u = Mathf.Lerp(-.45f + .25f * y, qy / r, turn); v = Mathf.Lerp(.35f * y, -qx / r, turn);
            float crest = x < x0 ? top - y : lip > floor - y ? R + lipW - r : floor - y; white = Mathf.Max(Mathf.Clamp01(1 - crest * 6.5f) * (x < x0 ? Mathf.Clamp01(1.05f - e * .9f) : 1) * (.35f + .65f * grown), x >= x0 ? Mathf.Max(lip > -.03f ? Mathf.Clamp01(k * 1.7f - .45f) : 0, Mathf.Clamp01(1.05f - y * 4.2f) * Mathf.Clamp01(.35f + grown) * .9f) : Mathf.Clamp01(1 - y * 7) * .45f);
            float edge = R * Mathf.Lerp(.15f, Mathf.Max(.15f, Mathf.Cos(tip) * .95f), Mathf.Clamp01(y / Mathf.Max(.1f, cy + R * Mathf.Sin(tip)))); back = x > cx - R * 1.2f && r < R + .02f && y > floor ? Mathf.Clamp01((R - r) * 12 + .3f) * Mathf.Clamp01((edge - qx) / R * 2.2f + .5f) * m : 0; return body;
        }

        /// <summary>Follows the ground under a wave, so that it climbs steps, sinks into craters and ends at walls.</summary>
        void Lie(Wave w)
        {
            int n = Wave.Columns, mid = Mathf.RoundToInt(w.Back * w.high / w.Unit); float s = w.Unit; w.h[mid] = Ground(w.at.x, w.at.y, w.at.y, out w.open[mid]);
            for (int i = mid + 1; i <= n; i++) w.h[i] = Ground(w.at.x + w.dir * (i - mid) * s, w.h[i - 1], w.at.y, out w.open[i]); for (int i = mid - 1; i >= 0; i--) w.h[i] = Ground(w.at.x + w.dir * (i - mid) * s, w.h[i + 1], w.at.y, out w.open[i]);
            // over an edge the water shoots out and falls in a bow, it does not hang down the rock like a cloth
            float down = 1.15f * s; for (int i = 1; i <= n; i++) w.h[i] = Mathf.Max(w.h[i], w.h[i - 1] - down); for (int i = n - 1; i >= 0; i--) w.h[i] = Mathf.Max(w.h[i], w.h[i + 1] - down);
            for (int k = 0; k < 4; k++) { float q = w.h[0]; for (int i = 1; i < n; i++) { float c = w.h[i]; w.h[i] = (q + c * 2 + w.h[i + 1]) * .25f; q = c; } } 
            // behind a wall there is none of it
            for (int i = mid + 1; i <= n; i++) w.open[i] = Mathf.Min(w.open[i], w.open[i - 1]); for (int i = mid - 1; i >= 0; i--) w.open[i] = Mathf.Min(w.open[i], w.open[i + 1]);
        }
        float Ground(float x, float y, float home, out float clear)
        {
            clear = 1; if (t.Solid(x, y + .1f)) { for (float u = .2f; u < 1.3f; u += .12f) if (!t.Solid(x, y + u)) return Mathf.Min(y + u, home + 2.6f); clear = 0; return y; }
            for (float u = 0; u < 1.0f; u += .12f) if (t.Solid(x, y - u)) return y - u + .04f; return Mathf.Max(y - .5f, home - 3.2f);
        }
        /// <summary>Column of the wave at a world x: height of the ground there, and whether the wave reaches that far.</summary>
        static bool Column(Wave w, float x, out float along, out float ground)
        {
            along = (x - w.at.x) * w.dir; float g = (along + w.Back * w.high) / w.Unit; ground = 0; if (g < 0 || g >= Wave.Columns) return false; int i = (int)g; float f = g - i; if (Mathf.Min(w.open[i], w.open[i + 1]) < .5f) return false; ground = w.h[i] + (w.h[i + 1] - w.h[i]) * f; return true;
        }
        /// <summary>He lets go: from here on it is only water.</summary>
        void Release(Wave w)
        {
            w.on = false; float tall = w.high * w.rise; if (tall < .3f) return; float g = WaterSim.Gap; Lie(w);
            for (float x = -w.Back * w.high; x < w.Front * w.high; x += g)
            {
                float wx = w.at.x + w.dir * x; if (!Column(w, wx, out _, out float ground)) continue;
                for (float y = .04f; y < 1.2f * tall; y += g) { if (Shape(w.swell, w.curl, x / w.high, y / tall, out float white, out float u, out float v, out _) < .015f) continue; float wy = ground + y; if (t.Solid(wx, wy)) continue; float s = w.swell ? 5 : 8; sim.Add(wx + Random.Range(-.04f, .04f), wy + Random.Range(-.04f, .04f), w.dir * (w.speed * .85f + u * s), v * s * .8f, white * .8f, Random.Range(2.2f, 5.2f)); }
            }
        }
        /// <summary>A wave leaves water behind on the ground it has crossed. It runs on for a moment and then goes wherever the ground lets it.</summary>
        void Trail(Wave w, float dt)
        {
            w.trail += Mathf.Abs(w.speed) * dt * (w.swell ? .62f : .72f); float g = WaterSim.Gap;
            while (w.trail >= g)
            {
                w.trail -= g; float x = w.at.x - w.dir * (w.Back * w.high * (w.swell ? .55f : .42f) + w.trail); if (!Column(w, x, out _, out float ground)) continue;
                for (int i = 0; i < (w.swell ? 2 : 3); i++) { float y = ground + .10f + i * g * w.rise; if (!t.Solid(x, y)) sim.Add(x, y, w.dir * w.speed * Random.Range(.22f, .55f), Random.Range(0, 1.5f), Random.Range(.15f, .6f), Random.Range(1.6f, 4.2f)); }
            }
        }

        // ---------- every frame ----------

        // The water is moved and poured into the grid on another core, while the rest of the picture is being made; the result is shown one picture later.
        // Only the job touches the parcels and the grid while it runs: everybody else calls Settle first. It only reads the ground, and an explosion in the middle of that costs at most one odd drop.
        readonly System.Threading.ManualResetEventSlim done = new System.Threading.ManualResetEventSlim(true); static readonly System.Threading.WaitCallback Work = o => ((WaterField)o).Job(); System.Exception broken; float step, cellNow = .1f; Vector2 middle; bool ready; float held;
        #if UNITY_WEBGL && !UNITY_EDITOR
        const bool Alone = true;          // a browser has only one core for us
        #else
        const bool Alone = false;
        #endif

        void Job()
        {
            try { clock.Restart(); sim.Run(step); Fill(middle); clock.Stop(); work = (float)clock.Elapsed.TotalMilliseconds; } catch (System.Exception e) { broken = e; } finally { done.Set(); }
        }
        /// <summary>Waits until the job is through. Usually it has been for long.</summary>
        void Settle() { if (!done.IsSet) done.Wait(); }

        /// <summary>The first thing in a frame: shows what the job has made of the last one. Afterwards waves and parcels may be changed.</summary>
        public void Open()
        {
            main.Restart(); Settle(); if (broken != null) { Debug.LogException(broken); broken = null; ready = false; sim.n = 0; }
            if (ready)
            {
                ready = false; mesh.Clear(); shown = pos.Count > 0;
                if (shown) { texA.SetPixels32(a); texA.Apply(false); texB.SetPixels32(b); texB.Apply(false); mat.SetFloat(FlowId, flow); mat.SetFloat(CellId, cellNow); mesh.SetVertices(pos); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0, false); mesh.bounds = new Bounds(new Vector3(56, 32, 0), new Vector3(400, 300, 60)); }
            }
            else if (shown && held <= 0) { shown = false; mesh.Clear(); } main.Stop();
        }
        /// <summary>The last thing in a frame, when the skills have said what they want. focus: middle of the picture.</summary>
        public void Tick(float dt, Vector2 focus)
        {
            Settle(); main.Start(); flow += dt; bool any = false; foreach (var w in waves) { if (!w.on) continue; w.age += dt; if (!w.seen) { Release(w); continue; } Lie(w); Trail(w, dt); any = true; }
            if (phone && !any && sim.n > 0 && held <= 0 && dt > 0) held = dt;          // puddles and splashes move thirty times a second on a phone, driven waves sixty
            else if (any || sim.n > 0) { step = dt + held; held = 0; middle = focus; ready = true; done.Reset(); if (Alone || !System.Threading.ThreadPool.UnsafeQueueUserWorkItem(Work, this)) Job(); } else held = 0; main.Stop(); cost = (float)main.Elapsed.TotalMilliseconds; if (!ready) work = 0;
        }

        /// <summary>Height of the ground close to a place just above it.</summary>
        float Bed(float x, float y) { float low = y - .30f; for (int i = 0; i < 6; i++) { float m = (y + low) * .5f; if (t.Solid(x, m)) low = m; else y = m; } return y; }
        /// <summary>The skin of the water that lies on the ground, seen from above: one ribbon from the front edge of the ground to its back wall. under: the ground below high water, which is as blue as the water over it.</summary>
        void Film(int nx, float x0, float y0, float c, bool under)
        {
            const float Near = -.44f, Deep = 3.45f, Join = .42f;
            if (under)
            {   // once a frame: who is whose neighbour, how thick the water is, how steep its surface. Smoothed, because single parcels are lumpy
                for (int x = 0; x < nx; x++) for (int k = 0; k < floors[x]; k++) { int i = x * Floors + k; west[i] = x > 0 ? Beside(i, x - 1) : i; east[i] = x < nx - 1 ? Beside(i, x + 1) : i; }
                for (int x = 0; x < nx; x++) for (int k = 0; k < floors[x]; k++) { int i = x * Floors + k; if (thin[i] < 1) thin[i] *= Mathf.Clamp01((1.7f - Steep(low, i)) * 1.6f); }          // on a steep wall it runs down in drops, nothing lies there
                for (int pass = 0; pass < 14; pass++) Smooth(thin); for (int x = 0; x < nx; x++) for (int k = 0; k < floors[x]; k++) { int i = x * Floors + k; top[i] = low[i] + thin[i]; } for (int pass = 0; pass < 6; pass++) Smooth(top);
                for (int x = 0; x < nx; x++) for (int k = 0; k < floors[x]; k++) { int i = x * Floors + k; even[i] = Mathf.Clamp01((1.5f - Steep(top, i)) * 1.6f); } for (int pass = 0; pass < 6; pass++) Smooth(even);
                // where the water ends in the open, its skin runs out softly; at a wall it goes right up to it
                for (int x = 0; x < nx; x++) for (int k = 0; k < floors[x]; k++) { int i = x * Floors + k; shore[i] = west[i] != i ? shore[west[i]] + 1 : Rock(x - 1, i) ? 9 : 0; }
                for (int x = nx - 1; x >= 0; x--) for (int k = 0; k < floors[x]; k++) { int i = x * Floors + k; float o = east[i] != i ? shore[east[i]] + 1 : Rock(x + 1, i) ? 9 : 0; shore[i] = Mathf.Min(shore[i], o); }
                for (int x = 0; x < nx; x++) for (int k = 0; k < floors[x]; k++) { int i = x * Floors + k; even[i] = Mathf.Clamp01(even[i] * 1.8f - .8f) * Mathf.Clamp01(shore[i] / 6); }
            }
            for (int x = 0; x < nx - 1; x++) for (int k = 0; k < floors[x]; k++)
            {
                int i = x * Floors + k, r = east[i]; if (r == i || (thin[i] < .012f && thin[r] < .012f) || (under && thin[i] < .55f && thin[r] < .55f)) continue; int n = pos.Count;
                for (int e = 0; e < 2; e++) { int q = e == 0 ? i : r; float y = under ? low[q] + .05f : Mathf.Max(low[q] + .035f, top[q]), wx = x0 + (x + e) * c; var u = new Vector4((x + e + .5f) / W, ((low[q] + Mathf.Max(.10f, thin[q] - .06f) - y0) / c + .5f) / H, -1 - thin[q], under ? even[q] * .4f : 1 + even[q]); pos.Add(new Vector3(wx, y, Near)); uv.Add(u); pos.Add(new Vector3(wx, y, Deep)); uv.Add(u); }
                tri.Add(n); tri.Add(n + 1); tri.Add(n + 2); tri.Add(n + 2); tri.Add(n + 1); tri.Add(n + 3);
            }
            bool Rock(int x, int i) => t.Solid(x0 + x * c, low[i] + .25f) || t.Solid(x0 + x * c, low[i] + .6f);
            int Beside(int i, int x) { int o = i; float best = Join; for (int k = 0; k < floors[x]; k++) { float d = Mathf.Abs(low[x * Floors + k] - low[i]); if (d < best) { best = d; o = x * Floors + k; } } return o; }
            float Steep(float[] h, int i) { int l = i, r = i; for (int k = 0; k < 3; k++) { l = west[l]; r = east[r]; } int far = r / Floors - l / Floors; return far < 3 ? 9 : Mathf.Abs(h[r] - h[l]) / (far * c); }
            void Smooth(float[] h) { for (int x = 0; x < nx; x++) for (int k = 0; k < floors[x]; k++) { int i = x * Floors + k; flat[i] = (h[west[i]] + h[i] * 2 + h[east[i]]) * .25f; } for (int x = 0; x < nx; x++) for (int k = 0; k < floors[x]; k++) { int i = x * Floors + k; h[i] = flat[i]; } }
        }

        /// <summary>Evens out the current, and lets it reach a little beyond the edge of the water. The pattern on the water is carried by it: where it jumps from one cell to the next the pattern is torn into stripes.</summary>
        void Calm(int nx, int ny)
        {
            for (int y = 0; y < ny; y++)
            {
                int k = y * W; System.Array.Clear(sx, k, W); System.Array.Clear(sy, k, W); System.Array.Clear(sd, k, W);
                for (int x = 2; x < nx - 2; x++) { int i = k + x; float d = den[i]; if (d <= 0) continue; d += .02f; float u = hx[i] * d, v = hy[i] * d; sx[i - 2] += u; sx[i - 1] += u * 2; sx[i] += u * 3; sx[i + 1] += u * 2; sx[i + 2] += u; sy[i - 2] += v; sy[i - 1] += v * 2; sy[i] += v * 3; sy[i + 1] += v * 2; sy[i + 2] += v; sd[i - 2] += d; sd[i - 1] += d * 2; sd[i] += d * 3; sd[i + 1] += d * 2; sd[i + 2] += d; }
            }
            for (int y = 2; y < ny - 2; y++) for (int x = 0, i = y * W; x < nx; x++, i++)
            {
                float d = sd[i - 2 * W] + sd[i + 2 * W] + (sd[i - W] + sd[i + W]) * 2 + sd[i] * 3; if (d <= 0) continue; d = 1 / d;
                hx[i] = (sx[i - 2 * W] + sx[i + 2 * W] + (sx[i - W] + sx[i + W]) * 2 + sx[i] * 3) * d; hy[i] = (sy[i - 2 * W] + sy[i + 2 * W] + (sy[i - W] + sy[i + W]) * 2 + sy[i] * 3) * d;
            }
        }

        void Fill(Vector2 focus)
        {
            pos.Clear(); uv.Clear(); tri.Clear();
            // Where there is water, as far as the picture shows it. The grid sticks to the map, so nothing swims when the camera moves
            float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f; for (int i = 0; i < sim.n; i++) { float px = sim.x[i], py = sim.y[i]; if (Mathf.Abs(px - focus.x) > 34 || Mathf.Abs(py - focus.y) > 20) continue; x0 = Mathf.Min(x0, px); x1 = Mathf.Max(x1, px); y0 = Mathf.Min(y0, py); y1 = Mathf.Max(y1, py); }
            foreach (var w in waves) if (w.on) { float f = (w.dir > 0 ? w.Front : w.Back) * w.high, r = (w.dir > 0 ? w.Back : w.Front) * w.high; x0 = Mathf.Min(x0, w.at.x - r); x1 = Mathf.Max(x1, w.at.x + f); y0 = Mathf.Min(y0, w.at.y - 2.5f); y1 = Mathf.Max(y1, w.at.y + w.high * 1.3f + 1); }
            if (x1 < x0) return; x0 -= .6f; x1 += .6f; y0 -= .6f; y1 += .6f; float c = fine; while ((x1 - x0) / c > W - 10 || (y1 - y0) / c > H - 10) { c *= 1.25f; if (c > .3f) break; }
            float half = (W - 10) * c * .5f, tall = (H - 10) * c * .5f; if (x1 - x0 > half * 2) { x0 = Mathf.Max(x0, focus.x - half); x1 = x0 + half * 2; } if (y1 - y0 > tall * 2) { y0 = Mathf.Max(y0, focus.y - tall); y1 = y0 + tall * 2; } float snap = c * Tile; x0 = Mathf.Floor(x0 / snap) * snap; y0 = Mathf.Floor(y0 / snap) * snap;
            int nx = Mathf.Min(W, (int)((x1 - x0) / c) + 2), ny = Mathf.Min(H, (int)((y1 - y0) / c) + 2); float ic = 1 / c;
            for (int y = 0; y < H; y++) { int k = y * W; System.Array.Clear(den, k, W); System.Array.Clear(foam, k, W); System.Array.Clear(hx, k, W); System.Array.Clear(hy, k, W); System.Array.Clear(hollow, k, W); System.Array.Clear(bulk, k, W); }

            // the parcels: soft round blots, drawn out along their way when they are fast
            for (int i = 0; i < sim.n; i++)
            {
                float px = sim.x[i], py = sim.y[i], u = sim.vx[i], v = sim.vy[i], together = Mathf.Clamp01((sim.crowd[i] - .05f) * 2.2f), strength = Mathf.Min(1, sim.life[i] * 1.4f) * Mathf.Lerp(.72f, .66f, together), R = Mathf.Lerp(.16f, .36f, together), R2 = 1 / (R * R), white = sim.foam[i] * (.25f + .75f * together); int smear = u * u + v * v > 90 ? 2 : 1; if (smear == 2) strength *= .68f;
                for (int s = 0; s < smear; s++, px -= u * .011f, py -= v * .011f)
                {
                    int xa = (int)((px - R - x0) * ic) + 1, xb = (int)((px + R - x0) * ic), ya = (int)((py - R - y0) * ic) + 1, yb = (int)((py + R - y0) * ic); if (xa < 1 || ya < 1 || xb >= nx - 1 || yb >= ny - 1) continue;
                    for (int y = ya; y <= yb; y++) { float dy = y0 + y * c - py; int k = y * W; for (int x = xa; x <= xb; x++) { float dx = x0 + x * c - px, q = 1 - (dx * dx + dy * dy) * R2; if (q <= 0) continue; q *= q * strength; den[k + x] += q; foam[k + x] += q * white; hx[k + x] += q * u; hy[k + x] += q * v; bulk[k + x] += q * together; } }
                }
            }
            for (int y = 0; y < ny; y++) { int k = y * W; for (int x = 0; x < nx; x++) { float d = den[k + x]; if (d <= 0) continue; d = 1 / d; foam[k + x] *= d; hx[k + x] *= d; hy[k + x] *= d; bulk[k + x] *= d; } }

            // the waves he drives
            foreach (var w in waves)
            {
                if (!w.on) continue; float wide = w.high, ahead = w.dir * w.speed * step; int xa = Mathf.Clamp((int)((w.at.x - (w.dir > 0 ? w.Back : w.Front) * wide - x0) * ic), 1, nx - 2), xb = Mathf.Clamp((int)((w.at.x + (w.dir > 0 ? w.Front : w.Back) * wide - x0) * ic) + 1, 1, nx - 2); float s = w.swell ? 4 : 5, ir = 1 / Mathf.Max(.05f, w.high * w.rise), ends = 1 / w.high;
                for (int x = xa; x <= xb; x++)
                {
                    float wx = x0 + x * c; if (!Column(w, wx - ahead, out float along, out float ground)) continue; float lx = along * ends, fade = Mathf.Clamp01((lx + w.Back) * 3) * Mathf.Clamp01((w.Front - lx) * 5); int ya = Mathf.Clamp((int)((ground - .4f - y0) * ic), 1, ny - 2), yb = Mathf.Clamp((int)((ground + 1.25f * w.high * w.rise - y0) * ic) + 1, 1, ny - 2);
                    for (int y = ya; y <= yb; y++)
                    {
                        float ly = (y0 + y * c - ground) * ir, d = Shape(w.swell, w.curl, lx, ly, out float white, out float u, out float v, out float back) * w.high * w.rise; int k = y * W + x; d = Mathf.Clamp01(d * 3.2f + .42f) * 1.15f * fade; if (back > 0) hollow[k] = Mathf.Max(hollow[k], back * fade); if (d <= 0) continue;
                        float o = den[k], mix = d / (d + o * .6f + 1e-4f); den[k] = Mathf.Max(o, d) + Mathf.Min(o, d) * .35f; foam[k] = Mathf.Lerp(foam[k], white, .7f + .3f * mix); hx[k] = Mathf.Lerp(hx[k], w.dir * (w.speed * .8f + u * s), mix); hy[k] = Mathf.Lerp(hy[k], v * s, mix); bulk[k] = Mathf.Lerp(bulk[k], 1, mix);
                    }
                }
            }

            Calm(nx, ny);

            // Down every column: how much water is above a place, and how far below it the ground is
            System.Array.Clear(used, 0, used.Length); var ground0 = t.dens; float full = 255 / 2.55f, fast = 127f / 28;
            for (int x = 0; x < nx; x++)
            {
                float above = 0, wx = x0 + x * c; int sunk = 0, gx = Mathf.Clamp((int)(wx * 4 + .5f), 0, Terrain.NX - 1);
                for (int y = ny - 1; y >= 0; y--) { int k = y * W + x; float d = den[k]; int gy = Mathf.Clamp((int)((y0 + y * c) * 4 + .5f), 0, Terrain.NY - 1);
                    // water reaches a little into the ground it lies on, so that there is never a gap between the two
                    if (ground0[gy * Terrain.NX + gx] < 128) sunk = 0; else if (y < ny - 1 && sunk < 5) { sunk++; int o = k + W; if (den[o] > d) { d = den[k] = den[o]; foam[k] = foam[o]; hx[k] = hx[o]; hy[k] = hy[o]; bulk[k] = bulk[o]; } }
                    above = d > .40f ? Mathf.Min(2.5f, above + c) : Mathf.Max(0, above - c * 3); hy[k] = Mathf.Clamp(hy[k], -28, 28); b[k].r = (byte)(above * full); }
                float clear = 0, bed = 0, lid = 0; bool rock = true, open = false; int m = 0;
                for (int y = 0; y < ny; y++)
                {
                    int k = y * W + x; float d = den[k]; int gy = Mathf.Clamp((int)((y0 + y * c) * 4 + .5f), 0, Terrain.NY - 1); bool solid = ground0[gy * Terrain.NX + gx] >= 128;
                    // the ground it lies on, and how high it stands there
                    if (solid) { if (open) Lay(); rock = true; }
                    else { float wy = y0 + y * c; if (rock && m < Floors && y > 0) { open = true; bed = lid = Bed(wx, wy); } rock = false; if (open) { if (d > .40f) lid = Mathf.Max(lid, wy + (y < ny - 1 && den[k + W] < .40f ? c * (d - .40f) / (d - den[k + W] + 1e-4f) : 0)); else if (wy - lid > .22f) Lay(); } }
                    clear = solid ? 0 : Mathf.Min(2.5f, clear + c); b[k].g = (byte)(clear * full); b[k].b = (byte)(hollow[k] * 255); b[k].a = (byte)(Mathf.Clamp01(bulk[k]) * 255);
                    a[k].r = (byte)Mathf.Min(255, d * 127); a[k].g = (byte)(Mathf.Clamp01(foam[k]) * 255); a[k].b = (byte)(127.5f + Mathf.Clamp(hx[k], -28, 28) * fast); a[k].a = (byte)(127.5f + hy[k] * fast);
                    if (d > .08f || hollow[k] > .02f) used[Mathf.Min(y / Tile, H / Tile - 1) * (W / Tile) + x / Tile] = true;
                }
                if (open) Lay(); floors[x] = m; void Lay() { open = false; int i = x * Floors + m++; low[i] = bed; top[i] = lid; thin[i] = Mathf.Min(6, lid - bed); }
            }
            for (int y = 0; y < H; y++) { int k = y * W; for (int x = y < ny ? nx : 0; x < W; x++) { a[k + x] = new Color32(0, 0, 127, 127); b[k + x] = default; } }
            int tw = W / Tile, th = H / Tile; float size = Tile * c;
            for (int l = 0; l < Depth.Length; l++)
            {
                if (l == 0) Film(nx, x0, y0, c, true); else if (l == Depth.Length - 1) Film(nx, x0, y0, c, false);
                if (phone && l == 0) continue; for (int ty = 0; ty < th; ty++) for (int tx = 0; tx < tw; tx++)
            {
                if (!(On(tx, ty) || On(tx - 1, ty) || On(tx + 1, ty) || On(tx, ty - 1) || On(tx, ty + 1))) continue; int i = pos.Count; float px = x0 + tx * size, py = y0 + ty * size, q = l / (Depth.Length - 1f);
                for (int e = 0; e < 4; e++) { float ex = e & 1, ey = e >> 1; pos.Add(new Vector3(px + ex * size, py + ey * size, Depth[l])); uv.Add(new Vector4(((tx + ex) * Tile + .5f) / W, ((ty + ey) * Tile + .5f) / H, q, 1)); } tri.Add(i); tri.Add(i + 2); tri.Add(i + 1); tri.Add(i + 1); tri.Add(i + 2); tri.Add(i + 3);
                }
            }
            bool On(int tx, int ty) => tx >= 0 && ty >= 0 && tx < tw && ty < th && used[ty * tw + tx];
            cellNow = c;
        }
    }
}
