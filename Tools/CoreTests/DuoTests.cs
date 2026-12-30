using System;
using System.Collections.Generic;
using Wyrwa;

static partial class Program
{
    /// <summary>Two people at one screen: the shared picture, coming back after running off, coming in together, two inputs.</summary>
    static void DuoTests()
    {
        Console.WriteLine("two at one screen");
        const float Aspect = 16 / 9f;
        World Pair(int b, uint seed) { var l = Four(); var w = new World(l, seed) { duo = new Duo(0, b) }; w.timer = 0; return w; }

        // Bots steer both heroes, which is worse than people: they never look where the other one is
        var shapes = new[] { Aspect, 21 / 9f, 4 / 3f };
        foreach (int b in new[] { 2, 1 })
        {
            int near = 0, stay = 0, hops = 0, ticks = 0; float spawn = 0; var seen = new int[3]; var stayed = new int[3]; var sum = new double[3]; var most = new float[3];
            for (uint m = 1; m <= 6; m++)
            {
                var w = Pair(b, m); var cams = new[] { new DuoCamera(), new DuoCamera(), new DuoCamera() };
                for (int n = 0; n < 60 * 330 && w.phase != Phase.Ended; n++)
                {
                    w.Step(); if (w.phase == Phase.HeroSelect) continue; ref var p = ref w.players[0]; ref var q = ref w.players[b]; ticks++;
                    foreach (var e in w.events) if (e.type == Ev.Spawn && w.duo.Has(e.a) && w.players[w.duo.Other(e.a)].alive) { var o = w.players[w.duo.Other(e.a)].pos; spawn = Math.Max(spawn, Math.Max(Math.Abs(o.x - e.pos.x) / Duo.Wide, Math.Abs(o.y - e.pos.y) / Duo.High)); }
                    bool both = p.alive && q.alive; int gone = w.duo.leaver; if (both) { if (gone < 0) near++; else stay++; }
                    for (int k = 0; k < 3; k++)
                    {
                        var c = cams[k]; float f = shapes[k]; c.Step(w.players, w.duo, f, Tune.Dt); sum[k] += c.half; most[k] = Math.Max(most[k], c.half); if (!both) continue;
                        if (gone >= 0) { if (c.Shows(w.players[w.duo.Other(gone)].pos, f)) stayed[k]++; } else if (c.Shows(p.pos, f) && c.Shows(q.pos, f)) seen[k]++;
                    }
                }
                hops += w.duo.hops;
            }
            Console.WriteLine($"  {(b == 2 ? "together" : "against each other")}: brought back {hops / (ticks / 3600f):0.00} times a minute, one of them too far {100f * stay / Math.Max(1, near + stay):0.0}% of the time");
            for (int k = 0; k < 3; k++) { float ok = 100f * seen[k] / Math.Max(1, near), ok2 = 100f * stayed[k] / Math.Max(1, stay); Check(ok > 98 && ok2 > 97, $"screen {shapes[k]:0.00}: both in the picture {ok:0.0}%, the one who stays {ok2:0.0}%, picture {sum[k] / ticks * 2:0} units high, at most {most[k] * 2:0}"); }
            Check(spawn <= 1, $"always comes in inside the shared picture (up to {spawn * 100:0}% of the allowed distance)");
        }

        // The rule itself, on a flat floor
        World Flat(int b)
        {
            var w = Pair(b, 5); for (int i = 0; i < 4; i++) w.ReplaceIdle(i); w.Step(); w.timer = 0.01f; w.Step(); w.crates.Clear();
            for (int k = 0; k < w.terrain.dens.Length; k++) { w.terrain.dens[k] = (byte)(k / Terrain.NX < 20 * 4 ? 255 : 0); w.terrain.mat[k] = (byte)Mat.Dirt; }
            for (int i = 0; i < 4; i++) { w.players[i].shield = 0; w.players[i].pos = new V2(100, 21); w.players[i].vel = default; } return w;
        }
        foreach (int b in new[] { 2, 1 })
        {
            var w = Flat(b); w.players[0].pos = new V2(50, 20.1f); w.players[b].pos = new V2(8, 20.1f); w.players[0].hp = 63; w.players[0].weapon = 2; w.players[0].shots = 5; int gone = -1, back = -1;
            for (int n = 0; n < 60 * 8 && back < 0; n++) { w.inputs[0] = new PlayerInput { move = 100 }; w.Step(); if (w.duo.leaver == 0 && gone < 0) gone = n; foreach (var e in w.events) if (e.type == Ev.Spawn) { Check(e.a == 0, "the one who ran off is brought back, not the one who stood"); back = n; } }
            float d = (w.players[0].pos - w.players[b].pos).Len; Check(back - gone >= 118 && back - gone <= 122, $"after {(back - gone) / 60f:0.0} s outside"); Check(b == 2 ? d < 12 : d > 9 && d < 26, $"{(b == 2 ? "close to a team mate" : "at a distance from a rival")} ({d:0.0} units)");
            Check(w.players[0].hp == 63 && w.players[0].weapon == 2 && w.players[0].shots == 5 && !Movement.Overlaps(w.terrain, w.players[0].pos.x, w.players[0].pos.y), "keeps health and weapon, stands in the open");
        }
        var r = Flat(2); r.players[0].pos = new V2(54, 20.1f); r.players[2].pos = new V2(8, 20.1f); int came = 0; for (int n = 0; n < 60 * 6; n++) { r.inputs[0] = new PlayerInput { move = (sbyte)(n < 60 ? 100 : -100) }; r.Step(); } came = r.duo.hops; Check(came == 0 && r.duo.leaver < 0, "whoever turns back in time is left alone");
        r = Flat(2); r.players[2].alive = false; r.players[2].respawn = 99; r.players[0].pos = new V2(100, 20.1f); r.players[2].pos = new V2(5, 20.1f); for (int n = 0; n < 200; n++) r.Step(); Check(r.duo.hops == 0, "nobody is pulled to a dead partner");

        // Two inputs in one session, and frames slower than the rules
        var set = Four(); set[0] = new PlayerSetup { team = 0, name = "1" }; set[2] = new PlayerSetup { team = 0, name = "2" };
        foreach (int fps in new[] { 30, 60, 144 })
        {
            var s = new HostSession(set, 9, 0, null, 1, 2); s.world.timer = 0; double now = 0; void Run(float sec, PlayerInput a, PlayerInput b) { for (float t = 0; t < sec; t += 1f / fps) { s.input2 = b; s.Update(now += 1.0 / fps, 1f / fps, a); foreach (int i in new[] { 0, 2 }) s.world.players[i].shield = 9; } }
            Run(.1f, default, default); s.world.timer = 0; Run(1.5f, default, default);
            for (int k = 0; k < s.terrain.dens.Length; k++) s.terrain.dens[k] = (byte)(k / Terrain.NX < 20 * 4 ? 255 : 0); s.world.players[0].pos = new V2(40, 20.1f); s.world.players[2].pos = new V2(50, 20.1f); s.world.players[0].vel = s.world.players[2].vel = default; Run(.3f, default, default);
            float xa = s.players[0].pos.x, xb = s.players[2].pos.x; Run(.3f, new PlayerInput { move = -100 }, new PlayerInput { move = 100, buttons = Btn.Jump }); 
            Check(s.players[0].pos.x < xa - 1 && s.players[2].pos.x > xb + 1 && s.players[0].grounded && s.players[2].pos.y > 21, $"{fps} fps: each pad moves its own hero"); Check(s.world.players[2].airJumps == Tune.AirJumps, $"{fps} fps: a held jump button is one jump, not two");
        }
    }
}
