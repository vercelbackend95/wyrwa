using System;
using System.Collections.Generic;
using System.IO;
using Wyrwa;

static partial class Program
{
    const int Smi = SmithTune.Seat;
    /// <summary>A running deathmatch in which nobody does anything by himself, with the smith there and awake.</summary>
    static World Smithy(bool awake = true, int each = 2, byte hero = 0, uint seed = 11)
    {
        var l = new List<PlayerSetup>(); for (int i = 0; i < each * 2; i++) l.Add(new PlayerSetup { team = (byte)(i % 2), hero = hero, name = "P" + i });
        var w = new World(l, seed); w.timer = 0; while (w.phase != Phase.Playing) { w.Step(); if (w.phase == Phase.DropIn) w.timer = Math.Min(w.timer, 0); }
        for (int i = 0; i < l.Count; i++) { w.players[i].pos = new V2(4 + i, 55.2f); w.players[i].vel = default; w.players[i].shield = 0; }
        if (awake) { w.SmithNow(); for (int n = 0; n < 150; n++) w.Step(); } return w;
    }
    static void SPut(World w, int i, float x, float y = 4) { ref var p = ref w.players[i]; p.alive = true; p.pos = new V2(x, y); p.vel = default; p.shield = 0; p.stun = 0; p.hp = 100; }

