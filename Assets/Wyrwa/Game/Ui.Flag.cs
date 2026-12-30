using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Wyrwa
{
    /// <summary>Choosing a map with its mode, and what capture the flag adds to the match: the state of both flags beside the score, orders, news and the columns of the last table.</summary>
    public sealed partial class Ui
    {
        // ---------- which map ----------

        static Texture2D MapPicture(int arena) => Resources.Load<Texture2D>("UI/mapa" + arena);
        /// <summary>The step before a bot match or a new room: which map, and how good should the bots be. Pictures and stones only mark, the bright button starts.</summary>
        void Choose(bool room)
        {
            void Go() { if (room) app.HostRoom(); else app.PlayBots(); } if (skipLevel) { Go(); return; }
            var s = Screen("menu-bg"); El(s, "fill shade soft"); var p = In(El(Safe(s), "panel wide"), "from-left", 0); var h = El(p, "row choose-head"); Square(h, "wroc", () => app.ToMenu(), out _); Txt(h, "Wybierz mapę", "h1");
            var maps = El(p, "row"); var cards = new Button[Arenas.All.Length]; Label goalText = null; var stones = new Button[3];
            void Mark() { for (int i = 0; i < cards.Length; i++) cards[i].EnableInClassList("on", i == App.Arena); Set(goalText, Arenas.Get(App.Arena).goal + "."); for (int i = 0; i < 3; i++) stones[i].EnableInClassList("on", i == BotLevel); }
            for (int i = 0; i < cards.Length; i++) { int n = i; var a = Arenas.All[i]; var b = cards[i] = Bare(maps, "", () => { App.Arena = n; Mark(); }, "map" + (i > 0 ? " next" : "")); Pic(b, MapPicture(i), "map-pic"); var t = El(b, "map-name"); Txt(t, a.name, "g"); Txt(t, a.mode, "small"); }
            goalText = Txt(p, "", "map-goal"); var f = El(p, "row choose-foot"); var lv = El(f, "row"); Txt(lv, "Boty", "g choose-bots");
            for (int i = 0; i < 3; i++) { int n = i; var b = stones[i] = Bare(lv, "", () => { BotLevel = n; Mark(); }, "level"); Txt(b, LevelName[i]); var k = El(b, "row"); for (int j = 0; j <= i; j++) Sign(k, "czaszka", null, "pic"); }
            Mark(); Focus(Btn(f, room ? "Utwórz pokój" : "Do walki", Go, "main grow"));
        }
        /// <summary>The chosen map in a room: small picture, name and mode. With an action it is a button that goes on to the next one.</summary>
        static VisualElement MapCard(VisualElement p, int arena, Action next, string hint)
        {
            var a = Arenas.Get(arena); VisualElement b = next != null ? Bare(p, "", next, "map-small") : El(p, "map-small"); Pic(b, MapPicture(arena), "map-pic"); var t = El(b, "map-name"); Txt(t, a.name, "g"); Txt(t, a.mode, "small"); if (hint != "") Txt(b, hint, "map-hint small lamp"); return b;
        }

        // ---------- in the match ----------

        sealed class Chip { public VisualElement box, pic; public Label word; public FlagState state; }
        Chip[] chips; Label order; VisualElement news; float newsT, shoutT; string shoutBig, shoutSub; bool wasOvertime;
        /// <summary>This match is about flags.</summary>
        bool Flagged => game != null && game.map != null && Arenas.Get(game.map.arena).flags;
        /// <summary>Both flags stand beside the score: ours on the left, theirs on the right.</summary>
        void FlagMatch(VisualElement top)
        {
            chips = null; order = null; news = null; newsT = shoutT = 0; wasOvertime = false; if (!Flagged) return; chips = new Chip[2];
            for (int side = 0; side < 2; side++) { var c = chips[side] = new Chip(); c.box = El(top, "chip " + (side == 0 ? "l blue-b" : "r red-b") + " hit"); c.pic = Sign(c.box, "flaga", Side[side]); c.word = Txt(top, "", "chip-word " + (side == 0 ? "l" : "r")); }
            order = Txt(under, "", "order strip"); order.style.display = DisplayStyle.None;
        }
        /// <summary>By side, not by team: 0 is the flag of the player at this screen.</summary>
        ref Flag FlagOf(int side) => ref game.flags[side == 0 ? game.Own : 1 - game.Own];

        void FlagTick(float dt)
        {
            shoutT -= dt; if (news != null && (newsT -= dt) <= 0) { var o = news; news = null; o.AddToClassList("out"); o.schedule.Execute(() => o.RemoveFromHierarchy()).StartingIn(240); }
            if (chips == null || !game.hasFlags) return; bool live = game.phase == Phase.Playing;
            for (int side = 0; side < 2; side++)
            {
                var c = chips[side]; ref var f = ref FlagOf(side); if (f.state != c.state) { c.state = f.state; Blink(c.box, "pop"); }
                float back = f.state == FlagState.Dropped ? f.left : f.state == FlagState.Carried && f.hold < 15 ? f.hold : -1;
                Set(c.word, f.state == FlagState.Home || !live ? "" : back >= 0 ? $"Wraca za {Mathf.CeilToInt(back)} s" : side == 0 ? "Skradziona!" : "Mamy ją!"); c.word.style.display = c.word.text == "" ? DisplayStyle.None : DisplayStyle.Flex; c.word.style.color = f.state == FlagState.Dropped ? Bone : Side[1 - side];      // the colour of the team it is good for
                // At home it burns steadily, away it beats, on the ground it is dull
                float a = f.state == FlagState.Home ? 1 : f.state == FlagState.Dropped ? .45f : .55f + .45f * Mathf.Cos(Time.time * 6); c.pic.style.opacity = a;
            }
            // What to do right now, for whoever at this screen carries the flag
            string say = ""; if (live) for (int i = 0; i < game.players.Length; i++) if (game.Local(i) && game.players[i].flag && game.players[i].alive) say = (game.second >= 0 ? $"Gracz {(i == game.me ? 1 : 2)} ma flagę! " : "Masz flagę! ") + (FlagOf(0).state == FlagState.Home ? "Oddaj ją na polu obok swojej flagi" : "Oddasz ją, gdy wasza wróci do zamku");
            if (say == "" && game.overtime && live) say = "Dogrywka: następna flaga wygrywa"; Set(order, say); order.style.display = say == "" || shoutT > 0 || !game.players[game.me].alive && game.second < 0 ? DisplayStyle.None : DisplayStyle.Flex;
            if (goal != null) goal.style.display = say != "" || news != null || shoutT > 0 ? DisplayStyle.None : DisplayStyle.Flex;
        }

        /// <summary>One line under the clock, in the colour of whom it is good for. A newer one takes its place.</summary>
        void News(string t, string ink)
        {
            news?.RemoveFromHierarchy(); var n = news = El(null, "news slamin pre"); under.Insert(0, n); Sign(n, "flaga", ink == "blue-t" ? Side[0] : ink == "red-t" ? Side[1] : Bone); Txt(n, t, ink); n.schedule.Execute(() => n.RemoveFromClassList("pre")).StartingIn(30); newsT = 2.6f;
        }
        /// <summary>Big words in the middle, for the few things everybody has to notice.</summary>
        void Shout(string big, string sub, float time) { shoutBig = big; shoutSub = sub; shoutT = time; }

        void FlagEvent(in GameEvent e)
        {
            if (chips == null) return; int side = game.Side(e.b); string who = e.a >= 0 && e.a < game.names.Length ? game.names[e.a] : null; bool me = game.Local(e.a);
            switch (e.type)
            {
                case Ev.FlagTaken: if (side == 0) { News("Wróg ma waszą flagę!", "red-t"); Sfx.I.Play("flaglost", .8f); } else { if (!me) News(who + " ma flagę wroga", "blue-t"); Sfx.I.Play("flagtaken", .8f); } break;
                case Ev.FlagDropped: News(side == 0 ? "Wasza flaga leży, dotknij jej!" : "Flaga wroga leży, podnieś ją!", side == 0 ? "blue-t" : "bone-t"); Sfx.I.Play("flagdown", .6f); break;
                case Ev.FlagHome: News(side == 0 ? "Wasza flaga wróciła do zamku" : "Flaga wroga wróciła do ich zamku", side == 0 ? "blue-t" : "bone-t"); Sfx.I.Play("flaghome", side == 0 ? .7f : .45f, side == 0 ? 0 : -.12f); break;
                case Ev.FlagScored:
                    news?.RemoveFromHierarchy(); news = null; if (game.phase == Phase.Ended) break;
                    Shout(side == 0 ? "Punkt!" : "Wróg ma punkt", me && game.second < 0 ? "Flaga jest w zamku" : who != null ? "Flagę przynosi " + who : "", 2.4f); Sfx.I.Play(side == 0 ? "flagscore" : "flagscored", .9f); break;
                case Ev.Overtime: Shout("Dogrywka!", "Następna flaga wygrywa", 2.8f); Sfx.I.Play("overtime", .9f); break;
            }
        }
    }
}
