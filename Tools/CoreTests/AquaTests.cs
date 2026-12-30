using System;
using System.Collections.Generic;
using System.IO;
using Wyrwa;

static partial class Program
{
    static void Hero_aqua()
    {
        Console.WriteLine("Aqua the Surfer"); byte aqua = (byte)Array.FindIndex(Heroes.All, h => h.name == "Aqua"); const Btn Wave = Btn.Skill1, Ride = Btn.Skill2, Block = Btn.Skill3;
        World Sea(float x1 = 50, byte other = 0) { var w = Hall(); for (int i = 0; i < 4; i++) { w.players[i].hero = (i % 2) == 0 ? aqua : other; w.inputs[i] = default; } Put(w, 0, 40); w.players[0].facing = 1; Put(w, 1, x1); return w; }
        int Count(World w, Ev e) { int n = 0; foreach (var v in w.events) if (v.type == e) n++; return n; }
        // presses once, then lets go
        Dictionary<Ev, int> Run(World w, Btn b, int ticks, float aim = 0, sbyte move = 0, int who = 0, Action each = null)
        {
            var seen = new Dictionary<Ev, int>(); for (int i = 0; i < ticks; i++) { w.inputs[who] = new PlayerInput { buttons = i == 0 ? b : 0, aim = aim, move = move }; w.Step(); each?.Invoke(); foreach (var e in w.events) { seen.TryGetValue(e.type, out int n); seen[e.type] = n + 1; } }
            w.inputs[who] = default; return seen;
        }
        int Of(Dictionary<Ev, int> d, Ev e) => d.TryGetValue(e, out int n) ? n : 0;

        // ---------- the jet
        {
            var took = new float[4]; void Spray(World w, int ticks, float aim = 0, Action each = null) { for (int i = 0; i < ticks; i++) { w.inputs[0] = new PlayerInput { buttons = Btn.Fire, aim = aim }; w.Step(); foreach (var e in w.events) if (e.type == Ev.Hurt) took[e.a] += e.value; each?.Invoke(); } w.inputs[0] = default; }
            var j = Sea(45); Put(j, 2, 43); int starts = 0, hurts = 0; Spray(j, 60, 0, () => { starts += Count(j, Ev.Jet); hurts += Count(j, Ev.Hurt); Put(j, 1, 45); }); float near = took[1];
            Check(near > 25 && near < 40 && starts == 1 && hurts >= 8 && hurts <= 12 && j.rockets.Count == 0, $"one second of the jet close by takes {near:0.0} in {hurts} hits, and it starts once"); Check(took[2] == 0 && took[0] == 0, "it goes past his own side");
            for (int i = 0; i < 12; i++) j.Step(); Check(j.players[0].jet == 0, "it ends when he lets go");
            j = Sea(50.6f); took[1] = 0; Spray(j, 60, 0, () => Put(j, 1, 50.6f)); float end = took[1]; Check(end > near * .5f && end < near * .8f, $"at the end of its reach it takes {end:0.0}"); j = Sea(53); Spray(j, 60); Check(j.players[1].hp == 100, "beyond it nothing");
            j = Sea(45); Wall(j, 42, 43, 20, 30, Mat.Metal); Spray(j, 60); Check(j.players[1].hp == 100, "metal stops it"); j = Sea(45); Spray(j, 30, 3.1416f); Check(j.players[1].hp == 100, "it goes where he looks");
            j = Sea(44); float x1 = j.players[1].pos.x, up = 0; Spray(j, 45, 0, () => up = Math.Max(up, j.players[1].pos.y)); Check(j.players[1].pos.x - x1 > .5f && j.players[1].pos.x - x1 < 6 && up < 21, $"it pushes him back {j.players[1].pos.x - x1:0.0} units");
            j = Sea(44); Put(j, 3, 45.5f); took = new float[4]; Spray(j, 20, 0, () => { Put(j, 1, 44); Put(j, 3, 45.5f); }); Check(took[1] > 0 && took[3] == 0, "the first enemy covers the second"); j = Sea(44); j.players[0].weapon = 3; j.players[0].shots = 70; took = new float[4]; Spray(j, 20, 0, () => { Put(j, 1, 44); Put(j, 3, 45.5f); }); Check(took[1] > 0 && took[3] > 0, "the legendary one goes through both");
            j = Sea(60); Wall(j, 43, 44.5f, 20, 30, Mat.Dirt); int t0 = 0; while (t0 < 600 && j.terrain.Ray(j.players[0].Center + new V2(0, .1f), new V2(1, 0), 6, out bool shut) < 5.9f && shut) { Spray(j, 1); t0++; } Check(t0 > 20 && t0 < 150, $"it washes a hole through a wall of earth in {t0 / 60f:0.0} s");
            j = Sea(44); j.inputs[1] = new PlayerInput { }; j.players[1].hero = aqua; j.inputs[1] = new PlayerInput { buttons = Block, aim = 3.1416f }; int stopped = 0; j.Step(); j.Step(); for (int i = 0; i < 50; i++) { j.inputs[0] = new PlayerInput { buttons = Btn.Fire }; j.Step(); stopped += Count(j, Ev.BlockHit); } Check(j.players[1].hp == 100 && stopped > 4, "another Aqua's board stops it");
            var ms = new MemoryStream(); Snapshot.Write(new BinaryWriter(ms), j, 1); ms.Position = 0; var sn = Snapshot.Read(new BinaryReader(ms)); Check(ms.Position == ms.Length && Math.Abs(sn.players[0].jet - j.players[0].jet) < .006f && sn.players[0].jet > 0, "everybody is told that the water runs");
            j = Sea(44); j.players[1].hp = 3; Run(j, Btn.Fire, 1); bool cause = false; foreach (var e in j.events) cause |= e.type == Ev.Kill && e.kind == (byte)Cause.Jet; Check(!j.players[1].alive && cause, "and it can kill, with its own sign");
        }

        // ---------- the wave
        var g = Sea(); Put(g, 3, 47); Put(g, 2, 45); float far = 0; var ev = Run(g, Wave, 90, 0, 0, 0, () => { foreach (var v in g.waves) far = Math.Max(far, v.pos.x - 40); });
        Check(g.players[1].hp == 100 - Aqua.WaveDamage && g.players[3].hp == 100 - Aqua.WaveDamage && g.players[2].hp == 100 && g.players[0].hp == 100, $"a wave takes {Aqua.WaveDamage} from every enemy once, nothing from his own side");
        Check(far > 14 && far < 20 && Of(ev, Ev.Wave) == 1 && Of(ev, Ev.WaveEnd) == 1 && g.waves.Count == 0, $"it rolls {far:0.0} units and ends"); Check(g.players[0].cd1 > 5, "and has to recharge");
        g = Sea(32); Run(g, Wave, 90); Check(g.players[1].hp == 100, "nobody behind his back is hit"); g = Sea(32); Run(g, Wave, 90, 3.1416f); Check(g.players[1].hp < 100, "it goes where he looks");
        g = Sea(); Wall(g, 45, 46, 20, 30, Mat.Metal); Run(g, Wave, 90); Check(g.players[1].hp == 100, "a wall breaks it"); g = Sea(); Wall(g, 45, 46, 20, 21, Mat.Metal); Run(g, Wave, 90); Check(g.players[1].hp < 100, "a step does not");
        g = Sea(); Put(g, 1, 50, 24.5f); Run(g, Wave, 90, 0, 0, 0, () => { if (g.waves.Count > 0) { g.players[1].pos.y = 24.5f; g.players[1].vel = default; } }); Check(g.players[1].hp == 100, "who is high enough in the air stays dry");
        g = Sea(50); for (int y = 0; y < 80; y++) for (int x = 44 * 4; x < Terrain.NX; x++) if (y > 60) g.terrain.dens[Terrain.Idx(x, y)] = 0; Put(g, 1, 48, 15.3f); Run(g, Wave, 90); Check(g.players[1].hp < 100, "it pours over an edge onto those below");

        // ---------- the ride
        g = Sea(52); float fast = 0, top = 0; ev = Run(g, Ride, 80, 0, 0, 0, () => { fast = Math.Max(fast, g.players[0].vel.x); top = Math.Max(top, g.players[0].pos.y); });
        Check(g.players[1].hp == 100 - Aqua.RideDamage && g.players[0].hp == 100, $"riding over an enemy takes {Aqua.RideDamage} once"); Check(g.players[0].pos.x > 60 && fast > 20 && top < 22.5f && Of(ev, Ev.Ride) == 1 && Of(ev, Ev.RideEnd) == 1, $"he rides {g.players[0].pos.x - 40:0.0} units at speed {fast:0}, at most {top - 20:0.0} above the ground");
        g = Sea(90); Run(g, Ride, 60, 0, -100); Check(g.players[0].pos.x < 22, "he rides where he runs, not where he aims");
        g = Sea(90); Wall(g, 48, 60, 20, 22, Mat.Metal); Run(g, Ride, 50); Check(g.players[0].pos.x > 52, $"the wave lifts him over a wall of two units ({g.players[0].pos.x:0.0})"); g = Sea(90); Wall(g, 48, 60, 20, 28, Mat.Metal); Run(g, Ride, 60); Check(g.players[0].pos.x < 48 && g.players[0].ride == 0, "a high one ends the ride");
        g = Sea(90); Run(g, Ride, 20); float x0 = g.players[0].pos.x; Run(g, Btn.Jump, 40, 0, 100, 0, () => top = Math.Max(top, g.players[0].pos.y)); Check(g.players[0].ride == 0 && g.players[0].pos.x - x0 > 7 && top > 22.5f, $"a jump leaves the wave with its speed ({g.players[0].pos.x - x0:0.0} units, {top - 20:0.0} high)");
        g = Sea(90); Run(g, Ride, 20); Run(g, Btn.Down, 2); Check(g.players[0].ride == 0, "down steps off"); g = Sea(90); Run(g, Ride, 15); ev = Run(g, Btn.Fire, 1); Check(g.players[0].jet > 0 && Of(ev, Ev.Jet) == 1 && g.rockets.Count == 0, "he can shoot from the board"); Run(g, Wave, 1); Check(g.waves.Count == 0 && g.players[0].cd1 == 0, "but sends no second wave from it");
        g = Sea(90); Run(g, Ride, 10); g.Damage(0, 1, 10, new V2(-30, 10), Cause.Rocket); Run(g, 0, 10); Check(g.players[0].hp == 90 && g.players[0].vel.x > 20, "a hit hurts him on the wave, but does not stop him");
        // whatever the ground is like, he never ends up inside it
        int stuck = 0; var rng = new Rng(3); for (int n = 0; n < 60; n++) { var w = new World(Four(), (uint)n + 1); for (int i = 0; i < 4; i++) w.ReplaceIdle(i); w.timer = 0; w.Step(); w.timer = 0; w.Step(); w.players[0].hero = aqua; for (int i = 0; i < 60; i++) w.Step(); Run(w, Ride, 70, 0, (sbyte)(n % 2 == 0 ? 100 : -100), 0, () => { if (w.players[0].alive && Movement.Overlaps(w.terrain, w.players[0].pos.x, w.players[0].pos.y)) stuck++; }); }
        Check(stuck == 0, "sixty rides over the real map, never inside the ground");

        // ---------- the block
        string Hit(Action<World> hit, int ticks = 60) { var w = Sea(44); Run(w, Block, 2); w.players[0].vel = default; hit(w); float push = 0; bool on = true; for (int i = 0; i < ticks; i++) { w.Step(); on &= w.players[0].block > 0; push = Math.Max(push, Math.Abs(w.players[0].vel.x)); } return !on ? "too short" : w.players[0].hp != 100 ? "hurt " + (100 - w.players[0].hp) : push > 0.5f ? "pushed " + push : ""; }
        void Holds(string what, string r) => Check(r == "", $"behind the board: {what}{(r == "" ? "" : ": " + r)}");
        Holds("a rocket", Hit(w => w.Explode(w.players[0].Center, 4, 55, 25, 1, Cause.Rocket))); Holds("a bomb", Hit(w => w.Explode(w.players[0].Center, 6, 90, 30, 1, Cause.Bomb))); Holds("his own rocket", Hit(w => w.Explode(w.players[0].Center, 4, 55, 25, 0, Cause.Rocket)));
        Holds("the devil's fire", Hit(w => { w.players[1].aim = 3.1416f; w.inputs[1] = new PlayerInput { aim = 3.1416f, buttons = Btn.Skill1 }; })); Holds("the devil's slam", Hit(w => w.Blast(w.players[0].pos, Tune.SlamRadius, Tune.SlamDamage, Tune.SlamKnock, 1, Cause.Slam, Ev.Slam))); Holds("falling rubble", Hit(w => w.Damage(0, -1, 40, new V2(0, -5), Cause.Rubble)));
        Holds("another Aqua's wave", Hit(w => { w.players[1].hero = aqua; w.inputs[1] = new PlayerInput { aim = 3.1416f, buttons = Btn.Skill1 }; }));
        g = Sea(44); ev = Run(g, Block, 1); g.Damage(0, 1, 30, default, Cause.Rocket); Check(Of(ev, Ev.Block) == 1 && Count(g, Ev.BlockHit) == 1, "a blocked hit is shown"); Run(g, Btn.Fire | Wave, 1); Check(g.players[0].jet == 0 && g.waves.Count == 0, "behind the board he neither shoots nor makes waves");
        g = Sea(44); Run(g, Block, 5); x0 = g.players[0].pos.x; Run(g, 0, 60, 0, 100); Check(g.players[0].pos.x - x0 > 2 && g.players[0].pos.x - x0 < 7, "he walks slowly"); Run(g, 0, 40); g.Damage(0, 1, 30, default, Cause.Rocket); Check(g.players[0].block == 0 && g.players[0].hp == 70, $"after {Aqua.BlockTime} s it is over"); Run(g, Block, 2); Check(g.players[0].block == 0, "and has to recharge");
        g = Sea(44); Run(g, Block, 2); g.inputs[1] = new PlayerInput { aim = 3.1416f, buttons = Btn.Skill2 }; for (int i = 0; i < 30; i++) g.Step(); Check(g.players[0].silence > 3 && g.players[0].hp == 100, "Doom still takes his skills away"); for (int i = 0; i < 120; i++) g.Step(); Run(g, Wave, 2); Run(g, Ride, 2); Check(g.waves.Count == 0 && g.players[0].ride == 0, "and then he has none");
        g = Sea(44); g.players[0].hp = 5; Run(g, Ride, 5); g.Damage(0, 1, 30, default, Cause.Rocket); Check(!g.players[0].alive && g.players[0].ride == 0, "death ends everything");

        // ---------- over the network: a guest who predicts himself from what he was sent goes exactly where the host says
        float worst = 0; foreach (var b in new[] { Ride, Block, Wave })
        {
            g = Sea(90); Wall(g, 50, 53, 20, 21.5f, Mat.Metal); var line = new List<PlayerInput>(); PlayerState me = default;
            for (int i = 0; i < 80; i++)
            {
                var inp = new PlayerInput { seq = (uint)i + 1, buttons = i == 12 ? b : i == 45 ? Btn.Jump : 0, move = 100 }; g.inputs[0] = inp;
                if (i == 8 || i == 20) { var ms = new MemoryStream(); Snapshot.Write(new BinaryWriter(ms), g, 0); ms.Position = 0; me = Snapshot.Read(new BinaryReader(ms)).players[0]; }
                if (i >= 8) Movement.Step(g.terrain, g.map, ref me, inp, Tune.Dt); g.Step(); if (i >= 8) worst = Math.Max(worst, (me.pos - g.players[0].pos).Len);
            }
        }
        Check(worst < 0.05f, $"a guest predicts his own ride, block and wave (at most {worst:0.000} off)");
        g = Sea(90); Run(g, Wave, 10); { var ms = new MemoryStream(); Snapshot.Write(new BinaryWriter(ms), g, 1); ms.Position = 0; var s = Snapshot.Read(new BinaryReader(ms)); var a = g.waves[0]; Check(ms.Position == ms.Length && s.waves.Count == 1 && s.waves[0].id == a.id && s.waves[0].dir == a.dir && s.waves[0].owner == a.owner && (s.waves[0].pos - a.pos).Len < 0.02f && Math.Abs(s.waves[0].life - a.life) < 0.01f, "a wave arrives as it was sent"); }

        // ---------- bots
        foreach (int level in new[] { BotLevels.Easy, BotLevels.Medium, BotLevels.Hard })
        {
            int jets = 0, wet = 0, waves = 0, rides = 0, blocks = 0, kills = 0, saved = 0, deaths = 0, devils = 0; for (uint n = 1; n <= 6; n++)
            {
                var w = new World(Four(), n, null, level); for (int i = 0; i < 4; i++) w.players[i].hero = i % 2 == 0 ? aqua : (byte)0;
                for (int i = 0; i < 60 * 150 && w.phase != Phase.Ended; i++) { if (w.phase == Phase.HeroSelect) w.timer = 0; w.Step(); foreach (var e in w.events) { if (e.type == Ev.Jet) jets++; if (e.type == Ev.Kill && e.kind == (byte)Cause.Jet) wet++; if (e.type == Ev.Wave) waves++; if (e.type == Ev.Ride) rides++; if (e.type == Ev.Block) blocks++; if (e.type == Ev.BlockHit) saved++; if (e.type == Ev.Kill && (e.kind == (byte)Cause.Wave || e.kind == (byte)Cause.Ride)) kills++; if (e.type == Ev.Kill) { if (e.b % 2 == 0) deaths++; else devils++; } } }
            }
            Check(jets > 30 && wet > 3 && waves > 5 && rides > 3 && blocks > 1, $"bots, level {level}: {jets} jets with {wet} kills, {waves} waves, {rides} rides, {blocks} blocks with {saved} hits stopped, {kills} kills by water; Aqua died {deaths} times, the devil {devils}");
        }
    }
}
