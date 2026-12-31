using System;
using System.Collections.Generic;
using System.IO;
using Wyrwa;

static partial class Program
{
    static void Hero_grok()
    {
        Console.WriteLine("Grok the Hooker"); byte grok = 0; for (int i = 0; i < Heroes.All.Length; i++) if (Heroes.All[i].rules is GrokRules) grok = (byte)i;
        Check(grok > 0 && Heroes.All[grok].skills.Length == 3, "he is on the list of heroes"); if (grok == 0) return;
        List<PlayerSetup> Cast(bool all) { var l = Four(); for (int i = 0; i < 4; i++) if (i == 0 || all) { var s = l[i]; s.hero = grok; l[i] = s; } return l; }
        World Room(V2 a, V2 b, bool all = false)
        {
            var w = new World(Cast(all), 5); for (int i = 0; i < 4; i++) w.ReplaceIdle(i); w.timer = 0.01f; w.Step(); w.timer = 0.01f; w.Step(); w.crates.Clear();
            for (int k = 0; k < w.terrain.dens.Length; k++) { bool floor = k / Terrain.NX < 20 * 4; w.terrain.dens[k] = (byte)(floor ? 255 : 0); w.terrain.mat[k] = (byte)Mat.Dirt; }
            for (int i = 0; i < 4; i++) { w.players[i].shield = 0; w.players[i].vel = default; w.players[i].pos = new V2(100, 21); } w.players[0].pos = a; w.players[Foe(w)].pos = b; for (int i = 0; i < 30; i++) w.Step(); return w;
        }
        int Foe(World w) => w.players[1].team != w.players[0].team ? 1 : 2;
        int Do(World w, Btn b, float aim, int ticks, Ev count = Ev.HookThrow, int who = 0, Action each = null) { int n = 0; for (int i = 0; i < ticks; i++) { w.inputs[who] = new PlayerInput { buttons = b, aim = aim }; w.Step(); foreach (var e in w.events) if (e.type == count) n++; each?.Invoke(); } w.inputs[who] = default; return n; }
        V2 near = new V2(40, 20.2f), far = new V2(50, 20.2f), close = new V2(41.4f, 20.2f);

        // the hook
        var g = Room(near, far); int f = Foe(g); int hits = Do(g, Btn.Skill1, 0.02f, 90, Ev.HookHit); float gap = (g.players[f].pos - g.players[0].pos).Len, hurt = 100 - g.players[f].hp;
        Check(hits == 1 && gap < 1.7f && Math.Abs(hurt - GrokTune.HookDamage) < 0.6f, $"hook pulls from 10 units to {gap:0.0}, takes {hurt:0}"); for (int i = 0; i < 40; i++) g.Step(); Check(g.hooks.Count == 0 && g.players[0].hook == 0 && !g.players[f].Held, "the hook is back in his hand and the caught one is free");
        g = Room(near, far); f = Foe(g); g.terrain.Apply(new TerrainOp(OpKind.Foam, new V2(45, 21), 1.2f)); int wall = Do(g, Btn.Skill1, 0.02f, 90, Ev.HookWall); Check(wall == 1 && g.players[f].hp == 100 && g.players[f].pos.x > 49 && g.hooks.Count == 0, "a wall stops the hook and it returns empty");
        g = Room(near, new V2(56, 20.2f)); f = Foe(g); Do(g, Btn.Skill1, 0.02f, 90); Check(g.players[f].hp == 100 && g.hooks.Count == 0, "it does not reach further than the chain");
        g = Room(near, far); f = Foe(g); g.players[f].shield = 5; Do(g, Btn.Skill1, 0.02f, 60); Check(g.players[f].pos.x > 49, "it flies past somebody protected after the start");
        g = Room(near, far); int mate = 3 - Foe(g); g.players[mate].pos = new V2(45, 20.2f); f = Foe(g); Do(g, Btn.Skill1, 0.02f, 70); Check(g.players[mate].hp == 100 && Math.Abs(g.players[mate].pos.x - 45) < 0.2f && g.players[f].pos.x < 43, "it goes past a team mate");
        g = Room(near, far); f = Foe(g); bool dragged = false; for (int i = 0; i < 60; i++) { g.inputs[0] = new PlayerInput { buttons = Btn.Skill1, aim = 0.02f }; g.Step(); if (g.players[0].hook == 2 && !dragged) { dragged = true; g.Damage(0, f, 500, default, Cause.Rocket); } } Check(dragged && !g.players[0].alive && g.hooks.Count == 0 && !g.players[f].Held, "when Grok falls, the caught one is free");
        g = Room(near, new V2(48, 20.2f)); f = Foe(g); for (int k = 0; k < g.terrain.dens.Length; k++) { float x = k % Terrain.NX * Terrain.Cell, y = k / Terrain.NX * Terrain.Cell; if (x > 46 && y < 24) g.terrain.dens[k] = 255; } g.players[f].pos = new V2(46.8f, 24.2f); for (int i = 0; i < 20; i++) g.Step();
        var to = g.players[f].Center - GrokRules.Hand(g.players[0]); Do(g, Btn.Skill1, to.Angle, 90); Check((g.players[f].pos - g.players[0].pos).Len < 2.2f, $"it pulls somebody down from a ledge ({(g.players[f].pos - g.players[0].pos).Len:0.0} away)");
        g.players[f].hp = 100; g = Room(new V2(48, 20.2f), near); f = Foe(g); for (int k = 0; k < g.terrain.dens.Length; k++) { float x = k % Terrain.NX * Terrain.Cell, y = k / Terrain.NX * Terrain.Cell; if (x > 46 && y < 24) g.terrain.dens[k] = 255; } g.players[0].pos = new V2(46.8f, 24.2f); for (int i = 0; i < 20; i++) g.Step();
        to = g.players[f].Center - GrokRules.Hand(g.players[0]); Do(g, Btn.Skill1, to.Angle, 90); Check(g.players[f].pos.y > 23.5f, $"and up over the edge ({(g.players[f].pos - g.players[0].pos).Len:0.0} away)");

        // the stench
        float Both(int ticks, float gapx, out float self) { g = Room(near, new V2(40 + gapx, 20.2f)); f = Foe(g); Do(g, Btn.Skill2, 0, 1); for (int i = 1; i < ticks; i++) g.Step(); self = 100 - g.players[0].hp; return 100 - g.players[f].hp; }
        float t = Both(120, 2, out float me); Check(t > 22 && t < 34 && me > 5 && me < t * 0.45f, $"two seconds of stench: {t:0} from the enemy beside him, {me:0} from himself"); Check(Both(120, 5, out _) == 0, "nothing further away");
        int cloud = Do(g, Btn.Skill2, 0, 1); Check(!g.players[0].reek, "a second press switches it off"); g.Step(); Do(g, Btn.Skill2, 0, 1); Check(g.players[0].reek, "and it can be switched on again at once"); float before = g.players[0].hp; Do(g, Btn.Skill2, 0, 60); Check(g.players[0].reek, "holding the button does not flicker");
        for (int i = 0; i < 60 * 40; i++) g.Step(); Check(g.players[0].alive && g.players[0].hp >= 0.9f, $"he cannot kill himself with it ({g.players[0].hp:0.0} left)");
        g = Room(near, new V2(42, 20.2f)); f = Foe(g); g.players[0].reek = true; g.terrain.Apply(new TerrainOp(OpKind.Foam, new V2(41, 21), 0.45f)); for (float y = 20; y < 30; y += 0.5f) g.terrain.Apply(new TerrainOp(OpKind.Foam, new V2(41.05f, y), 0.4f)); g.players[f].pos = new V2(42.4f, 20.2f); for (int i = 0; i < 60; i++) g.Step(); Check(g.players[f].hp == 100, "a wall stops the stench");
        g = Room(near, close); Do(g, Btn.Skill2, 0, 2); g.players[0].silence = 3; g.Step(); Check(!g.players[0].reek, "Doom switches it off"); Do(g, Btn.Skill2, 0, 3); Check(!g.players[0].reek, "and it cannot be switched on while silenced");

        // the feast
        g = Room(near, close); f = Foe(g); int held = 0; bool rot = false; g.inputs[f] = new PlayerInput { move = 100, buttons = Btn.Jump | Btn.Fire }; for (int i = 0; i < 110; i++) { g.inputs[0] = new PlayerInput { buttons = Btn.Skill3 | (i == 30 ? Btn.Skill2 : 0), move = -100 }; g.Step(); if (g.players[f].Held) held++; rot |= g.players[0].reek && g.players[0].maw > 0; }
        Check(held >= 88 && held <= 94, $"holds for {held / 60f:0.00} s"); Check(rot, "the stench can be switched on while he is eating"); Check(g.players[f].hp < 100 - GrokTune.BiteDamage * GrokTune.Bites + 1, $"bites and stench together take {100 - g.players[f].hp:0}");
        g = Room(near, close); f = Foe(g); float x0 = 0; Do(g, Btn.Skill3, 0, 100, Ev.Bite, 0, () => { if (g.players[0].maw > 0) x0 = Math.Max(x0, Math.Abs(g.players[0].pos.x - 40)); }); Check(Math.Abs(100 - g.players[f].hp - GrokTune.BiteDamage * GrokTune.Bites) < 0.5f && x0 < 0.3f, $"the feast alone takes {100 - g.players[f].hp:0}, Grok stands still");
        g = Room(near, far); int miss = Do(g, Btn.Skill3, 0, 100, Ev.BiteMiss); Check(miss == 1 && g.players[0].maw == 0, "nobody close: he snaps at the air once");
        g = Room(near, close); f = Foe(g); Do(g, Btn.Skill3, 0, 30); g.Damage(0, f, 500, default, Cause.Rocket); g.Step(); g.Step(); Check(!g.players[f].Held, "when Grok falls, the eaten one is free");
        g = Room(near, close); f = Foe(g); Do(g, Btn.Skill3, 0, 30); g.players[0].silence = 3; g.Step(); g.Step(); Check(!g.players[f].Held && g.players[0].maw == 0, "Doom breaks the feast");
        g = Room(near, far); f = Foe(g); int c1 = Do(g, Btn.Skill1, 0.02f, 45, Ev.HookHit), c2 = Do(g, Btn.Skill3, 0, 60, Ev.BiteGrab); Check(c1 == 1 && c2 == 1, "hook and feast in a row work");
        g = Room(near, close, true); f = Foe(g); for (int i = 0; i < 100; i++) { g.inputs[0] = new PlayerInput { buttons = Btn.Skill3 }; g.inputs[f] = new PlayerInput { buttons = Btn.Skill3, aim = 3.14f }; g.Step(); } for (int i = 0; i < 60; i++) g.Step(); int eating = 0; foreach (var q in g.players) if (q.maw > 0 || q.Held) eating++; Check(eating == 0, "two Groks at once do not lock each other");

        // the shotgun: a cone of scrap, strong close up, weak far away
        float Shot(float gapx, int rarity = 0, int shots = 1) { float sum = 0; for (int k = 0; k < shots; k++) { g = Room(near, new V2(40 + gapx, 20.2f)); f = Foe(g); g.players[0].weapon = (byte)rarity; g.players[0].shots = 9; for (int i = 0; i < k * 3; i++) g.Step(); Do(g, Btn.Fire, 0, 1); for (int i = 0; i < 40; i++) g.Step(); sum += 100 - g.players[f].hp; } return sum / shots; }
        float p1 = Shot(1.2f, 0, 8), p3 = Shot(3, 0, 8), p6 = Shot(6, 0, 8), p9 = Shot(9, 0, 8), p13 = Shot(13, 0, 8); Check(p1 > 40 && p1 < 55 && p1 > p3 && p3 > p6 * 1.4f && p6 > p9 * 1.5f && p9 > 0 && p13 == 0, $"the shotgun takes {p1:0} at arm's length, {p3:0} from 3, {p6:0} from 6, {p9:0.0} from 9 and {p13:0} from 13 units"); Check(Shot(1.2f, 3) > p1 * 1.5f, "a legendary one takes more");
        g = Room(near, far); Do(g, Btn.Fire, 0, 1); Check(g.scrap.Count == 1 && g.rockets.Count == 0, "one shot, no rocket"); g.Step(); g.Step(); var fan = new List<float>(); for (int q = 0; q < g.scrap[0].Pieces; q++) fan.Add(g.scrap[0].At(q, 0.2f).y); fan.Sort(); Check(fan.Count == 9 && fan[8] - fan[0] > 1.6f, $"nine pieces spread over {fan[8] - fan[0]:0.0} units"); 
        g = Room(near, new V2(42, 20.2f)); f = Foe(g); mate = 3 - f; g.players[mate].pos = new V2(41.4f, 20.2f); Do(g, Btn.Fire, 0, 1); for (int i = 0; i < 30; i++) g.Step(); Check(g.players[mate].hp == 100 && g.players[f].hp < 70, "it does not hurt a team mate");
        g = Room(near, new V2(42, 20.2f)); f = Foe(g); int wounds = Do(g, Btn.Fire, 0, 1, Ev.Hurt); for (int i = 0; i < 30; i++) { g.Step(); foreach (var e in g.events) if (e.type == Ev.Hurt) wounds++; } Check(wounds >= 1 && wounds <= 3, $"one shot is {wounds} wounds and not nine");
        g = Room(near, new V2(44, 20.2f)); f = Foe(g); for (float y = 20; y < 24; y += 0.4f) g.terrain.Apply(new TerrainOp(OpKind.Foam, new V2(42, y), 0.7f)); int full = 0; foreach (var d in g.terrain.dens) if (d >= 128) full++; Do(g, Btn.Fire, 0.05f, 1); for (int i = 0; i < 30; i++) g.Step(); int rest = 0; foreach (var d in g.terrain.dens) if (d >= 128) rest++; float dug = (full - rest) * Terrain.Cell * Terrain.Cell; Check(g.players[f].hp == 100 && dug > 0.8f, $"a wall stops the scrap, which digs {dug:0.0} square units");
        g = Room(near, far); Do(g, Btn.Fire, 0, 300, Ev.Scrap); int fired = Do(g, Btn.Fire, 0, 240, Ev.Scrap); Check(fired >= 4 && fired <= 5, $"{fired} shots in four seconds"); Do(g, Btn.Skill1 | Btn.Fire, 0, 1); int busy = Do(g, Btn.Fire, 0, 20, Ev.Scrap); Check(busy == 0 && g.players[0].hook != 0, "no shooting while the hook is out");
        {   // the same picture on a guest's screen
            g = Room(near, far); Do(g, Btn.Fire, 0.4f, 1); g.Step(); g.Step(); var m2 = new MemoryStream(); var w2 = new BinaryWriter(m2); new GrokThings().Write(w2, g, 0); w2.Flush(); m2.Position = 0; var s2 = new Snapshot(); new GrokThings().Read(new BinaryReader(m2), s2); var x = g.scrap[0]; bool same = s2.scrap.Count == 1 && s2.scrap[0].left == x.left && Math.Abs(s2.scrap[0].age - x.age) < 0.002f;
            for (int q = 0; same && q < x.Pieces; q++) same = (s2.scrap[0].At(q, 0.2f) - x.At(q, 0.2f)).Len < 0.03f && s2.scrap[0].Kind(q) == x.Kind(q); Check(same && m2.Position == m2.Length, "guests see every nail in the same place");
        }

        // over the wire, exactly
        g = Room(near, far); g.players[0].reek = true; g.players[0].maw = 1.23f; g.players[0].prey = 2; Do(g, Btn.Skill1, 0.02f, 4); g.players[0].hook = 2; var ms = new MemoryStream(); var bw = new BinaryWriter(ms); new GrokThings().Write(bw, g, 0); g.players[0].maw = 1.23f; GrokRules.Def.rules.Write(bw, g.players[0], true); bw.Flush(); ms.Position = 0; var br = new BinaryReader(ms); var sn = new Snapshot(); new GrokThings().Read(br, sn); var back = new PlayerState(); GrokRules.Def.rules.Read(br, ref back, true);
        Check(ms.Position == ms.Length && back.reek && back.maw == 1.23f && back.hook == 2 && sn.hooks.Count == g.hooks.Count, "his state goes over the network unchanged");

        // bots
        for (uint m = 1; m <= 4; m++)
        {
            var w = new World(Cast(m > 2), m); int n = 0, stuck = 0, inside = 0; float on = 0; var c = new SortedDictionary<string, int>(); void Add(string k) { c.TryGetValue(k, out int v); c[k] = v + 1; } double worst = 0; var sw = System.Diagnostics.Stopwatch.StartNew();
            while (w.phase != Phase.Ended && n++ < 60 * 400)
            {
                double s = sw.Elapsed.TotalMilliseconds; w.Step(); worst = Math.Max(worst, sw.Elapsed.TotalMilliseconds - s); if (w.players[0].reek) on += Tune.Dt; foreach (var e in w.events) { if (e.type >= Ev.HookThrow && e.type <= Ev.BiteMiss) Add(e.type.ToString()); if (e.type == Ev.Kill && (e.kind >= (int)Cause.Hook && e.kind <= (int)Cause.Bite)) Add("kill:" + (Cause)e.kind + (e.a < 0 || e.a == e.b ? "(self)" : "")); }
                foreach (var q in w.players) { if (q.alive && Movement.Overlaps(w.terrain, q.pos.x, q.pos.y)) inside++; if (q.alive && q.hook != 0 && !w.hooks.Exists(h => w.players[h.owner].hook == q.hook)) stuck++; }
            }
            Console.WriteLine($"  match {m}: {w.score[0]}:{w.score[1]} in {w.time:0}s, stench of the first {on:0}s, tick avg {sw.Elapsed.TotalMilliseconds / n:0.000} worst {worst:0.0} ms | " + string.Join(", ", System.Linq.Enumerable.Select(c, k => k.Key + "=" + k.Value)));
            Check(w.phase == Phase.Ended && stuck == 0 && inside < 60, $"the match ends, no hook is lost, nobody is left in the ground ({inside} ticks touching)"); Check(c.ContainsKey("HookHit") && c.ContainsKey("BiteGrab") && c.ContainsKey("RotOn"), "bots use all three skills");
        }
    }
}
