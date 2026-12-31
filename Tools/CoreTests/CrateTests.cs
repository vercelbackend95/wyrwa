using System;
using System.Collections.Generic;
using System.IO;
using Wyrwa;

static partial class Program
{
    /// <summary>What crates hold: a medkit, armour against one strong hit, ten seconds of frenzy. A flat empty room 20 units high, nobody is steered by a bot.</summary>
    static void Hero_crates()
    {
        Console.WriteLine("crates");
        World Room(int hero, float gap)
        {
            var l = Four(); for (int i = 0; i < 4; i++) { var s = l[i]; s.hero = i == 0 ? (byte)hero : (byte)0; l[i] = s; }
            var w = new World(l, 5); for (int i = 0; i < 4; i++) w.ReplaceIdle(i); w.timer = 0.01f; w.Step(); w.timer = 0.01f; w.Step(); w.crates.Clear();
            for (int k = 0; k < w.terrain.dens.Length; k++) { w.terrain.dens[k] = (byte)(k / Terrain.NX < 80 ? 255 : 0); w.terrain.mat[k] = (byte)Mat.Dirt; }
            for (int i = 0; i < 4; i++) { w.players[i].shield = 0; w.players[i].vel = default; w.players[i].pos = new V2(100 + i, 20.2f); } w.players[0].pos = new V2(30, 20.2f); w.players[1].pos = new V2(30 + gap, 20.2f); for (int i = 0; i < 30; i++) w.Step(); w.crates.Clear(); return w;
        }
        bool Give(World w, int who, CrateContent c)
        {
            w.crates.Add(new Crate { id = 9999, pos = w.players[who].Center, content = c, revealed = true, age = 1 }); w.Step(); bool got = false; foreach (var e in w.events) got |= e.type == Ev.Pickup && e.a == who && e.b == (sbyte)c; w.crates.Clear(); return got;
        }
        int Count(World w, Ev t) { int n = 0; foreach (var e in w.events) if (e.type == t) n++; return n; }

        // what lies in the ground
        var seen = new Dictionary<CrateContent, int>(); int all = 0, poor = 0; for (uint s = 1; s <= 12; s++) { var w = new World(Four(), s, null, BotLevels.Medium, (int)(s % 2)); foreach (var c in w.crates) { seen.TryGetValue(c.content, out int v); seen[c.content] = v + 1; all++; if (c.rarity != Rarity.Common) poor++; } int v0 = w.map.vaults.Count; for (int i = 0; i < v0; i++) if (w.crates[i].content == CrateContent.Medkit) poor++; }
        int Of(CrateContent c) => seen.TryGetValue(c, out int v) ? v * 100 / all : 0;
        Check(seen.Count == 3 && Of(CrateContent.Medkit) > 20 && Of(CrateContent.Armor) > 25 && Of(CrateContent.Frenzy) > 20, $"only three kinds lie in the ground: medkit {Of(CrateContent.Medkit)}%, armour {Of(CrateContent.Armor)}%, frenzy {Of(CrateContent.Frenzy)}%"); Check(poor == 0, "no rarities, and hidden rooms hold more than a medkit");

        // medkit
        var g = Room(0, 40); g.players[0].hp = 20; Check(Give(g, 0, CrateContent.Medkit) && Math.Abs(g.players[0].hp - 70) < .01f, "a medkit heals 50"); Give(g, 0, CrateContent.Medkit); Check(g.players[0].hp == 100, "but never above 100");

        // armour
        g = Room(0, 4); Check(Give(g, 0, CrateContent.Armor) && g.players[0].armor && !g.players[1].armor, "armour goes to whoever opened the crate");
        for (int i = 0; i < 5; i++) g.Damage(0, 1, 4, default, Cause.Rifle, false); Check(g.players[0].armor && Math.Abs(g.players[0].hp - 80) < .01f, "weak hits go past it and leave it whole");
        g.events.Clear(); g.Damage(0, 1, 80, new V2(9, 4), Cause.Knife); Check(!g.players[0].armor && Math.Abs(g.players[0].hp - 80) < .01f && Count(g, Ev.ArmorBreak) == 1 && Count(g, Ev.Hurt) == 0, "the first strong hit breaks it and costs nothing"); Check(g.players[0].vel.x > 5, "but still pushes");
        g.Damage(0, 1, 30, default, Cause.Trident); Check(Math.Abs(g.players[0].hp - 50) < .01f, "the second one hurts in full");
        g = Room(0, 4); Give(g, 0, CrateContent.Armor); Give(g, 0, CrateContent.Armor); g.Damage(0, 1, 40, default, Cause.Trident); g.Damage(0, 1, 40, default, Cause.Trident); Check(Math.Abs(g.players[0].hp - 60) < .01f, "two crates are still only one armour");
        g = Room(0, 4); Give(g, 0, CrateContent.Armor); g.players[2].team = g.players[0].team; g.Damage(0, 2, 60, default, Cause.Trident); Check(g.players[0].armor, "a team mate does not break it");
        g = Room(0, 4); Give(g, 0, CrateContent.Armor); g.players[0].shield = 1; g.Damage(0, 1, 60, default, Cause.Trident); Check(g.players[0].armor, "nor does a hit while nothing can hurt him");

        // frenzy
        float Run(bool mad) { var w = Room(0, 40); if (mad) Give(w, 0, CrateContent.Frenzy); float x = w.players[0].pos.x; for (int i = 0; i < 120; i++) { w.inputs[0] = new PlayerInput { move = 100 }; w.Step(); } return w.players[0].pos.x - x; }
        float calm = Run(false), mad = Run(true); Check(mad > calm * 1.3f && mad < calm * 1.4f, $"frenzy runs {mad / 2:0.0} units a second instead of {calm / 2:0.0}");
        g = Room(0, 40); Give(g, 0, CrateContent.Frenzy); int ticks = 1; while (g.players[0].frenzy > 0 && ticks < 2000) { g.Step(); ticks++; } Check(Math.Abs(ticks / 60f - 10) < .1f, $"it lasts {ticks / 60f:0.0} s");
        g = Room(0, 40); Give(g, 0, CrateContent.Frenzy); for (int i = 0; i < 300; i++) g.Step(); Give(g, 0, CrateContent.Frenzy); Check(g.players[0].frenzy > 9.9f && g.players[0].frenzy <= 10, "a second crate starts the ten seconds anew, it does not add up");
        for (int h = 0; h < Heroes.All.Length; h++)
        {
            if (Heroes.All[h].boss) continue; float near = Heroes.All[h].weapons[0].speed < 1 || h == Spindle.Number ? 1.6f : 5;
            // Whole ticks make the fastest weapon gain a little more than the half that Tune.FrenzyAttack says. How much a hero shoots and hurts in six seconds of holding the button, calm and in a frenzy
            (int shots, float hurt) Fight(bool wild)
            {
                var w = Room(h, near); if (wild) Give(w, 0, CrateContent.Frenzy); int n = 0; float hurt = 0, cd = 0;
                for (int i = 0; i < 360; i++) { w.players[1].hp = 100; w.players[1].pos = w.players[0].pos + new V2(near, 0); w.players[1].vel = default; w.inputs[0] = new PlayerInput { buttons = Btn.Fire }; w.Step(); if (w.players[0].fireCd > cd) n++; cd = w.players[0].fireCd; foreach (var e in w.events) if (e.type == Ev.Hurt && e.a == 1) hurt += e.value; }
                return (n, hurt);
            }
            var a = Fight(false); var b = Fight(true); float more = b.shots / (float)a.shots, harm = b.hurt / Math.Max(1, a.hurt); Check(more > 1.3f && more < 1.8f && harm > 1.25f && harm < 1.8f, $"{Heroes.All[h].name}: {a.shots} attacks become {b.shots}, harm x{harm:0.00}");
        }

        // the end of a life takes both away
        g = Room(0, 4); Give(g, 0, CrateContent.Frenzy); Give(g, 0, CrateContent.Armor); g.Damage(0, 1, 50, default, Cause.Trident); Give(g, 0, CrateContent.Armor); for (int i = 0; i < 30; i++) g.Damage(0, 1, 10, default, Cause.Rifle, false); bool gone = !g.players[0].alive && !g.players[0].armor && g.players[0].frenzy == 0; for (int i = 0; i < 60 * 5; i++) g.Step(); Check(gone && g.players[0].alive && !g.players[0].armor && g.players[0].frenzy == 0, "death takes armour and frenzy away");

        // network
        PlayerState Send(in PlayerState p, bool own) { using var ms = new MemoryStream(); using var w = new BinaryWriter(ms); Wire.WritePlayer(w, p, own); w.Flush(); ms.Position = 0; using var r = new BinaryReader(ms); var q = Wire.ReadPlayer(r, own); Check(ms.Position == ms.Length, "everything that was sent is read"); return q; }
        g = Room(0, 4); Give(g, 0, CrateContent.Armor); Give(g, 0, CrateContent.Frenzy); for (int i = 0; i < 77; i++) g.Step(); var me = Send(g.players[0], true); var he = Send(g.players[0], false); var no = Send(g.players[1], false);
        Check(me.armor && he.armor && !no.armor && me.frenzy == g.players[0].frenzy && Math.Abs(he.frenzy - g.players[0].frenzy) < .1f && no.frenzy == 0, "armour and frenzy travel over the wifi");
    }
}
