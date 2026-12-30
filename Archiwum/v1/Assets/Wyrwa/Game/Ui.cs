using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Wyrwa
{
    /// <summary>All screens: menu, wifi lobby, hero selection, in-game display, results and touch controls.</summary>
    public sealed class Ui : MonoBehaviour
    {
        public VisualElement root; public PanelSettings panel; VisualElement screen, hud; App app; Camera cam;

        // ---------- small helpers ----------
        static VisualElement El(VisualElement p, string cls = "") { var e = new VisualElement(); e.pickingMode = PickingMode.Ignore; foreach (var c in cls.Split(' ')) if (c != "") e.AddToClassList(c); p?.Add(e); return e; }
        static Label Txt(VisualElement p, string t, string cls = "") { var e = new Label(t) { pickingMode = PickingMode.Ignore }; foreach (var c in cls.Split(' ')) if (c != "") e.AddToClassList(c); p.Add(e); return e; }
        static VisualElement Pic(VisualElement p, string icon, string cls = "pic") { var e = El(p, cls); e.style.backgroundImage = new StyleBackground(Art.Icon(icon)); return e; }
        static Button Btn(VisualElement p, string t, Action a, string cls = "") { var b = new Button(() => { Sfx.I.Play("click", .5f); a(); }) { text = t }; b.RemoveFromClassList("unity-button"); b.AddToClassList("btn"); foreach (var c in cls.Split(' ')) if (c != "") b.AddToClassList(c); p.Add(b); return b; }
        TextField Field(VisualElement p, string v, int max) { var f = new TextField { value = v, maxLength = max }; f.AddToClassList("field"); p.Add(f); return f; }

        public void Init(App a, Camera c)
        {
            app = a; cam = c; panel = Instantiate(Resources.Load<PanelSettings>("UI/Panel")); var d = gameObject.AddComponent<UIDocument>(); d.panelSettings = panel; root = d.rootVisualElement; root.styleSheets.Add(Resources.Load<StyleSheet>("UI/Wyrwa")); root.AddToClassList("root");
        }
        public void Clear() { root.Clear(); screen = hud = null; tags = null; game = null; }
        VisualElement Screen() { Clear(); screen = El(root, "fill"); return screen; }

        // ---------- menu ----------
        public void Menu(string error)
        {
            var s = Screen(); Pic(s, "hero", "portrait"); var m = El(s, "menu"); Pic(m, "logo", "logo");
            Btn(m, "Graj z botami", app.PlayBots, "main").Focus(); Btn(m, "Utwórz pokój na wifi", app.HostRoom); Btn(m, "Dołącz do pokoju", app.OpenJoin);
            var r = El(m, "row"); r.style.marginTop = 10; Txt(r, "Twoja nazwa", "onsky").style.width = 160; var f = Field(r, app.PlayerName, 14); f.style.flexGrow = 1; f.style.marginBottom = 0; f.RegisterValueChangedCallback(e => app.PlayerName = e.newValue);
            r = El(m, "row"); r.style.marginTop = 14; Button tb = null; tb = Btn(r, "", () => { Controls.Touch = !Controls.Touch; tb.text = TouchText; }, "slim"); tb.text = TouchText; tb.style.flexGrow = 1; tb.style.marginRight = 12; Button vb = null; vb = Btn(r, "", () => { app.CycleVolume(); vb.text = VolText; }, "slim"); vb.text = VolText;
            if (!Application.isMobilePlatform) { var q = Btn(m, "Wyjdź", Application.Quit, "slim"); q.style.marginTop = 14; }
            if (!string.IsNullOrEmpty(error)) { var e = Txt(m, error, "wrap"); e.style.marginTop = 16; e.style.color = new Color(1, .93f, .8f); e.style.backgroundColor = new Color(.57f, .09f, .18f); e.style.paddingLeft = e.style.paddingRight = 16; e.style.paddingTop = e.style.paddingBottom = 10; }
        }
        static string TouchText => Controls.Touch ? "Sterowanie: dotyk" : "Sterowanie: klawiatura"; static string VolText => $"Dźwięk {Mathf.RoundToInt(AudioListener.volume * 100)}%";

        VisualElement joinList; Label joinHint; string shownGames;
        public void Join(string error)
        {
            var s = Screen(); var p = El(s, "panel sheet"); Txt(p, "Pokoje w tej sieci wifi", "h1"); joinHint = Txt(p, "Szukam pokoi…", "muted wrap"); joinList = El(p); joinList.style.minHeight = 230; joinList.style.marginTop = 10; shownGames = null;
            Txt(p, "Pokoju nie widać? Wpisz adres, który gospodarz ma na ekranie.", "small muted wrap"); var r = El(p, "row"); r.style.marginTop = 8; var f = Field(r, "", 21); f.style.flexGrow = 1; f.style.marginRight = 12; f.style.marginBottom = 0; Btn(r, "Połącz", () => app.JoinAddress(f.value), "slim").style.width = 170;
            if (!string.IsNullOrEmpty(error)) { var e = Txt(p, error, "wrap"); e.style.color = new Color(1, .62f, .55f); e.style.marginTop = 12; } Btn(p, "Wróć", app.ToMenu, "slim").style.marginTop = 18;
        }
        public void Games(List<FoundGame> l)
        {
            if (joinList == null) return; string key = ""; foreach (var g in l) key += g.name + g.address + g.players + g.inMatch; if (key == shownGames) return; shownGames = key; joinList.Clear(); joinHint.text = l.Count == 0 ? "Szukam pokoi… Gospodarz musi być w tej samej sieci wifi i mieć otwarty pokój." : "Wybierz pokój, żeby dołączyć.";
            foreach (var g in l) { var r = El(joinList, "game"); var n = Txt(r, "Pokój gracza " + g.name); n.style.flexGrow = 1; Txt(r, $"{g.players} z {g.max} graczy" + (g.inMatch ? ", trwa mecz" : ""), "muted").style.marginRight = 20; var b = Btn(r, "Dołącz", () => app.JoinGame(g.address), "slim main"); b.SetEnabled(g.players < g.max); }
        }

        VisualElement lobbyBody; string lobbyKey;
        public void Lobby() { var s = Screen(); lobbyBody = El(s, "panel sheet"); lobbyKey = null; }
        public void LobbyState(Slot[] slots, int you, bool host, string hostName, string address)
        {
            string key = you + address; foreach (var q in slots) key += q.name + q.team + q.ready + q.bot; if (key == lobbyKey || lobbyBody == null) return; lobbyKey = key; var p = lobbyBody; p.Clear();
            Txt(p, host ? "Twój pokój" : "Pokój gracza " + hostName, "h1"); Txt(p, host ? $"Znajomi w tej samej sieci wifi zobaczą go w „Dołącz do pokoju”. Adres: {address}" : "Mecz zacznie gospodarz, gdy wszyscy będą gotowi.", "muted wrap"); var r = El(p, "row"); r.style.marginTop = 20; r.style.alignItems = Align.Stretch;
            for (int t = 0; t < 2; t++)
            {
                var b = El(r, "team " + (t == 0 ? "blue" : "red")); Txt(b, t == 0 ? "Niebiescy" : "Czerwoni", "h2");
                for (int i = 0; i < slots.Length; i++) if (slots[i].team == t) { var l = El(b, "slot"); Txt(l, slots[i].name + (i == you ? " (ty)" : ""), "name"); Txt(l, slots[i].bot ? "bot" : slots[i].ready ? "gotowy" : "czeka", slots[i].ready && !slots[i].bot ? "" : "muted"); }
                int tt = t; if (you >= 0 && slots[you].team != t) { var j = Btn(b, "Przejdź tutaj", () => app.SwitchTeam((byte)tt), "slim " + (t == 0 ? "blue" : "red")); j.style.marginTop = 14; }
            }
            bool all = true; foreach (var q in slots) all &= q.ready; r = El(p, "row"); r.style.marginTop = 24; var back = Btn(r, "Opuść pokój", app.ToMenu); back.style.marginBottom = 0; back.style.marginRight = 14;
            if (host) { var g = Btn(r, all ? "Zacznij mecz" : "Czekam na gotowość graczy", app.StartHosted, "main"); g.style.flexGrow = 1; g.style.marginBottom = 0; g.SetEnabled(all); }
            else { bool rd = you >= 0 && slots[you].ready; var g = Btn(r, rd ? "Gotowy. Kliknij, żeby cofnąć" : "Gotowy", app.ToggleReady, rd ? "go" : "main"); g.style.flexGrow = 1; g.style.marginBottom = 0; }
        }

        // ---------- in the match ----------
        Session game; MatchView view; Label clock, sa, sb, hpNum, shots, goal, bigT, bigS, selT, cd1, cd2; VisualElement hpFill, hpLag, gun, gunPic, sk1, sk2, cv1, cv2, feed, toast, toastRow, select, layer, end, pause, touch; int shownA, shownB, shownGun; float toastT, helpT, goT; VisualElement help;
        sealed class Tag { public VisualElement box, fill; public Label name; } Tag[] tags; sealed class Num { public Label l; public Vector3 at; public float t; } readonly List<Num> nums = new List<Num>(); readonly List<(VisualElement e, float t)> kills = new List<(VisualElement, float)>(); public bool Paused => pause != null;

        public void Match(Session s, MatchView v, bool canSkip)
        {
            Clear(); game = s; view = v; nums.Clear(); kills.Clear(); pause = end = null; shownA = shownB = 0; shownGun = -1; goT = 0; hud = El(root, "fill"); layer = El(hud, "fill"); tags = new Tag[Tune.MaxPlayers];
            var top = El(hud, "top"); sa = Txt(top, "0", "score a"); clock = Txt(top, "5:00", "clock"); sb = Txt(top, "0", "score b"); goal = Txt(El(hud, "goal"), "Wygrywa drużyna, która pierwsza zdobędzie 20 eliminacji"); feed = El(hud, "feed");
            var vit = El(hud, "vital"); gun = El(vit, "gun"); gunPic = Pic(gun, "bazooka0"); shots = Txt(gun, "", "shots"); var w = El(vit, "hpwrap"); hpNum = Txt(w, "100", "hpnum"); var bar = El(w, "hpbar"); hpLag = El(bar, "hplag"); hpFill = El(bar, "hpfill");
            if (!Controls.Touch) { var ab = El(hud, "abil"); (sk1, cv1, cd1) = Skill(ab, "drill"); (sk2, cv2, cd2) = Skill(ab, "foam"); ab.style.bottom = 56; foreach (var (e, k) in new[] { (sk1, "Shift"), (sk2, "E") }) { var q = Txt(ab, k, "key"); q.style.left = e == sk1 ? 14 : 128; } }
            var bg = El(hud, "big"); bigT = Txt(bg, ""); bigS = Txt(bg, "", "sub"); toast = El(hud, "toast"); toastRow = El(toast, "row"); toast.style.display = DisplayStyle.None;
            if (!Controls.Touch) { help = El(hud, "help"); foreach (var l in new[] { "A i D: bieg, spacja: skok i podwójny skok", "Mysz: celowanie, lewy przycisk: strzał", "Shift: wiertło przebija ziemię, E: ściana z piany", "S: szybsze spadanie, Esc: pauza" }) Txt(help, l); helpT = 16; } else help = null;
            var pb = new Button(() => TogglePause()); pb.RemoveFromClassList("unity-button"); pb.AddToClassList("pausebtn"); El(pb); El(pb); hud.Add(pb); pb.focusable = false; if (Controls.Touch) TouchPad();
            Select(s, canSkip);
        }
        (VisualElement, VisualElement, Label) Skill(VisualElement p, string icon) { var e = El(p, "skill"); Pic(e, icon); return (e, El(e, "cover"), Txt(e, "", "cd")); }

        void Select(Session s, bool canSkip)
        {
            select = El(root, "fill"); var bar = El(select, "select"); Pic(bar, "hero", "pic hero"); var t = El(bar, "text"); var h = El(t, "row"); var n = El(h); n.style.flexGrow = 1; Txt(n, Heroes.All[0].name, "h1"); Txt(n, Heroes.All[0].title, "muted"); selT = Txt(h, "15", "h1"); selT.style.fontSize = 72; selT.style.marginBottom = 0; selT.style.marginRight = 30;
            void Row(string i, string a, string d) { var r = El(t, "skillrow"); Pic(r, i); var x = El(r); x.style.flexShrink = 1; Txt(x, a, "h2"); Txt(x, d, "small muted wrap"); }
            Row("bazooka0", "Bazooka", "Rakiety wyrywają dziury w mapie. Strzał pod nogi wyrzuca cię w górę."); Row("drill", "Wiertło", "Szarża, która przebija tunel przez ziemię i rani wrogów."); Row("foam", "Piana", "Stawia twardą ścianę, osłonę albo kładkę nad dziurą.");
            for (int k = 0; k < 2; k++) { var l = El(select, "lineup"); l.style.backgroundColor = Color.Lerp(Art.Team[k], Art.Ink, .45f); if (k == 0) l.style.left = 60; else l.style.right = 60; Txt(l, k == 0 ? "Niebiescy" : "Czerwoni", "h2"); for (int i = 0; i < s.players.Length; i++) if (s.names[i] != null && (s.players[i].used ? s.players[i].team == k : false)) Txt(l, s.names[i] + (i == s.me ? " (ty)" : "")); }
            if (canSkip) { var b = Btn(bar, "Graj od razu", app.SkipSelect, "main"); b.style.position = Position.Absolute; b.style.right = 70; b.style.bottom = 26; b.style.marginBottom = 0; b.Focus(); }
        }

        public void OnEvent(GameEvent e)
        {
            if (game == null) return;
            switch (e.type)
            {
                case Ev.Kill:
                    {
                        var k = El(feed, "kill" + (e.a == game.me || e.b == game.me ? " mine" : "")); if (e.a >= 0) Txt(k, game.names[e.a]).style.color = Tc(e.a); Pic(k, e.kind == (byte)Cause.Bomb ? "bomb" : e.kind == (byte)Cause.Drill ? "drill" : e.kind == (byte)Cause.Rubble ? "skull" : "bazooka0"); Txt(k, game.names[e.b]).style.color = Tc(e.b); kills.Add((k, 5)); if (feed.childCount > 5) { feed.RemoveAt(0); kills.RemoveAt(0); }
                        if (e.a == game.me && e.b != game.me) Toast("skull", "Pokonany: " + game.names[e.b], Color.white); break;
                    }
                case Ev.Hurt: if (e.b == game.me || e.a == game.me) { var l = Txt(layer, Mathf.Max(1, Mathf.RoundToInt(e.value)).ToString(), "dmg"); l.style.color = e.a == game.me ? new Color(1, .45f, .45f) : new Color(1, .86f, .36f); nums.Add(new Num { l = l, at = new Vector3(e.pos.x + UnityEngine.Random.Range(-.5f, .5f), e.pos.y + 1, 0) }); } break;
                case Ev.Pickup:
                    if (e.a != game.me) break; int r = Mathf.Min(e.kind, (byte)3);
                    if (e.b == (sbyte)CrateContent.Weapon) Toast("bazooka" + r, $"{char.ToUpper(Art.RarityName[r][0])}{Art.RarityName[r].Substring(1)} bazooka, strzały: {Weapons.All[r].shots}", Color.Lerp(Art.Rarity[r], Color.white, .45f)); else if (e.b == (sbyte)CrateContent.Medkit) Toast("medkit", $"Apteczka, +{Tune.MedkitHeal + 15 * r:0} zdrowia", new Color(.6f, 1, .85f)); else Toast("bomb", "To była bomba!", new Color(1, .6f, .5f)); break;
                case Ev.PhaseChange: if (e.kind == (byte)Phase.Playing) { goT = 1.1f; Sfx.I.Play("go", .8f, .3f); } if (e.kind == (byte)Phase.Ended) { Sfx.I.Play(game.winner == game.players[game.me].team ? "win" : "lose", .9f); } break;
            }
        }
        Color Tc(int i) => Color.Lerp(Art.Team[game.players[i].team], Color.white, .48f);
        void Toast(string icon, string t, Color c) { toastRow.Clear(); Pic(toastRow, icon); Txt(toastRow, t).style.color = c; toast.style.display = DisplayStyle.Flex; toastT = 2.2f; }
        /// <summary>True when the pointer is over a button, so pressing it does not also fire a rocket.</summary>
        public bool OverButton { get { var m = UnityEngine.InputSystem.Mouse.current; if (m == null || root?.panel == null) return false; var p = m.position.ReadValue(); p.y = UnityEngine.Screen.height - p.y; return root.panel.Pick(RuntimePanelUtils.ScreenToPanel(root.panel, p)) is Button; } }
        static void Set(Label l, string t) { if (l.text != t) l.text = t; }

        public void Tick(float dt)
        {
            if (game == null) return; var g = game; var p = g.players[g.me]; bool sel = g.phase == Phase.HeroSelect;
            if (select != null) { if (!sel) { select.RemoveFromHierarchy(); select = null; } else { string n = Mathf.CeilToInt(Mathf.Max(0, g.timer)).ToString(); if (selT.text != n) { if (g.timer < 5) Sfx.I.Play("tick", .5f); selT.text = n; if (g.timer < 5) selT.style.color = new Color(1, .77f, .33f); } if (select.childCount > 1 && select.Q(className: "lineup").childCount < 2 && p.used) { select.RemoveFromHierarchy(); Select(g, false); } } }
            hud.style.display = sel ? DisplayStyle.None : DisplayStyle.Flex; if (sel) return;
            float left = g.phase == Phase.Playing ? Mathf.Max(0, g.timer) : g.phase == Phase.DropIn ? 300 : 0; Set(clock, $"{(int)left / 60}:{(int)left % 60:00}"); clock.EnableInClassList("late", g.phase == Phase.Playing && left < 30);
            Pop(sa, g.score[0], ref shownA); Pop(sb, g.score[1], ref shownB);
            float hp = p.alive ? Mathf.Clamp01(p.hp / Tune.MaxHp) : 0; Set(hpNum, Mathf.CeilToInt(p.alive ? p.hp : 0).ToString()); hpFill.style.width = hpLag.style.width = Length.Percent(hp * 100); hpFill.EnableInClassList("low", hp < .35f);
            if (shownGun != p.weapon) { shownGun = p.weapon; gunPic.style.backgroundImage = new StyleBackground(Art.Icon("bazooka" + p.weapon)); var c = p.weapon == 0 ? new Color(.32f, .24f, .54f) : Art.Rarity[p.weapon]; gun.style.borderTopColor = gun.style.borderBottomColor = gun.style.borderLeftColor = gun.style.borderRightColor = c; } Set(shots, p.weapon == 0 ? "" : p.shots.ToString());
            Cool(sk1, cv1, cd1, p.drillCd, Tune.DrillCooldown); Cool(sk2, cv2, cd2, p.foamCd, Tune.FoamCooldown);
            goT -= dt; string big = "", sub = ""; if (g.phase == Phase.DropIn) { big = Mathf.CeilToInt(Mathf.Max(.01f, g.timer)).ToString(); sub = "Rozejrzyj się, zaraz zaczynamy"; } else if (goT > 0) big = "Start!"; else if (g.phase == Phase.Playing && !p.alive) { big = "Odpadasz"; sub = $"Wracasz za {Mathf.CeilToInt(Mathf.Max(0, p.respawn))} s"; } Set(bigT, big); Set(bigS, sub);
            if (goal != null && g.phase == Phase.Playing && g.timer < 290) { goal.parent.RemoveFromHierarchy(); goal = null; }
            toastT -= dt; if (toastT <= 0) toast.style.display = DisplayStyle.None; if (help != null) { helpT -= dt; if (helpT <= 0 || g.phase == Phase.Ended) { help.RemoveFromHierarchy(); help = null; } }
            for (int i = kills.Count - 1; i >= 0; i--) { var (e, t) = kills[i]; t -= dt; kills[i] = (e, t); if (t < .3f) e.style.opacity = 0; if (t < 0) { e.RemoveFromHierarchy(); kills.RemoveAt(i); } }
            Tags(); for (int i = nums.Count - 1; i >= 0; i--) { var n = nums[i]; n.t += dt; if (n.t > .85f) { n.l.RemoveFromHierarchy(); nums.RemoveAt(i); continue; } Place(n.l, n.at + Vector3.up * (1.7f * (1 - Mathf.Pow(1 - n.t / .85f, 3)))); n.l.style.opacity = Mathf.Clamp01((.85f - n.t) * 4); }
            if (g.phase == Phase.Ended && end == null && g.timer < Tune.EndTime - 1.6f) End();
        }
        void Pop(Label l, int v, ref int shown) { if (v == shown) return; shown = v; l.text = v.ToString(); l.AddToClassList("pop"); l.schedule.Execute(() => l.RemoveFromClassList("pop")).StartingIn(30); }
        void Cool(VisualElement e, VisualElement cover, Label l, float cd, float full) { if (e == null) return; e.EnableInClassList("wait", cd > 0); cover.style.height = Length.Percent(Mathf.Clamp01(cd / full) * 100); Set(l, cd > 0 ? Mathf.CeilToInt(cd).ToString() : ""); }
        bool Place(VisualElement e, Vector3 w) { var v = cam.WorldToViewportPoint(w); var r = root.layout; e.style.left = v.x * r.width; e.style.top = (1 - v.y) * r.height; return v.x > -.05f && v.x < 1.05f && v.y > -.05f && v.y < 1.05f; }
        void Tags()
        {
            for (int i = 0; i < tags.Length; i++)
            {
                var p = game.players[i]; if (!p.used) continue; var t = tags[i];
                if (t == null) { t = tags[i] = new Tag { box = El(layer, "tag") }; t.name = Txt(t.box, game.names[i]); t.name.style.color = i == game.me ? new Color(1, .93f, .55f) : Tc(i); t.fill = El(El(t.box, "bar")); t.fill.style.backgroundColor = Art.Team[p.team]; }
                Set(t.name, game.names[i]); bool on = p.alive && Place(t.box, new Vector3(p.pos.x, p.pos.y + 3.0f, 0)); t.box.style.display = on ? DisplayStyle.Flex : DisplayStyle.None; if (on) t.fill.style.width = Length.Percent(p.hp);
            }
        }

        void End()
        {
            end = El(root, "fill"); end.style.backgroundColor = new Color(.10f, .06f, .20f, .55f); var s = El(end, "panel sheet"); s.style.width = 860; bool draw = game.winner == 2, won = game.winner == game.players[game.me].team; Txt(s, draw ? "Remis" : won ? "Wygrana!" : "Przegrana", "h1").style.fontSize = 58; Txt(s, $"Niebiescy {game.score[0]}, Czerwoni {game.score[1]}", "muted");
            var tb = El(s, "table"); void Tr(string a, string b, string c, Color col, bool me, bool head) { var r = El(tb, "tr" + (me ? " me" : "")); var n = Txt(r, a, "nm" + (head ? " muted" : "")); if (!head) n.style.color = col; Txt(r, b, "num" + (head ? " muted" : "")); Txt(r, c, "num" + (head ? " muted" : "")); } Tr("Gracz", "Eliminacje", "Porażki", default, false, true);
            var o = new List<int>(); for (int i = 0; i < game.players.Length; i++) if (game.players[i].used) o.Add(i); o.Sort((a, b) => game.players[b].kills - game.players[a].kills); foreach (var i in o) Tr(game.names[i], game.players[i].kills.ToString(), game.players[i].deaths.ToString(), Tc(i), i == game.me, false);
            var bt = El(s, "row"); bt.style.marginTop = 24; if (app.Offline) { var m = Btn(bt, "Menu", app.ToMenu); m.style.marginRight = 14; m.style.marginBottom = 0; var again = Btn(bt, "Jeszcze raz", app.PlayBots, "main"); again.style.flexGrow = 1; again.style.marginBottom = 0; again.Focus(); } else Txt(bt, "Za chwilę wracamy do pokoju", "muted");
        }
        public void TogglePause()
        {
            if (game == null || end != null) return; if (pause != null) { pause.RemoveFromHierarchy(); pause = null; return; }
            pause = El(root, "fill"); pause.style.backgroundColor = new Color(.10f, .06f, .20f, .55f); var s = El(pause, "panel sheet"); s.style.width = 560; Txt(s, "Pauza", "h1"); Txt(s, app.Offline ? "Mecz stoi w miejscu." : "Inni grają dalej.", "muted").style.marginBottom = 18; Btn(s, "Wróć do gry", TogglePause, "main").Focus(); Button vb = null; vb = Btn(s, "", () => { app.CycleVolume(); vb.text = VolText; }); vb.text = VolText; Btn(s, "Zakończ mecz", app.ToMenu).style.marginBottom = 0;
        }

        // ---------- touch ----------
        void TouchPad()
        {
            touch = El(hud, "fill"); Stick(false); Stick(true); var v = hud.Q(className: "vital"); v.style.left = StyleKeyword.Auto; v.style.bottom = StyleKeyword.Auto; v.style.left = 104; v.style.top = 14; v.style.scale = new Scale(new Vector3(.72f, .72f, 1)); v.style.transformOrigin = new TransformOrigin(0, 0); toast.style.bottom = 60;
            Tap("jump", 330, 44, b => Controls.tJump = b); (sk1, cv1, cd1) = Tap("drill", 330, 184, b => Controls.tDrill = b); (sk2, cv2, cd2) = Tap("foam", 176, 316, b => Controls.tFoam = b);
        }
        void Stick(bool right)
        {
            var s = El(touch, "stick"); s.pickingMode = PickingMode.Position; if (right) s.style.right = 48; else s.style.left = 48; var k = El(s, "knob"); if (right) k.AddToClassList("fire"); int id = -1;
            void Move(Vector2 p) { var d = (p - new Vector2(121, 121)) / 105; if (d.magnitude > 1) d.Normalize(); k.style.translate = new Translate(d.x * 82, d.y * 82); d.y = -d.y; if (right) Controls.stickAim = d; else Controls.stickMove = d; }
            void Up() { id = -1; k.style.translate = new Translate(0, 0); if (right) Controls.stickAim = default; else Controls.stickMove = default; }
            s.RegisterCallback<PointerDownEvent>(e => { if (id >= 0) return; id = e.pointerId; s.CapturePointer(id); Move(e.localPosition); e.StopPropagation(); }); s.RegisterCallback<PointerMoveEvent>(e => { if (e.pointerId == id) Move(e.localPosition); }); s.RegisterCallback<PointerUpEvent>(e => { if (e.pointerId == id) { s.ReleasePointer(id); Up(); } }); s.RegisterCallback<PointerCaptureOutEvent>(e => Up());
        }
        (VisualElement, VisualElement, Label) Tap(string icon, float right, float bottom, Action<bool> set)
        {
            var b = El(touch, "tbtn"); b.pickingMode = PickingMode.Position; b.style.right = right; b.style.bottom = bottom; Pic(b, icon); var c = El(b, "cover"); c.style.position = Position.Absolute; c.style.left = c.style.right = c.style.bottom = 0; c.style.backgroundColor = new Color(.1f, .05f, .18f, .7f); var l = Txt(b, "", "cd"); l.style.position = Position.Absolute; l.style.fontSize = 34;
            void Up() { set(false); b.RemoveFromClassList("down"); } b.RegisterCallback<PointerDownEvent>(e => { b.CapturePointer(e.pointerId); set(true); b.AddToClassList("down"); }); b.RegisterCallback<PointerUpEvent>(e => { b.ReleasePointer(e.pointerId); Up(); }); b.RegisterCallback<PointerCaptureOutEvent>(e => Up()); return (b, c, l);
        }
        void OnDisable() { Controls.stickAim = Controls.stickMove = default; Controls.tJump = Controls.tDrill = Controls.tFoam = false; }
    }
}
