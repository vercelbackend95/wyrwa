using System;
using System.IO;
using Wyrwa;

static partial class Program
{
    static void Hero_spindle()
    {
        Console.WriteLine("Spindle's skills");
        const float Floor = 20.2f; int Count(World w, Ev t) { int n = 0; foreach (var e in w.events) if (e.type == t) n++; return n; }
        // A large empty room with a floor. 0 is Spindle, 1 an opponent, 2 his mate, 3 the second opponent; nobody is a bot
        World Room(float foe = 60, Mat floor = Mat.Dirt)
        {
            var w = new World(new[] { new PlayerSetup { hero = Spindle.Number, name = "S" }, new PlayerSetup { team = 1, name = "a" }, new PlayerSetup { hero = Spindle.Number, name = "m" }, new PlayerSetup { team = 1, name = "b" } }, 5);
            w.timer = 0.01f; w.Step(); w.timer = 0.01f; w.Step(); w.crates.Clear(); for (int k = 0; k < w.terrain.dens.Length; k++) { w.terrain.dens[k] = (byte)(k / Terrain.NX < 80 ? 255 : 0); w.terrain.mat[k] = (byte)floor; }
            for (int i = 0; i < 4; i++) { w.players[i].shield = 0; w.players[i].vel = default; w.players[i].pos = new V2(100 + i, Floor); } w.players[0].pos = new V2(40, Floor); w.players[1].pos = new V2(foe, Floor); w.players[3].pos = new V2(5, Floor); Go(w, 30); return w;
        }
        void Go(World w, int ticks, Action each = null) { for (int i = 0; i < ticks; i++) { w.Step(); each?.Invoke(); } }
        void Press(World w, Btn b, float aim = 0) { w.inputs[0] = new PlayerInput { buttons = b, aim = aim }; w.Step(); w.inputs[0].buttons = 0; }
        void Walk(World w, int i, sbyte dir) => w.inputs[i] = new PlayerInput { move = dir };

        // ---- fist: punch, turn of the arm, strong blow
        (System.Collections.Generic.List<(int t, int blow)> began, System.Collections.Generic.List<(int t, int blow, int who)> hits, int booms) Fight(World w, int ticks, Func<int, bool> fire, float aim = 0, Action each = null)
        {
            var a = new System.Collections.Generic.List<(int, int)>(); var h = new System.Collections.Generic.List<(int, int, int)>(); int b = 0;
            for (int k = 0; k < ticks; k++) { w.inputs[0] = new PlayerInput { aim = aim, buttons = fire(k) ? Btn.Fire : 0 }; w.Step(); each?.Invoke(); foreach (var e in w.events) { if (e.type == Ev.Punch) a.Add((k, e.kind & 15)); if (e.type == Ev.PunchHit) h.Add((k, e.kind, e.a)); if (e.type == Ev.PunchBoom) b++; } } w.inputs[0].buttons = 0; return (a, h, b);
        }
        string Row(System.Collections.Generic.List<(int t, int blow)> a) => string.Join("", a.ConvertAll(q => q.blow.ToString())); bool Hold(int k) => true; bool Taps(int k) => k % 8 < 3;
        var g = Room(80); var f = Fight(g, 180, Hold); Check(Row(f.began).StartsWith("123123") && g.rockets.Count == 0 && f.booms == 0, "held down: punch, turn, strong blow, and again; no rockets");
        g = Room(80); f = Fight(g, 80, Taps); Check(Row(f.began).StartsWith("123"), "quick taps give the same series"); g = Room(80); f = Fight(g, 14, k => k == 0 || k == 8); Go(g, 1); g.inputs[0] = default; int late2 = 0; Go(g, 30, () => late2 += Count(g, Ev.Punch)); Check(Row(f.began) == "1" && late2 == 1, "a tap that comes too early is remembered");
        g = Room(80); f = Fight(g, 200, k => k == 0 || k == 100); Check(Row(f.began) == "11", "after a break the series starts again"); g = Room(80); f = Fight(g, 1, Hold); Go(g, 30); f = Fight(g, 1, Hold); Check(Row(f.began) == "2", "but a calm second press still goes on with it");
        g = Room(42); g.players[1].hp = 1000; float[] took = new float[4]; float hp1 = 1000; int left = 1000; f = Fight(g, 80, Hold, 0, () => { g.players[1].pos = new V2(g.players[0].pos.x + 1.8f, Floor); g.players[1].vel = default; foreach (var e in g.events) { if (e.type == Ev.PunchHit) left = e.kind; if (e.type == Ev.Hurt && e.a == 1) took[left] += e.value; } });
        Check(Math.Abs(took[1] - 20) < .1f && Math.Abs(took[2] - 24) < .1f && took[3] > 38 && took[3] <= 45.1f, $"the three blows take {took[1]:0}, {took[2]:0} and {took[3]:0}"); Check(f.booms == 1 && g.players[0].hp == 100, "the last one with a bang that does not hurt himself");
        Console.WriteLine($"  DATA one series: begins at {string.Join(", ", f.began.ConvertAll(q => (q.t / 60f).ToString("0.00")))} s, hits at {string.Join(", ", f.hits.ConvertAll(q => (q.t / 60f).ToString("0.00")))} s");
        g = Room(42); int need = 0; f = Fight(g, 150, k => { if (g.players[1].alive) { need = k; g.players[1].pos = g.players[0].pos + new V2(1.8f, 0); } return g.players[1].alive; }); Check(!g.players[1].alive && need < 110, $"a full opponent falls after {need / 60f:0.00} s of blows");
        g = Room(38.2f); f = Fight(g, 40, Hold, 0); Check(f.hits.Exists(q => q.blow == 2 && q.who == 1) && !f.hits.Exists(q => q.blow == 1), "the turn of the arm also hits somebody behind him, the punch does not"); g = Room(44.6f); f = Fight(g, 6, Hold); Check(f.hits.Count == 0, "out of reach");
        g = Room(80); g.players[2].pos = new V2(41.5f, Floor); f = Fight(g, 80, Hold); Check(f.hits.Count == 0 && f.booms == 0 && g.players[2].hp == 100, "team mates are left alone");
        g = Room(41.9f); for (int k = 0; k < g.terrain.dens.Length; k++) { int kx = k % Terrain.NX, ky = k / Terrain.NX; if (kx >= 163 && kx < 165 && ky >= 80 && ky < 110) { g.terrain.dens[k] = 255; g.terrain.mat[k] = (byte)Mat.Metal; } } g.players[1].pos = new V2(42.4f, Floor); f = Fight(g, 34, Hold); Check(f.hits.Count == 0 && g.players[1].hp == 100, "not through a metal wall");
        g = Room(80); int g0 = Ground(g); float y0 = g.players[0].pos.y; f = Fight(g, 240, Hold, -1.57f); Check(g.players[0].pos.y < y0 - 3 && g.players[0].hp == 100, $"digs {y0 - g.players[0].pos.y:0.0} down in four seconds, {g0 - Ground(g)} square units"); g = Room(80); g0 = Ground(g); Fight(g, 120, Hold, 0); Check(Ground(g) == g0, "blows in the air leave the ground alone");
        for (int k = 0; k < g.terrain.dens.Length; k++) if (k % Terrain.NX > 200 && k / Terrain.NX < 140) { g.terrain.dens[k] = 255; g.terrain.mat[k] = (byte)Mat.Rock; } g.players[0].pos = new V2(48.5f, Floor); float x1 = 0; for (int k = 0; k < 360; k++) { g.inputs[0] = new PlayerInput { move = 100, buttons = Btn.Fire }; g.Step(); x1 = g.players[0].pos.x; } Check(x1 > 54, $"walks and strikes his way {x1 - 49.5f:0.0} into rock in six seconds"); g.inputs[0] = default;
        g = Room(80); float high = 0; Fight(g, 400, Hold, 1.57f, () => high = Math.Max(high, g.players[0].pos.y)); Check(high < Floor + 4, $"nobody flies by punching the sky: {high - Floor:0.0}");
        g = Room(80); g.players[0].weapon = 3; g.players[0].shots = 3; f = Fight(g, 70, Hold); Check(g.players[0].weapon == 0 && Row(f.began).StartsWith("123"), "a legendary fist has limited blows"); Check(Heroes.All[Spindle.Number].weapons.Length == 4 && Heroes.All[Spindle.Number].weaponIcon != null, "four versions with their own picture");
        g = Room(42); f = Fight(g, 2, Hold); g.Hold(0, 1, 1); f = Fight(g, 30, Hold); Check(f.hits.Count == 0 && f.began.Count == 0, "whoever is held cannot strike, and the blow under way is off"); g = Room(70); Press(g, Btn.Skill3); g.players[3].pos = new V2(60, Floor); g.players[1].hero = Spindle.Number; Go(g, 1); g.spiders[0].it.pos = g.players[3].Center + new V2(-1.5f, 0); g.players[3].hero = Spindle.Number; g.players[3].shield = 1; g.inputs[3] = new PlayerInput { buttons = Btn.Fire, aim = 3.14f }; Go(g, 8); Check(g.spiders.Count == 0, "a punch breaks an enemy spider"); g.inputs[3] = default;

        // ---- mine
        g = Room(); Press(g, Btn.Skill1); Check(g.mines.Count == 1 && Count(g, Ev.MinePut) == 1 && g.players[0].cd1 > 3.9f, "a mine lies where he stands and the skill cools down");
        Go(g, 60); Check(g.mines.Count == 1 && !g.mines[0].Lit, "it does not go off under himself"); g.players[2].pos = g.players[0].pos; Go(g, 30); Check(!g.mines[0].Lit, "nor under a team mate"); g.players[2].pos = new V2(102, Floor); g.players[0].pos = new V2(30, Floor);
        byte[] Snap(int own) { var ms = new MemoryStream(); var b = new BinaryWriter(ms); Snapshot.Write(b, g, own); b.Flush(); return ms.ToArray(); } Snapshot Read(int own) => Snapshot.Read(new BinaryReader(new MemoryStream(Snap(own))));
        Check(Read(0).mines.Count == 1 && Read(2).mines.Count == 1 && Read(1).mines.Count == 0, "his team is told about the mine, opponents are not");
        g.players[1].pos = new V2(44, Floor); Walk(g, 1, -60); int lit = -1, bang = -1; Go(g, 120, () => { if (Count(g, Ev.MineLit) > 0) { lit = (int)g.tick; Check(Read(1).mines.Count == 1, "now the opponent sees it too"); } if (Count(g, Ev.Boom) > 0) bang = (int)g.tick; });
        Check(lit > 0 && bang - lit >= 28 && bang - lit <= 32, $"touched, it comes up and goes off {(bang - lit) / 60f:0.00} s later"); Check(g.mines.Count == 0 && g.players[1].hp > 50 && g.players[1].hp < 100, $"somebody who walks on loses {100 - g.players[1].hp:0}");
        g = Room(); g.players[0].pos.x = 30; for (int i = 0; i < 5; i++) { g.players[0].cd1 = 0; g.players[0].pos.x += 3; Press(g, Btn.Skill1); Go(g, 3); } Check(g.mines.Count == Spindle.Mines, "never more than three, the oldest gives way");
        float my = g.mines[1].pos.y; g.Carve(g.mines[1].pos, 1.5f, 0); Go(g, 60); Check(g.mines[1].pos.y < my - 0.8f && g.terrain.Solid(g.mines[1].pos.x, g.mines[1].pos.y - 0.1f), "falls when the ground is blown away");

        // ---- drill
        g = Room(); int a0 = Ground(g); Press(g, Btn.Skill2, -1.2f); Check(g.players[0].bore > 2.5f && g.players[0].cd2 > 11, "turns into a drill"); float low = 99; g.inputs[0] = new PlayerInput { aim = -1.2f }; Go(g, 60, () => low = Math.Min(low, g.players[0].pos.y));
        g.inputs[0].aim = 0; float x = g.players[0].pos.x; Go(g, 40); float right = g.players[0].pos.x - x; g.inputs[0].aim = 1.57f; Go(g, 30); float rise = g.players[0].pos.y - low; Check(low < 14 && right > 5 && rise > 1.5f, $"steered down {20.2f - low:0.0}, right {right:0.0}, up {rise:0.0}");
        g.inputs[0].buttons = Btn.Fire | Btn.Skill1; Go(g, 3); Check(g.rockets.Count == 0 && g.mines.Count == 0, "no shots and no mines while drilling"); g.inputs[0].buttons = 0; g.players[1].pos = g.players[0].pos + new V2(1.5f, 0.5f); int end = 0; Go(g, 60, () => { end += Count(g, Ev.DrillBoom); if (end == 0) g.players[1].pos = g.players[0].pos + new V2(1.5f, 0.5f); });
        Check(end == 1 && g.players[1].hp < 45 && g.players[0].hp == 100, $"blows up at the end: {100 - g.players[1].hp:0} to a neighbour, nothing to himself"); Check(a0 - Ground(g) > 60, $"the tunnel and the crater take {a0 - Ground(g)} square units");
        Go(g, 60); Check(!Movement.Overlaps(g.terrain, g.players[0].pos.x, g.players[0].pos.y), "stands free afterwards");
        g = Room(60, Mat.Metal); Press(g, Btn.Skill2, -1.57f); g.inputs[0] = new PlayerInput { aim = -1.57f }; Go(g, 100); Check(g.players[0].pos.y > 19.3f && Ground(g) == a0, "metal stops the drill"); Go(g, 120); Check(!Movement.Overlaps(g.terrain, g.players[0].pos.x, g.players[0].pos.y), "and he does not end inside it");
        g = Room(60, Mat.Rock); Press(g, Btn.Skill2, -1.57f); g.inputs[0] = new PlayerInput { aim = -1.57f }; Go(g, 100); Check(g.players[0].pos.y < 9, $"drills {Floor - g.players[0].pos.y:0.0} deep into rock"); bool tunnel = !g.terrain.Solid(g.players[0].pos + new V2(0, 4)); Check(tunnel, "leaving an open tunnel");
        g = Room(); Press(g, Btn.Skill2, 1.2f); g.inputs[0] = new PlayerInput { aim = 1.2f }; float top = 0; Go(g, 150, () => top = Math.Max(top, g.players[0].pos.y)); Check(top < 26, $"cannot fly: pointed at the sky he gets {top - Floor:0.0} high");

        // ---- a guest predicts the drill with the same code while the holes arrive later
        g = Room(); var late = new Terrain(); late.CopyFrom(g.terrain); var mine = g.players[0]; float worst = 0; var ops = new System.Collections.Generic.Queue<(uint, TerrainOp)>();
        for (int i = 0; i < 150; i++) { var inp = new PlayerInput { buttons = i == 0 ? Btn.Skill2 : 0, aim = -1.2f + i * 0.02f }; g.inputs[0] = inp; g.Step(); foreach (var e in g.events) if (e.type == Ev.TerrainOp) ops.Enqueue((g.tick, e.op)); while (ops.Count > 0 && ops.Peek().Item1 + 8 < g.tick) late.Apply(ops.Dequeue().Item2); Movement.Step(late, g.map, ref mine, inp, Tune.Dt); worst = Math.Max(worst, (mine.pos - g.players[0].pos).Len); if (i % 6 == 0) mine = g.players[0]; }
        Check(worst < 0.35f, $"a guest's own drill is at most {worst:0.00} off");

        // ---- spider
        (int caught, int glued, float held, float moved, int boom) Hunt(World w, int ticks) { int c = 0, gl = 0, b = 0; float h = 0, m = 0; var was = w.players[1].pos; Go(w, ticks, () => { c += Count(w, Ev.SpiderCatch); if (Count(w, Ev.SpiderCatch) > 0) was = w.players[1].pos; gl += Count(w, Ev.SpiderGlue); b += Count(w, Ev.Boom); if (w.players[1].Held) h += Tune.Dt; m = Math.Max(m, (w.players[1].pos - was).Len); }); return (c, gl, h, m, b); }
        g = Room(56); Press(g, Btn.Skill3); var r = Hunt(g, 240); Check(r.caught == 1 && r.glued == 1 && r.boom == 0, "with no mine about it glues the opponent down"); Check(r.held > 1.7f && r.held < 2.0f, $"wrapped and stuck for {r.held:0.00} s"); Check(!g.players[1].Held && g.spiders.Count == 0, "then he is free and the spider gone");
        g = Room(50); g.players[0].pos.x = 62; Press(g, Btn.Skill1); g.players[0].pos.x = 45; Go(g, 60); Press(g, Btn.Skill3); r = Hunt(g, 240); Check(r.caught == 1 && r.glued == 0 && r.moved > 9 && r.boom == 1 && g.players[1].hp < 65, $"carries him {r.moved:0.0} units to the mine, which takes {100 - g.players[1].hp:0}");
        int hills = 0, home = 0; var rh = new Rng(4); for (int n = 0; n < 60; n++)
        {   // hills, and the caves of the real map: whoever is carried off must arrive
            bool real = n >= 20; if (real) { g = new World(new[] { new PlayerSetup { hero = Spindle.Number }, new PlayerSetup { team = 1 }, new PlayerSetup { hero = Spindle.Number }, new PlayerSetup { team = 1 } }, 5); g.timer = 0.01f; g.Step(); g.timer = 0.01f; g.Step(); g.crates.Clear(); } else { g = Room(); float f1 = rh.Range(0, 6f), f2 = rh.Range(0, 6f); for (int j = 0; j < g.terrain.dens.Length; j++) { float hx = j % Terrain.NX * 0.25f; g.terrain.dens[j] = (byte)M.Clamp((20 + 1.7f * MathF.Sin(hx * 0.31f + f1) + 0.8f * MathF.Sin(hx * 0.83f + f2) - j / Terrain.NX * 0.25f) * 160 + 128, 0, 255); } }
            V2 Spot(V2 near) { for (int k = 0; k < 4000; k++) { var q = new V2(near.x + rh.Range(-15f, 15f), real ? near.y + rh.Range(-10f, 10f) : 30); if (q.x < 6 || q.x > 106 || q.y < 4 || q.y > 58 || Movement.Overlaps(g.terrain, q.x, q.y)) continue; while (q.y > 3 && !Movement.Overlaps(g.terrain, q.x, q.y - 0.05f)) q.y -= 0.05f; if ((q - near).Len > 4 && (q - near).Len < 18) return q; } return default; }
            var mid = real ? g.players[1].pos : new V2(50, 20); var mineAt = Spot(mid); var foeAt = Spot(mineAt); if (mineAt.x == 0 || foeAt.x == 0) continue; for (int i = 0; i < 4; i++) { g.players[i].shield = 0; g.players[i].vel = default; } g.players[2].pos = g.players[3].pos = new V2(3, 60); g.players[0].cd1 = g.players[0].cd3 = 0; g.players[0].pos = mineAt; g.players[1].pos = foeAt; Press(g, Btn.Skill1); Go(g, 2); g.players[0].pos = foeAt; Press(g, Btn.Skill3); g.players[0].pos = new V2(8, 60);
            bool carried = false, there = false; Go(g, 300, () => { foreach (var q in g.spiders) carried |= q.it.does == SpiderDoes.Carry; there |= Count(g, Ev.MineLit) > 0; }); if (carried) { hills++; if (there) home++; }
        }
        Check(hills > 25 && home > hills * 0.95f, $"over hills and through caves {home} of {hills} who are carried off reach the mine");
        g = Room(50); foreach (float mx in new[] { 38f, 57f }) { g.players[0].pos = new V2(mx, Floor); g.players[0].cd1 = 0; Go(g, 2); Press(g, Btn.Skill1); } g.players[0].pos.x = 47; Go(g, 60); Press(g, Btn.Skill3); Hunt(g, 200); Check(g.mines.Count == 1 && g.mines[0].pos.x < 40, "takes the nearest of two mines");
        g = Room(50); g.players[0].pos.x = 100; Press(g, Btn.Skill1); g.players[0].pos.x = 45; Go(g, 30); Press(g, Btn.Skill3); r = Hunt(g, 240); Check(r.glued == 1 && r.moved < 1, "a mine at the other end of the map is not near");
        g = Room(50); Press(g, Btn.Skill3); g.players[1].pos.y = 26; Go(g, 1); g.inputs[1] = new PlayerInput { buttons = Btn.Jump, move = 100 }; r = Hunt(g, 200); Check(r.caught == 1, "catches somebody who runs and jumps"); g.inputs[1] = default;
        g = Room(50); Press(g, Btn.Skill3); while (!g.players[1].Held) g.Step(); g.inputs[1] = new PlayerInput { move = 100, buttons = Btn.Jump | Btn.Fire | Btn.Skill1 | Btn.Skill3, aim = 3.14f }; var at = g.players[1].pos; float cd = g.players[1].cd1; Go(g, 60); Check((g.players[1].pos - at).Len < 0.3f && g.rockets.Count == 0 && g.players[1].fire == 0 && g.players[1].slam == 0, "in the web he can neither move, shoot nor use skills");
        float hp = g.players[1].hp; g.Damage(1, 0, 10, new V2(9, 9), Cause.Rocket); Check(g.players[1].hp == hp - 10 && g.players[1].vel.LenSq == 0, "but he can be hurt, and the web holds");
        g = Room(50); g.players[1].hero = 0; g.inputs[1] = new PlayerInput { buttons = Btn.Skill3 }; Press(g, Btn.Skill3); g.inputs[1] = default; int during = 0; Go(g, 200, () => { if (g.players[1].slam == 1 && g.players[1].Held) during++; }); Check(during == 0, "the possessed devil cannot be caught on his way up");
        g = Room(80); Press(g, Btn.Skill3); g.players[3].pos = new V2(48, Floor); g.players[1].pos = new V2(100, Floor); Go(g, 90); Check(g.players[3].Held, "goes for the nearest opponent");
        g = Room(100); Press(g, Btn.Skill3); g.players[1].alive = g.players[3].alive = false; g.players[1].respawn = g.players[3].respawn = 99; Go(g, 590); Check(g.spiders.Count == 1, "waits when there is nobody"); Go(g, 30); Check(g.spiders.Count == 0, "and gives up after ten seconds");
        g = Room(70); Press(g, Btn.Skill3); Go(g, 60); g.Explode(g.spiders[0].it.pos, 1.95f, 30, 10, 1, Cause.Rocket); Check(g.spiders.Count == 0, "an opponent's rocket breaks it"); g = Room(70); Press(g, Btn.Skill3); Go(g, 60); g.Explode(g.spiders[0].it.pos, 1.95f, 30, 10, 2, Cause.Rocket); Check(g.spiders.Count == 1, "a team mate's does not");

        // ---- around walls, and over the wire
        g = Room(50); for (int k = 0; k < g.terrain.dens.Length; k++) { int kx = k % Terrain.NX, ky = k / Terrain.NX; if (kx >= 180 && kx < 186 && ky >= 80 && ky < 110) g.terrain.dens[k] = 255; } Press(g, Btn.Skill3); r = Hunt(g, 240); Check(r.caught == 1, "climbs over a wall");
        g = Room(50); g.players[1].pos.x = 55; Press(g, Btn.Skill1); g.inputs[0].buttons = 0; g.Step(); Press(g, Btn.Skill3); while (!g.players[1].Held) g.Step(); g.Step(); var s = Read(1); Check(s.players[1].Held && s.players[1].grip == Spindle.Number && s.spiders.Count == 1 && s.spiders[0].prey == 1, "a guest hears that he is caught, and by whom");
        g.players[0].hero = Spindle.Number; g.players[0].cd2 = 0; Press(g, Btn.Skill2, 0.5f); s = Read(1); var o = Read(0); Check(Math.Abs(s.players[0].bore - g.players[0].bore) < 0.02f && o.players[0].bore == g.players[0].bore && o.players[0].boreDir == g.players[0].boreDir, "the drill travels in the snapshot, exactly for himself");
        for (int i = 0; i < 40; i++) g.mines.Add(new Mine { id = (ushort)i, team = 0, fuse = -1, pos = new V2(5, 5) }); Check(Read(0).mines.Count == 32, "a crowd of mines does not break the message");

        // ---- bots play him
        int[] ev = new int[256]; double slow = 0; for (uint seed = 1; seed <= 3; seed++)
        {
            var w = new World(new[] { new PlayerSetup { bot = true, hero = 1 }, new PlayerSetup { bot = true, team = 1, hero = 0 }, new PlayerSetup { bot = true, hero = 1 }, new PlayerSetup { bot = true, team = 1, hero = 1 } }, seed); w.timer = 0;
            for (int i = 0; i < 60 * 150 && w.phase != Phase.Ended; i++) { var t = System.Diagnostics.Stopwatch.StartNew(); w.Step(); slow = Math.Max(slow, t.Elapsed.TotalMilliseconds); foreach (var e in w.events) { ev[(int)e.type]++; if (e.type == Ev.Kill && (Cause)e.kind >= Cause.Mine) ev[200 + e.kind]++; if (e.type == Ev.Punch) ev[190 + (e.kind & 15)]++; } }
        }
        Console.WriteLine($"  DATA three bot matches: mines {ev[(int)Ev.MinePut]}, touched {ev[(int)Ev.MineLit]}, drills {ev[(int)Ev.DrillBoom]}, spiders {ev[(int)Ev.SpiderOut]}, caught {ev[(int)Ev.SpiderCatch]}, glued {ev[(int)Ev.SpiderGlue]}, kills by mine {ev[206]}, by drill {ev[207]}, by fist {ev[224]} (blows {ev[191]} {ev[192]} {ev[193]}, hits {ev[(int)Ev.PunchHit]}), all {ev[(int)Ev.Kill]}, slowest tick {slow:0.0} ms");
        Check(ev[(int)Ev.MinePut] > 5 && ev[(int)Ev.DrillBoom] > 2 && ev[(int)Ev.SpiderCatch] > 1, "bots use all three skills"); Check(ev[224] > 5 && ev[193] > 20 && ev[(int)Ev.PunchHit] > 40, "and fight with the fist");
    }
    static int Ground(World w) { int n = 0; foreach (var d in w.terrain.dens) if (d >= 128) n++; return n / 16; }
}
