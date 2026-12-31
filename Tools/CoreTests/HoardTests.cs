using System;
using System.Collections.Generic;
using System.IO;
using Wyrwa;

static partial class Program
{
    /// <summary>The smith has just been beaten by player 0. Even players are of team 0; everybody else is far away.</summary>
    static World Beaten(int each = 2, byte hero = 0, Duo duo = null)
    {
        var w = Smithy(true, each, hero); w.duo = duo; w.Damage(Smi, 0, 99999, default, Cause.Slam); return w;
    }
    static void HRun(World w, float s, Action<World> on = null) { for (int n = 0; n < s * 60; n++) { w.Step(); on?.Invoke(w); } }
    /// <summary>Presses Down once and lets go.</summary>
    static void HKnock(World w, int i) { w.inputs[i] = new PlayerInput { seq = w.tick + 1, buttons = Btn.Down }; for (int n = 0; n < 3; n++) w.Step(); w.inputs[i] = new PlayerInput { seq = w.tick + 2 }; w.Step(); }
    static void HIn(World w, int i) { SPut(w, i, HoardTune.Mid + (i % 3 - 1) * .8f); HRun(w, .1f); HKnock(w, i); }

    static void Hero_hoard()
    {
        Console.WriteLine("hoard");
        var t = MapBuilder.Build(out var map); bool room = true, shell = true;
        for (float x = HoardTune.X0 + 3.2f; x < HoardTune.X1 - 3.2f; x += .25f) for (float y = HoardTune.Floor + .2f; y < HoardTune.Ceiling - .2f; y += .25f) room &= !t.Solid(x, y);
        for (float x = HoardTune.X0 - 4; x < HoardTune.X1 + 4; x += .25f) for (float d = .4f; d < 2.8f; d += .25f) shell &= t.SolidMetal(x, HoardTune.Floor - d) && t.SolidMetal(x, HoardTune.Ceiling + d); for (float y = HoardTune.Floor; y < HoardTune.Ceiling; y += .25f) for (float d = .4f; d < 6; d += .25f) shell &= t.SolidMetal(HoardTune.X0 - d, y) && t.SolidMetal(HoardTune.X1 + d, y);
        Check(room, $"the vault is an empty room of {HoardTune.X1 - HoardTune.X0:0} x {HoardTune.Ceiling - HoardTune.Floor:0.0}"); Check(shell, "with iron all around");
        int over = 0; for (float x = 1; x < Terrain.Width; x += .5f) for (float y = 65; y < 73; y += .5f) if (t.Solid(x, y)) over++; Check(over == 0, "nothing hangs between the sky and the vault"); MapBuilder.BuildCastles(out var cm); Check(!MapBuilder.BuildCastles(out cm).Solid(HoardTune.Mid, HoardTune.Floor - 1), "the castles have none");
        { uint h = t.Hash(); for (int k = 0; k < 60; k++) { t.Apply(new TerrainOp(OpKind.Carve, new V2(HoardTune.X0 + k * .25f, HoardTune.Floor + k % 7), 3)); } Check(t.Hash() == h, "no explosion scratches it"); }

        // the door
        {
            var w = Smithy(); HIn(w, 0); Check(!w.hoardOpen && !w.players[0].InHoard, "while the smith lives his door is shut");
            w = Smithy(false); SPut(w, 0, HoardTune.Mid); HRun(w, .1f); HKnock(w, 0); Check(!w.players[0].InHoard, "also before he comes for the first time");
            w = Beaten(); bool told = w.events.Exists(e => e.type == Ev.HoardOpen); Check(told && w.hoardOpen, "it opens when he is beaten"); SPut(w, 2, 50); HRun(w, .1f); HKnock(w, 2); Check(!w.players[2].InHoard, "but only for those who stand in front of it");
            SPut(w, 0, HoardTune.Mid + 1); w.players[0].pos.y = 6; w.inputs[0] = new PlayerInput { seq = 1, buttons = Btn.Down }; HRun(w, .6f); Check(!w.players[0].InHoard, "falling fast in front of it is not going in"); w.inputs[0] = default; w.Step(); HKnock(w, 0); var p = w.players[0];
            Check(p.InHoard && !Movement.Overlaps(w.terrain, p.pos.x, p.pos.y) && Math.Abs(p.pos.y - HoardTune.Floor) < .2f && p.shield > .5f, $"Down takes him in ({p.pos.x:0.0}, {p.pos.y:0.0}), safe for a moment"); HRun(w, .3f); float x = w.players[0].pos.x; HRun(w, .5f); HKnock(w, 0); Check(!w.players[0].InHoard && w.players[0].pos.y < 5 && Math.Abs(w.players[0].pos.x - x) < .3f, "and out again by the same door");
            HRun(w, .6f); HKnock(w, 0); w.inputs[0] = new PlayerInput { seq = 9, buttons = Btn.Jump, move = 100 }; HRun(w, 3); w.inputs[0] = new PlayerInput { seq = 10, buttons = Btn.Jump, move = -100 }; HRun(w, 3); p = w.players[0]; Check(p.InHoard && p.pos.x > HoardTune.X0 && p.pos.x < HoardTune.X1 && p.pos.y < HoardTune.Ceiling, "there is no other way out");
        }
        // looting
        {
            var w = Beaten(); HIn(w, 0); float t0 = w.time, done = -1; w.players[0].hp = 20; w.players[2].hp = 31; w.players[2].cd1 = w.players[2].cd3 = 9; w.players[0].cd2 = 9; w.players[1].hp = 40; w.players[1].cd1 = 20; int kills = w.players[0].kills, s0 = w.score[0]; GameEvent got = default, shut = default;
            HRun(w, HoardTune.Loot + 1, q => { foreach (var e in q.events) { if (e.type == Ev.HoardLooted) { got = e; done = q.time; Check(q.players[2].hp == 100 && q.players[2].cd1 == 0 && q.players[2].cd3 == 0 && q.players[0].hp == 100 && q.players[0].cd2 == 0, "his team is healed and has every skill ready"); } if (e.type == Ev.HoardShut) shut = e; } });
            Check(Math.Abs(done - t0 - HoardTune.Loot) < .2f && got.a == 0 && got.b == 0, $"alone in there he has looted it after {done - t0:0.0} s"); Check(w.players[1].hp == 40 && w.players[1].cd1 > 5, "the others get nothing"); Check(w.score[0] == s0 && w.players[0].kills == kills, "and no points for it");
            Check(!w.hoardOpen && shut.kind == 1 && !w.players[0].InHoard && w.players[0].pos.y < 5, "then it is shut and he stands in the hall"); Check(w.players[0].Golden && w.players[0].weapon == Weapons.Versions - 1 && !w.players[2].Golden, "he alone has the golden weapon"); HIn(w, 0); Check(!w.players[0].InHoard, "one cannot go in twice");
            w.players[0].shield = 0; w.inputs[0] = new PlayerInput { seq = 99, buttons = Btn.Fire }; int shots = 0; HRun(w, 60, q => { q.players[0].pos = new V2(5, 55.2f); q.players[0].hp = 100; q.players[1].pos = new V2(100, 55); foreach (var e in q.events) if (e.type == Ev.TridentThrow) shots++; }); Check(shots > 40 && w.players[0].Golden, $"it does not run out ({shots} shots)");
            w.players[0].shield = 0; w.Damage(0, 1, 500, default, Cause.Slam); HRun(w, Tune.RespawnTime + .5f); Check(w.players[0].alive && !w.players[0].Golden && w.players[0].weapon == 0, "death takes it");
        }
        // with somebody else in there
        {
            var w = Beaten(); HIn(w, 0); HRun(w, 4); float had = w.hoardTime; HIn(w, 1); HRun(w, 3); Check(w.hoardHeld && Math.Abs(w.hoardTime - had) < .3f && w.hoardTeam == 0, $"an enemy in there stops the time ({had:0.0}, {w.hoardTime:0.0})"); w.players[1].shield = 0; w.Damage(1, 0, 500, default, Cause.Slam); HRun(w, 1); Check(!w.hoardHeld && w.hoardTime > had + .7f, "without him it goes on");
            HIn(w, 1); HRun(w, .5f); w.players[0].shield = 0; w.Damage(0, 1, 500, default, Cause.Slam); HRun(w, 1); Check(w.hoardTeam == 1 && w.hoardTime > .5f && w.hoardTime < 1.3f, "the other team starts from nothing"); HRun(w, 2); HKnock(w, 1); had = w.hoardTime; HRun(w, .5f); Check(w.hoardTime < had && w.hoardTime > 0, "nobody there: it runs back"); HRun(w, 4); Check(w.hoardTime == 0 && w.hoardTeam == -1, "to nothing");
            HIn(w, 0); HRun(w, 2); HIn(w, 2); HRun(w, HoardTune.Loot); Check(w.players[0].Golden && !w.players[2].Golden, "of two friends the one who was there longer gets the weapon"); Check(w.players[0].pos.y < 5 && w.players[2].pos.y < 5 && Math.Abs(w.players[0].pos.x - w.players[2].pos.x) > .8f, "and they come out next to each other");
        }
        {
            var w = Beaten(); HRun(w, SmithTune.Back - 5); HIn(w, 0); HIn(w, 1); GameEvent shut = default; HRun(w, 5.5f, q => { foreach (var e in q.events) if (e.type == Ev.HoardShut) shut = e; }); Check(w.players[Smi].alive && !w.hoardOpen && shut.type == Ev.HoardShut && shut.kind == 0, "when the smith is back the vault is shut"); bool far = true; for (int i = 0; i < 2; i++) far &= !w.players[i].InHoard && Math.Abs(w.players[i].pos.x - w.players[Smi].pos.x) > 4 && w.players[i].alive; Check(far, "and everybody is put out, not under his hammer"); Check(!w.players[0].Golden && !w.players[1].Golden, "with nothing");
            w.Damage(Smi, 0, 0, default, Cause.Slam); HRun(w, 3); w.Damage(Smi, 0, 99999, default, Cause.Slam); Check(w.hoardOpen && w.hoardTime == 0, "beaten again he opens it again");
        }
        {   // two people at one screen
            var w = Beaten(2, 0, new Duo(0, 2)); SPut(w, 2, 44); HIn(w, 0); Check(w.players[0].InHoard && w.players[2].InHoard && Math.Abs(w.players[0].pos.x - w.players[2].pos.x) > .7f, "two at one screen go in together"); HRun(w, 3); Check(w.players[0].InHoard && w.duo.hops == 0, "and stay"); HIn(w, 1); HRun(w, .5f); w.players[2].shield = 0; w.Damage(2, 1, 500, default, Cause.Slam); HRun(w, Tune.RespawnTime + .3f); Check(w.players[2].alive && w.players[2].InHoard, "whoever falls comes back to the other one"); HRun(w, .5f); SPut(w, 2, HoardTune.Mid, HoardTune.Floor + .1f); HRun(w, .5f); HKnock(w, 2); Check(!w.players[2].InHoard && !w.players[0].InHoard, "and they leave together");
        }
        // every hero fights in there with attack and skills, and nothing gets out
        for (byte h = 0; h < Heroes.All.Length; h++)
        {
            if (Heroes.All[h].boss) continue; var w = Beaten(2, h); HIn(w, 0); HIn(w, 1); float dealt = 0; bool ok = true; var r = new Rng(h + 5u);
            for (int n = 0; n < 60 * 25; n++) { w.smithIn = 40; for (int i = 0; i < 2; i++) { ref var p = ref w.players[i]; if (!p.alive) { p.respawn = 9; continue; } var d = w.players[1 - i].Center - p.Center; w.inputs[i] = new PlayerInput { seq = w.tick, aim = d.Angle, move = (sbyte)((n / 40 + i) % 3 * 100 - 100), buttons = (n % 5 < 3 ? Btn.Fire : Btn.None) | (n % 50 < 5 ? Heroes.Button(n / 50 % 3) : Btn.None) | (n % 37 < 9 ? Btn.Jump : Btn.None) }; } float was = w.players[1].hp; w.Step(); if (w.players[1].hp < was) dealt += was - w.players[1].hp; for (int i = 0; i < 2; i++) { ref var p = ref w.players[i]; if (p.alive) { ok &= p.InHoard && p.pos.x > HoardTune.X0 && p.pos.x < HoardTune.X1 && p.pos.y > HoardTune.Floor - .3f && p.pos.y < HoardTune.Ceiling; p.hp = 100; } } }
            Check(ok && dealt > 60, $"{Heroes.All[h].name}: {dealt:0} harm in 25 s, nobody left the room");
        }
        {   // how strong the golden weapon is, on somebody who stands still
            string s = ""; bool strong = true; for (byte h = 0; h < Heroes.All.Length; h++)
            {
                if (Heroes.All[h].boss) continue; var sum = new float[2]; for (int g = 0; g < 2; g++) { var w = Smithy(false, 2, h); w.smithIn = 999; for (int n = 0; n < 600; n++) { ref var p = ref w.players[0]; ref var q = ref w.players[1]; p.pos = new V2(50, 4.05f); q.pos = new V2(h == 4 ? 51.6f : 53.5f, 4.05f); p.vel = q.vel = default; q.stun = 0; p.hp = 100; q.shield = p.shield = 0; if (g == 1) { p.weapon = 3; p.shots = HoardTune.Endless; } q.hp = 100; w.inputs[0] = new PlayerInput { seq = w.tick, aim = (q.Center - p.Center).Angle, buttons = Btn.Fire }; w.Step(); sum[g] += 100 - w.players[1].hp; if (!w.players[1].alive) SPut(w, 1, 53); } }
                s += $" {Heroes.All[h].name} {sum[1] / Math.Max(1, sum[0]):0.0}"; strong &= sum[1] > sum[0] * 1.4f;
            }
            Check(strong, "times as much harm with the golden weapon:" + s);
        }
        {   // the network
            Snapshot Sent(World g) { var ms = new MemoryStream(); Snapshot.Write(new BinaryWriter(ms), g, 0); ms.Position = 0; var q = Snapshot.Read(new BinaryReader(ms)); if (ms.Position != ms.Length) q.hoard.team = 9; return q; }
            var w = Smithy(); var a = Sent(w).hoard; Check(!a.open && a.team == -1, "a guest knows that the vault is shut"); w = Beaten(); HIn(w, 0); HRun(w, 3); a = Sent(w).hoard; Check(a.open && !a.held && a.team == 0 && Math.Abs(a.time - w.hoardTime) < .05f, $"who is looting and for how long ({a.time:0.00})"); HIn(w, 1); HRun(w, .2f); Check(Sent(w).hoard.held, "that both teams are in there"); HKnock(w, 1); w.players[1].pos.y = 55; HRun(w, 9); var p = Sent(w).players[0]; Check(p.Golden && p.weapon == 3, "and who has the golden weapon");
        }
        HoardMatches(bosses ? 16 : 4);
    }