    static void Hero_smith()
    {
        Console.WriteLine("smith");
        Check(Heroes.All[SmithRules.Number].boss && Heroes.Playable(SmithRules.Number) == 0 && Heroes.Playable(Heroes.All.Length) == 0 && Heroes.Playable(2) == 2, "he is in the list of heroes, but nobody can choose him");
        bool cast = true; for (uint s = 1; s < 200; s++) { var c = Heroes.Cast(s); cast &= c.Length == Heroes.All.Length - 1 && Array.IndexOf(c, SmithRules.Number) < 0 && new HashSet<byte>(c).Count == c.Length; } Check(cast, "no bot is given him either, and everybody else is dealt once");
        { var w = Smithy(false); w.Choose(0, SmithRules.Number); w.players[0].hp = 1; w.Damage(0, 1, 50, default, Cause.Slam); for (int n = 0; n < 300; n++) w.Step(); Check(w.players[0].hero == 0, "asking for him over the network changes nothing"); }

        // the hall
        var t = MapBuilder.Build(out var map); bool free = true, sure = true; for (float x = map.hall[0] + .5f; x < map.hall[2] - .5f; x += .25f) { for (float y = 4.3f; y < 4 + SmithTune.High + .6f; y += .25f) free &= !t.Solid(x, y); sure &= t.SolidMetal(x, 3.7f) && t.SolidMetal(x, 2.2f); }
        Check(free, "his hall has room for him everywhere"); Check(sure, "its floor is iron from end to end");
        bool even = true; for (int y = 0; y < Terrain.NY; y++) for (int x = 0; x < Terrain.NX; x++) { int a = Terrain.Idx(x, y), b = Terrain.Idx(Terrain.NX - 1 - x, y); even &= t.dens[a] == t.dens[b] && t.mat[a] == t.mat[b] && map.keep[a] == map.keep[b]; } Check(even, "the map is still the same for both teams");
        MapBuilder.BuildCastles(out var castles); Check(castles.hall == null && !new World(Four(), 3, null, 1, Arenas.Castles).hasSmith, "there is no smith in the castles");
        { var w = Smithy(false); int inside = 0; for (int n = 0; n < 60; n++) { w.players[0].hp = 1; w.Damage(0, 1, 50, default, Cause.Slam); w.players[0].respawn = 0; w.Step(); var p = w.players[0].pos; if (p.x > map.hall[0] && p.x < map.hall[2] && p.y < 13) inside++; } Check(inside == 0, "nobody starts a life in front of his hammer"); }

        // when he comes
        {
            var w = Smithy(false); float t0 = w.time; int came = -1, n = 0; Check(w.hasSmith && !w.players[Smi].alive && w.smithIn > SmithTune.First - 1, "the match starts without him, and the time until he comes is known");
            for (; n < 60 * 40 && came < 0; n++) { w.Step(); foreach (var e in w.events) if (e.type == Ev.SmithIn) came = n; } Check(Math.Abs(came / 60f - SmithTune.First) < .5f && w.players[Smi].alive && w.smithIn == 0, $"he comes after {came / 60f:0.0} s");
            float full = w.players[Smi].fullHp; Check(full == SmithTune.Hp + 4 * SmithTune.HpEach && w.players[Smi].hp == full, $"with {full:0} health for four people"); w.Damage(Smi, 0, 60, default, Cause.Slam); Check(w.players[Smi].hp == full, "nothing hurts him while he arrives"); for (int k = 0; k < 130; k++) w.Step();
            int s0 = w.score[0], s1 = w.score[1], k0 = w.players[1].kills; w.Damage(Smi, 0, full - 10, default, Cause.Trident); GameEvent down = default; w.Damage(Smi, 1, 20, default, Cause.Trident); foreach (var e in w.events) if (e.type == Ev.SmithDown) down = e; bool kill = w.events.Exists(e => e.type == Ev.Kill);
            Check(down.type == Ev.SmithDown && down.a == 1 && down.b == 1 && !w.players[Smi].alive, "whoever gives him the last blow beats him for his team"); Check(!kill && w.score[0] == s0 && w.score[1] == s1 && w.players[1].kills == k0, "that is no elimination and no point");
            int back = -1; for (n = 0; n < 60 * 70 && back < 0; n++) { w.Step(); foreach (var e in w.events) if (e.type == Ev.SmithIn) back = n; } Check(Math.Abs(back / 60f - SmithTune.Back) < .5f, $"he is back after {back / 60f:0.0} s"); Check(w.players[Smi].hp == full, "as strong as before");
        }
        // what he does
        {
            var w = Smithy(); for (int n = 0; n < 400; n++) w.Step(); Check(w.players[Smi].does == SmithDoes.Forge && Math.Abs(w.players[Smi].pos.x - map.anvil.x) < .2f, "alone he works at his anvil");
            SPut(w, 0, 60); float hp = 100; int raise = -1, blow = -1, s0 = w.score[0], s1 = w.score[1], n1 = 0; bool killed = false; for (; n1 < 900 && !killed; n1++) { ref var p = ref w.players[0]; p.pos.x = 60; w.Step(); foreach (var e in w.events) { if (e.type == Ev.SmithRaise && raise < 0) raise = n1; if (e.type == Ev.SmithBlow && blow < 0) blow = n1; if (e.type == Ev.Kill && e.b == 0 && e.a == Smi) killed = true; } hp = Math.Min(hp, p.hp); }
            Check(raise >= 0 && blow - raise > 35, $"he raises the hammer {(blow - raise) / 60f:0.00} s before it falls"); Check(killed, $"whoever stands still is dead after {n1 / 60f:0.0} s"); Check(w.score[0] == s0 && w.score[1] == s1, "and that is a point for nobody");
        }
        {
            var w = Smithy(); SPut(w, 0, w.players[Smi].pos.x + 2.4f); bool hurt = false; for (int n = 0; n < 200 && !hurt; n++) { w.Step(); ref var b = ref w.players[Smi]; ref var p = ref w.players[0]; if (b.does == SmithDoes.Blow && b.doesT < SmithTune.BlowWind) p.pos.x = b.pos.x - b.facing * 2.6f; if (w.quakes.Count > 0) { p.pos.y = 6; p.vel = default; } hurt = p.hp < 100; if (b.does == SmithDoes.Walk && n > 60 && w.quakes.Count == 0 && b.doesT > .1f) break; } Check(!hurt, "who steps behind him and jumps is not hurt by the hammer");
            SPut(w, 0, 66); int thrown = 0, burst = 0; for (int n = 0; n < 500 && burst < 3; n++) { SPut(w, 0, 66, 4); w.players[Smi].pos.x = 54; w.Step(); foreach (var e in w.events) { if (e.type == Ev.SmithThrow) thrown++; if (e.type == Ev.SmithBurst) burst++; } } Check(thrown >= 3 && burst >= 3, $"from afar he throws ingots ({thrown}, {burst} burst)");
            uint h = w.terrain.Hash(); for (int n = 0; n < 600; n++) { SPut(w, 0, 66, 4); w.Step(); } Check(w.terrain.Hash() == h, "and never breaks his own hall");
        }
        // what one can do to him
        {
            var w = Smithy(); float x = w.players[Smi].pos.x; Check(!w.Hold(Smi, 0, 1) && !w.DragTo(Smi, 0, new V2(40, 4), 20, 1), "nobody can hold or drag him"); w.Explode(new V2(x + 1, 5), 2, 30, 30, 0, Cause.Bomb); Check(w.players[Smi].hp < w.players[Smi].fullHp && w.players[Smi].vel.y == 0, "an explosion hurts him and does not move him");
            float hp = w.players[Smi].hp; w.Explode(new V2(x, 4 + SmithTune.High), 1, 30, 0, 0, Cause.Bomb); Check(hp - w.players[Smi].hp > 25, "also one at his head"); hp = w.players[Smi].hp; for (int n = 0; n < 60 * 12; n++) w.Step(); Check(w.players[Smi].hp > hp, "left alone he mends");
            for (int i = 0; i < 4; i++) w.players[i].pos = new V2(4 + i, 55.2f); w.crates.Clear(); w.crates.Add(new Crate { id = 1, pos = w.players[Smi].pos + new V2(0, 1), content = CrateContent.Medkit, revealed = true, age = 1 }); for (int n = 0; n < 30; n++) w.Step(); Check(w.crates.Exists(c => c.id == 1), "he does not open crates");
        }
        for (byte h = 0; h < Heroes.All.Length; h++)
        {   // every hero's own attack and every skill, straight at him
            if (Heroes.All[h].boss) continue; float worst = 1e9f; string s = "";
            for (int b = 0; b < 4; b++)
            {
                var w = Smithy(true, 2, h); float dealt = 0; ref var boss = ref w.players[Smi]; for (int n = 0; n < 240; n++) { if (!w.players[0].alive) SPut(w, 0, boss.pos.x - 2.2f); ref var p = ref w.players[0]; p.hp = 100; if (n < 2 || Math.Abs(p.pos.x - boss.pos.x) > 6) { p.pos = new V2(boss.pos.x - 2.2f, 4); p.vel = default; } float was = boss.hp; var to = boss.Near(p.Center) - p.Center; w.inputs[0] = new PlayerInput { seq = (uint)n + 1, aim = to.Angle, buttons = b == 0 ? Btn.Fire : n % 20 < 3 ? Heroes.Button(b - 1) : Btn.None }; w.Step(); if (boss.hp < was) dealt += was - boss.hp; }
                s += $" {dealt:0}"; if (b == 0) worst = Math.Min(worst, dealt);
            }
            Check(worst > 40, $"{Heroes.All[h].name}: attack and skills in 4 s:{s}");
        }
        // the network
        {
            var w = Smithy(); SPut(w, 0, 66); for (int n = 0; n < 40; n++) w.Step(); w.Damage(Smi, 0, 123, default, Cause.Slam); w.ingots.Add(new Ingot { id = 9, pos = new V2(50, 6), vel = new V2(3, 4) }); var ms = new MemoryStream(); Snapshot.Write(new BinaryWriter(ms), w, 0); ms.Position = 0; var q = Snapshot.Read(new BinaryReader(ms)); ref var a = ref w.players[Smi]; ref var c = ref q.players[Smi];
            Check(ms.Position == ms.Length && c.used && c.alive && c.team == SmithTune.Team && c.hero == a.hero && Math.Abs(c.hp - a.hp) <= 1 && c.fullHp == a.fullHp && c.does == a.does && Math.Abs(c.doesT - a.doesT) < .01f && c.pos.x == a.pos.x, "a guest gets him with his team, health and what he is doing"); Check(q.hasSmith && q.ingots.Count == w.ingots.Count && Math.Abs(q.ingots[q.ingots.Count - 1].pos.x - 50) < .1f && ms.Length < 1100, $"and his ingots ({ms.Length} bytes)");
            w.Damage(Smi, 0, 9999, default, Cause.Slam); for (int n = 0; n < 60; n++) w.Step(); ms = new MemoryStream(); Snapshot.Write(new BinaryWriter(ms), w, 0); ms.Position = 0; q = Snapshot.Read(new BinaryReader(ms)); Check(!q.players[Smi].alive && Math.Abs(q.smithIn - w.smithIn) < .05f && q.smithIn > SmithTune.Back - 3, "and the time until he is back");
        }
        if (bosses) SmithMatches(); else SmithMatches(4);
    }
    static bool bosses;
    /// <summary>Whole matches of bots, to see how much room he takes in them.</summary>
    static void SmithMatches(int matches = 16)
    {
        float down = 0, came = 0, byHim = 0, kills = 0, life = 0, sum = 0; var sw = System.Diagnostics.Stopwatch.StartNew(); bool ok = true;
        for (int m = 0; m < matches; m++)
        {
            var l = new List<PlayerSetup>(); var cast = Heroes.Cast((uint)m + 5); for (int i = 0; i < 8; i++) l.Add(new PlayerSetup { bot = true, team = (byte)(i % 2), hero = cast[i % cast.Length], name = "B" + i }); var w = new World(l, (uint)m * 77 + 3); w.timer = 0; float born = 0;
            for (int n = 0; n < 60 * 330 && w.phase != Phase.Ended; n++) { w.Step(); foreach (var e in w.events) { if (e.type == Ev.SmithIn) { came++; born = w.time; } if (e.type == Ev.SmithDown) { down++; life += w.time - born; } if (e.type == Ev.Kill) { kills++; if (e.a == Smi) byHim++; } } ref var b = ref w.players[Smi]; ok &= !b.alive || b.pos.x > 42 && b.pos.x < 70 && b.pos.y == w.map.anvil.y; } sum += w.score[0] + w.score[1]; ok &= w.phase == Phase.Ended;
        }
        Check(ok, $"{matches} matches of eight bots: he came {came / matches:0.0} times, was beaten {down / matches:0.0} times after {life / Math.Max(1, down):0} s, {byHim / matches:0.0} of {kills / matches:0.0} deaths were his, {sum / matches:0.0} points ({sw.Elapsed.TotalSeconds:0} s)");
    }
}
