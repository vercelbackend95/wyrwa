using UnityEngine;
using UnityEngine.UIElements;

namespace Wyrwa
{
    /// <summary>What everybody reads about the smith, whichever team they are in: when he comes back, that he is there, who beat him, and how much is left of him once they stand in front of him.</summary>
    public sealed partial class Ui
    {
        Label smithLine, smithName; VisualElement smithBar, smithLife, smithLost; float smithShown = 1; bool smithSaid;
        void ClearSmith() { smithLine = smithName = null; smithBar = smithLife = smithLost = null; smithSaid = false; smithShown = 1; ClearHoard(); }
        static bool Boss(Session s, int i) => i >= 0 && i < s.players.Length && Heroes.All[s.players[i].hero].boss;

        void SmithTick(float dt)
        {
            HoardTick(dt); if (!game.hasSmith || under == null) return; ref var b = ref game.players[SmithTune.Seat]; bool live = game.phase == Phase.Playing;
            if (smithLine == null)
            {
                smithLine = Txt(under, "", "small strip"); smithLine.style.marginTop = 4;
                smithBar = El(under, "strip"); smithBar.style.width = 236; smithBar.style.marginTop = 4; smithBar.style.paddingBottom = 6; smithName = Txt(smithBar, "Kowal, pan skarbca", "small bone-t"); smithName.style.unityTextAlign = TextAnchor.MiddleCenter;
                var t = El(smithBar); t.style.height = 9; t.style.backgroundColor = new Color(.05f, .04f, .04f, 1); VisualElement Fill(Color c) { var f = El(t); f.style.position = Position.Absolute; f.style.left = f.style.top = f.style.bottom = 0; f.style.backgroundColor = c; return f; } smithLost = Fill(new Color(1, .93f, .78f)); smithLife = Fill(new Color(.86f, .36f, .10f));
            }
            // Whoever at this screen is near enough to fight him sees his health
            bool near = false; if (live && b.alive) for (int i = 0; i < SmithTune.Seat; i++) if (game.Local(i) && game.players[i].used && game.players[i].alive) { var d = game.players[i].pos - b.pos; near |= Mathf.Abs(d.x) < 17 && d.y < 11 && d.y > -5; }
            string say = ""; bool inside = game.me >= 0 && game.players[game.me].InHoard; if (game.hoard.open && (game.hoard.team < 0 || inside && game.smithIn > 15)) { } else if (live && !b.alive && game.smithIn > 0 && game.smithIn < game.timer) say = (b.deaths > 0 || game.timer < length - SmithTune.First - 1 ? "Kowal wróci za " : "Kowal przyjdzie za ") + Mathf.CeilToInt(game.smithIn) + " s"; else if (live && b.alive && !near) say = "Kowal jest w skarbcu";
            Set(smithLine, say); smithLine.style.display = say == "" ? DisplayStyle.None : DisplayStyle.Flex; bool soon = live && !b.alive && game.smithIn <= SmithTune.Soon; smithLine.style.color = soon ? Lamp : Bone;
            if (soon && !smithSaid && (say != "" || game.hoard.open)) { smithSaid = true; Herald("Kowal zaraz wraca do skarbca!", "lamp"); Sfx.I.Play("smithsoon", .8f); } if (b.alive) smithSaid = false;
            smithBar.style.display = near ? DisplayStyle.Flex : DisplayStyle.None; if (!near) { smithShown = b.alive && b.fullHp > 0 ? b.hp / b.fullHp : 1; }
            else { float k = Mathf.Clamp01(b.hp / Mathf.Max(1, b.fullHp)); smithShown = k > smithShown ? k : Mathf.MoveTowards(smithShown, k, dt * (.12f + (smithShown - k) * 2)); smithLife.style.width = Length.Percent(k * 100); smithLost.style.width = Length.Percent(smithShown * 100); smithLife.style.backgroundColor = b.Raging ? Color.Lerp(new Color(1, .30f, .08f), new Color(1, .72f, .28f), .5f + .5f * Mathf.Sin(Time.time * 9)) : new Color(.86f, .36f, .10f); }
            if (goal != null && chips == null) goal.style.display = news != null || near || game.hoard.open ? DisplayStyle.None : DisplayStyle.Flex;
        }
        /// <summary>One line under the clock like the news about the flags, with his hammer.</summary>
        void Herald(string t, string ink)
        {
            news?.RemoveFromHierarchy(); var n = news = El(null, "news slamin pre"); under.Insert(0, n); Sign(n, "hammer", Lamp); Txt(n, t, ink); n.schedule.Execute(() => n.RemoveFromClassList("pre")).StartingIn(30); newsT = 2.8f;
        }
        void SmithEvent(in GameEvent e)
        {
            if (game.phase == Phase.Ended) return;
            if (e.type == Ev.SmithIn) { smithShown = 1; Shout("Kowal", "Pilnuje swojego skarbca na dnie kopalni", 2.4f); return; }
            int side = e.b >= 0 && e.b < 2 ? game.Side(e.b) : -1; string who = e.a >= 0 && e.a < game.names.Length ? game.names[e.a] : null;
            string team = side < 0 ? "" : Versus ? $"Pokonała go drużyna gracza {side + 1}" : side == 0 ? "Pokonała go twoja drużyna" : "Pokonali go przeciwnicy";
            Shout("Kowal pokonany!", team + (who != null ? (team == "" ? "Ostatni cios: " : ", ostatni cios: ") + who : ""), 2.0f); Sfx.I.Play(side == 1 && !Versus ? "smithlost" : "smithwon", .9f);
        }
    }
}