    /// <summary>Whole matches of bots: do they use it at all.</summary>
    static void HoardMatches(int matches)
    {
        int down = 0, inside = 0, looted = 0, late = 0, held = 0; float gold = 0, wait = 0, open = 0; bool ok = true;
        for (int m = 0; m < matches; m++)
        {
            var l = new List<PlayerSetup>(); var cast = Heroes.Cast((uint)m + 5); for (int i = 0; i < 8; i++) l.Add(new PlayerSetup { bot = true, team = (byte)(i % 2), hero = cast[i % cast.Length], name = "B" + i }); var w = new World(l, (uint)m * 77 + 3); w.timer = 0; bool was = false;
            for (int n = 0; n < 60 * 330 && w.phase != Phase.Ended; n++)
            {
                w.Step(); if (w.players[Smi].alive && w.players[Smi].does != SmithDoes.Arrive && w.time % 90 < .02f) w.Damage(Smi, 0, 9999, default, Cause.Slam);      // so that there is something to see
                foreach (var e in w.events) { if (e.type == Ev.HoardOpen) { down++; open = w.time; } if (e.type == Ev.HoardIn) inside++; if (e.type == Ev.HoardLooted) { looted++; wait += w.time - open; } if (e.type == Ev.HoardShut && e.kind == 0 && w.phase == Phase.Playing) late++; } if (w.hoardHeld && !was) held++; was = w.hoardHeld;
                for (int i = 0; i < 8; i++) { if (w.players[i].alive && w.players[i].Golden) gold += Tune.Dt; ok &= w.players[i].pos.y < 71 || w.hoardOpen || !w.players[i].alive; }
            }
            ok &= w.phase == Phase.Ended;
        }
        Check(ok && looted > 0, $"{matches} matches of eight bots: opened {down} times, {inside} went in, both teams at once {held} times, looted {looted} times after {wait / Math.Max(1, looted):0} s, missed {late}, the golden weapon lasted {gold / Math.Max(1, looted):0} s");
    }
}
