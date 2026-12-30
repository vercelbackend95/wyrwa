using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Wyrwa
{
    /// <summary>Two people at one screen: the joining screen, a card for each in the upper corners, and signs that say who is who.</summary>
    public sealed partial class Ui
    {
        static readonly Color Dark = new Color32(27, 20, 16, 255);
        /// <summary>Letters on the pad for the three skills, in the colours they have on an Xbox pad.</summary>
        static readonly (string key, Color ink)[] Keys = { ("X", new Color32(96, 170, 255, 255)), ("B", new Color32(255, 104, 92, 255)), ("Y", new Color32(255, 214, 72, 255)) };
        /// <summary>Two people against each other: words like "my team" would fit only one of them.</summary>
        bool Versus => game != null && game.second >= 0 && game.players[game.second].team != game.players[game.me].team;

        // ---------- menu ----------
        void Wifi()
        {
            choices.Clear(); var h = In(El(choices, "level-head"), "from-left", 0); Square(h, "wroc", () => Choices(), out _); Txt(h, "Gra po wifi", "h1");
            var b = In(Btn(choices, "Utwórz pokój na wifi", () => Choose(true), "left"), "from-left", 40); b.style.marginTop = 58; Focus(b); In(Btn(choices, "Dołącz do pokoju", () => app.OpenJoin(), "alt left"), "from-left", 80);
        }

        VisualElement duoBody; string duoKey;
        public void DuoRoom() { var s = Screen("menu-bg"); El(s, "fill shade soft"); duoBody = In(El(Safe(s), "panel wide"), "from-left", 0); duoKey = null; DuoState(); }
        /// <summary>Draws the joining screen again whenever something on it changed.</summary>
        public void DuoState()
        {
            if (duoBody == null) return; string key = $"{Couch.pads[0]?.deviceId} {Couch.pads[1]?.deviceId} {Couch.ready[0]} {Couch.ready[1]} {Couch.Together} {Couch.Arena} {BotLevel} {Couch.Hero(0)} {Couch.Hero(1)}"; if (key == duoKey) return; duoKey = key; var p = duoBody; p.Clear();
            // Nothing here takes the focus: pads are read directly, so that A always means "me too" and never presses a button
            Button Plain(Button b) { b.focusable = false; return b; }
            var r = El(p, "row"); Txt(r, "Gra na 2 pady", "h1").style.flexGrow = 1; MapCard(r, Couch.Arena, Couch.NextArena, "X").focusable = false; var lv = Plain(Btn(r, "Boty: " + LevelName[BotLevel], () => BotLevel = (BotLevel + 1) % 3, "flat")); lv.style.marginTop = lv.style.marginBottom = lv.style.marginRight = -10;
            r = El(p, "row"); for (int i = 0; i < 2; i++) { bool t = i == 0; var b = Plain(Bare(r, "", () => Couch.Mode(t), "duo-mode" + (t ? " gap" : "") + (Couch.Together == t ? " on" : ""))); Txt(b, t ? "Razem" : "Przeciwko sobie", "g"); Txt(b, t ? "Wy i dwa boty przeciw czterem botom" : "Każdy gracz ma w drużynie trzy boty", "small"); }
            r = El(p, "row"); for (int i = 0; i < 2; i++)
            {
                bool here = Couch.pads[i] != null, ok = Couch.ready[i]; var b = El(r, "duo-seat" + (i == 0 ? " gap" : "")); b.style.borderTopColor = here ? Couch.Ink[i] : new Color(.35f, .36f, .33f); var n = Txt(b, "Gracz " + (i + 1), "duo-name"); if (here) { n.style.backgroundColor = Couch.Ink[i]; n.style.color = Dark; }
                var w = Txt(b, !here ? "Wciśnij A na padzie" : ok ? "Gotowy" : "Wciśnij A, gdy gotowy", "duo-say"); w.style.color = ok ? Couch.Ink[i] : Bone; if (!here) Sign(b, "pad", new Color(.45f, .46f, .42f), "pic duo-pad");
                else { var q = El(b, "row duo-pick"); if (!ok) Txt(q, "LB", "small lamp"); Add(El(q, "duo-face"), new Face(false, Couch.Hero(i)), "face"); Txt(q, Heroes.All[Couch.Hero(i)].name, "g"); if (!ok) Txt(q, "RB", "small lamp"); }
            }
            r = El(p, "foot"); r.style.alignItems = Align.Center; Plain(Btn(r, "Wróć", () => app.ToMenu(), "alt")); Txt(r, "LB i RB: bohater,  gałka w bok: drużyny,  X: mapa,  Y: poziom botów,  B: cofnij", "muted small");
        }

        // ---------- the match ----------
        sealed class Card { public int hero, n; public VisualElement box, icons; public Blood blood; public Label hp, shots, doom; public Skill[] skills; public Pointer aim; public float alpha = 1; public int gun = -1; }
        Card[] cards; Pointer away; Label awayText; readonly List<Pointer> foes = new List<Pointer>(); readonly AllySight[] eyes = { new AllySight(), new AllySight() }; static bool duoHelped;
        void ClearDuo() { cards = null; away = null; awayText = null; foes.Clear(); duoBody = null; eyes[0].marks.Clear(); eyes[1].marks.Clear(); }

        /// <summary>An arrow head. Turned with style.rotate, so it is drawn once.</summary>
        sealed class Pointer : Drawn
        {
            readonly Color c; public Pointer(Color c) { this.c = c; usageHints = UsageHints.DynamicTransform; }
            protected override void Draw(MeshGenerationContext m, float w, float h) { var p = m.painter2D; Poly(p, new Color(.06f, .05f, .06f, .9f), V(w * .08f, 0), V(w, h * .5f), V(w * .08f, h), V(w * .32f, h * .5f)); Poly(p, c, V(w * .22f, h * .16f), V(w * .84f, h * .5f), V(w * .22f, h * .84f), V(w * .43f, h * .5f)); }
        }
        static void Badge(Label l, int hero, Session s) { int n = hero == s.me ? 0 : 1; l.style.backgroundColor = Couch.Ink[n]; l.style.color = Dark; }
        void Badge(Label l, int hero) => Badge(l, hero, game);

        void DuoMatch(Session s, VisualElement h)
        {
            cards = new Card[2]; for (int i = 0; i < 2; i++) cards[i] = MakeCard(h, i, i == 0 ? s.me : s.second, s);
            var top = El(El(hud, "fill"), "top"); sa = Txt(Add(top, new Wing(0), "wing l"), "0", "hit"); sb = Txt(Add(top, new Wing(1), "wing r"), "0", "hit"); clock = Txt(top, "5:00", "clock"); feed = El(h, "feed duo-feed"); under = El(hud, "under"); FlagMatch(top); goal = Txt(under, Arenas.Get(s.map.arena).goal, "goal strip");
            var bg = El(hud, "big"); bigT = Txt(bg, "", "t g hit"); bigS = Txt(bg, "", "sub strip"); toast = El(h, "toast");
            layer.PlaceInFront(h);      // name tags, damage and pointers over the cards, but still under the clock
            away = Add(layer, new Pointer(Couch.Ink[0]), "duo-away"); away.style.display = DisplayStyle.None; awayText = Txt(layer, "", "duo-back"); awayText.style.display = DisplayStyle.None;
            help = null; if (!duoHelped) { duoHelped = true; helpT = 14; help = El(h, "help strip"); foreach (var l in new[] { "Lewa gałka: bieg, A: skok", "Prawa gałka: celowanie, RT: strzał", "X, B, Y: umiejętności, Menu: pauza" }) Txt(help, l); }
        }
        Card MakeCard(VisualElement h, int n, int hero, Session s)
        {
            bool r = n == 1; var c = new Card { hero = hero, n = n, skills = new Skill[3] }; c.box = El(h, "card" + (r ? " r" : "")); var life = El(c.box, "life"); El(life, "bar"); c.blood = Add(life, new Blood(), "blood"); if (r) c.blood.style.scale = new Scale(new Vector3(-1, 1, 1)); c.hp = Txt(life, "100", "hp");
            Add(El(c.box, "avatar"), new Face(false, s.players[hero].hero), "face"); var no = Txt(c.box, "Gracz " + (n + 1), "duo-name"); Badge(no, hero, s);
            c.icons = El(c.box, "duo-skills"); var def = Heroes.All[s.players[hero].hero].skills;
            for (int i = 0; i < 3 && i < def.Length; i++)
            {
                var b = El(c.icons, "round skill"); b.style.width = b.style.height = 70; b.style.left = i * 66; El(b, "stone"); var k = c.skills[i] = new Skill { box = b, dial = new Dial() }; k.dial.AddToClassList("fill"); b.Add(k.dial); Sign(b, def[i].icon, null, "pic icon"); k.cd = Txt(b, "", "cd"); El(b, "flash"); Sign(El(b, "lock"), "doom");
                var cap = Txt(b, Keys[i].key, "keycap duo-key"); cap.style.color = Keys[i].ink;
            }
            c.doom = Txt(c.icons, "", "duo-doom"); c.shots = Txt(c.box, "", "duo-shots"); c.aim = Add(layer, new Pointer(Couch.Ink[n]), "duo-aim"); return c;
        }

        void DuoTick(float dt)
        {
            var g = game; float w = root.layout.width, hgt = root.layout.height; if (!(w > 1)) return; bool live = g.phase == Phase.DropIn || g.phase == Phase.Playing;
            foreach (var c in cards)
            {
                var p = g.players[c.hero]; float hp = p.alive ? Mathf.Max(0, p.hp) : 0; c.blood.Show(hp / Tune.MaxHp, dt); Set(c.hp, p.alive ? Mathf.CeilToInt(hp).ToString() : g.phase == Phase.Playing ? $"Wraca za {Mathf.CeilToInt(Mathf.Max(0, p.respawn))} s" : ""); float full = hp / Tune.MaxHp * 160; bool slim = full < 36; c.hp.EnableInClassList("out", slim); if (c.n == 0) c.hp.style.left = slim ? 23 + full : 27; else c.hp.style.right = slim ? 23 + full : 27;
                var def = Heroes.All[p.hero].skills; for (int i = 0; i < 3 && i < def.Length; i++) { var k = c.skills[i]; float cd = p.Cd(i); bool ready = cd <= 0; if (ready != k.ready) { k.ready = ready; k.box.EnableInClassList("wait", !ready); if (ready && p.alive && p.silence <= 0) Blink(k.box, "pop"); } k.dial.Show(def[i].cooldown > 0 ? cd / def[i].cooldown : 0); k.box.EnableInClassList("lit", p.alive && (Heroes.Rules(p.hero)?.Lit(p, def[i].kind) ?? false)); Set(k.cd, ready ? "" : Mathf.CeilToInt(cd).ToString()); k.box.EnableInClassList("locked", p.silence > 0); }
                Set(c.doom, p.alive && p.silence > 0 ? Mathf.CeilToInt(p.silence).ToString() : ""); Set(c.shots, p.weapon == 0 ? "" : $"Strzały: {p.shots}"); c.shots.style.display = p.weapon == 0 ? DisplayStyle.None : DisplayStyle.Flex; if (c.gun != p.weapon) { c.gun = p.weapon; c.shots.style.color = Color.Lerp(Art.Rarity[p.weapon], Color.white, .35f); }
                // Where he aims: people cannot follow two mouse pointers, but they can follow a colour
                bool show = p.alive && live && Place(c.aim, new Vector3(p.pos.x + Mathf.Cos(p.aim) * 2.3f, p.pos.y + .95f + Mathf.Sin(p.aim) * 2.3f, 0)); c.aim.style.display = show ? DisplayStyle.Flex : DisplayStyle.None; if (show) c.aim.style.rotate = new Rotate(Angle.Degrees(-p.aim * Mathf.Rad2Deg));
                // A card steps back while a hero is behind it
                bool behind = false; foreach (var q in g.players) { if (!q.used || !q.alive) continue; var v = View(new Vector3(q.pos.x, q.pos.y, 0)); float x = c.n == 0 ? v.x : w - v.x; behind |= x > -10 && x < CardW && v.y > 0 && View(new Vector3(q.pos.x, q.pos.y + 1.7f, 0)).y < CardH; }
                c.alpha = Mathf.MoveTowards(c.alpha, behind ? .32f : 1, dt * 5); c.box.style.opacity = c.alpha;
            }
            Away(g, w, hgt); Foes(g, w, hgt, dt, live);
        }
        const float CardW = 290, CardH = 124, TagW = 34;      // a card with its margin, half a name tag
        /// <summary>A name tag that would lie on a card or on the clock hangs under the hero's feet instead.</summary>
        void Dodge(Tag t, in PlayerState p)
        {
            var top = View(new Vector3(p.pos.x, p.pos.y + 3.0f, 0)); float w = root.layout.width, more = t.low ? 8 : 0;      // a little further before it goes back up, against flicker
            float side = Mathf.Min(top.x, w - top.x) - TagW - more, mid = Mathf.Abs(top.x - w * .5f) - TagW - more; t.low = side < CardW && top.y < CardH + more || mid < 110 && top.y < 66 + more;
            if (t.low) t.box.style.top = View(new Vector3(p.pos.x, p.pos.y - .25f, 0)).y;
        }
        /// <summary>For tests: name tags that touch the skill buttons of a card which has not stepped back.</summary>
        public int Covered()
        {
            int n = 0; if (cards == null) return 0; foreach (var t in tags) { if (t == null || t.box.resolvedStyle.display == DisplayStyle.None) continue; var r = t.name.worldBound; r.yMax = t.fill.worldBound.yMax; foreach (var c in cards) { bool hit = false; foreach (var k in c.skills) hit |= k != null && k.box.worldBound.Overlaps(r); if (hit && c.alpha > .5f) n++; } } return n;
        }
        Vector2 View(Vector3 at) { var v = cam.WorldToViewportPoint(at); return new Vector2(v.x * root.layout.width, (1 - v.y) * root.layout.height); }
        /// <summary>Puts a pointer at the rim, turned towards a spot outside of the picture.</summary>
        static Vector2 Rim(VisualElement e, Vector2 to, float w, float h)
        {
            var mid = new Vector2(w, h) * .5f; var at = new Vector2(Mathf.Clamp(to.x, 34, w - 34), Mathf.Clamp(to.y, 34, h - 34)); if (at.y < 128 && (at.x < 300 || at.x > w - 300)) at.y = 128; else if (at.y < 74 && Mathf.Abs(at.x - mid.x) < 130) at.y = 74;
            var d = to - at; if (d.sqrMagnitude < 1) d = to - mid; e.style.left = at.x; e.style.top = at.y; e.style.rotate = new Rotate(Angle.Degrees(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg)); return at;
        }
        /// <summary>Who ran out of the picture sees where he is, and how long he has to come back.</summary>
        void Away(Session g, float w, float h)
        {
            var d = g.duo; int who = d != null && d.strain > .1f ? d.leaver : -1; bool on = who >= 0; away.style.display = awayText.style.display = on ? DisplayStyle.Flex : DisplayStyle.None; if (!on) return;
            int n = who == g.me ? 0 : 1; if (away.userData as int? != n) { away.RemoveFromHierarchy(); away = Add(layer, new Pointer(Couch.Ink[n]), "duo-away"); away.userData = n; Badge(awayText, who); }
            var p = g.players[who]; var at = Rim(away, View(new Vector3(p.pos.x, p.pos.y + 1, 0)), w, h); Set(awayText, $"Gracz {n + 1}, wracaj! {Mathf.CeilToInt(Mathf.Max(.01f, Duo.Grace - d.strain))}");
            awayText.style.left = Mathf.Clamp(at.x + (at.x < w * .5f ? 100 : -100), 90, w - 90); awayText.style.top = Mathf.Clamp(at.y, 20, h - 30);
        }
        /// <summary>Together: a red pointer to an opponent whom one of the two sees, but who is outside of the picture. Against each other it would tell the other one too much.</summary>
        void Foes(Session g, float w, float h, float dt, bool live)
        {
            int n = 0;
            if (live && !Versus)
            {
                eyes[0].Update(g.terrain, g.real, g.me, dt, g.players); eyes[1].Update(g.terrain, g.real, g.second, dt, g.players);       // each list holds what the partner of that hero sees
                for (int k = 0; k < g.players.Length; k++)
                {
                    int i = eyes[0].marks.FindIndex(m => m.enemy == k), j = i < 0 ? eyes[1].marks.FindIndex(m => m.enemy == k) : -1; if (i < 0 && j < 0) continue; var at = i >= 0 ? eyes[0].marks[i].pos : eyes[1].marks[j].pos;
                    var v = View(new Vector3(at.x, at.y, 0)); if (v.x > 0 && v.x < w && v.y > 0 && v.y < h) continue;
                    if (n == foes.Count) foes.Add(Add(layer, new Pointer(Side[1]), "duo-away")); foes[n].style.display = DisplayStyle.Flex; Rim(foes[n++], v, w, h);
                }
            }
            for (; n < foes.Count; n++) foes[n].style.display = DisplayStyle.None;
        }
    }
}
