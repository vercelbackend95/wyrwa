using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Wyrwa
{
    /// <summary>All screens: menu, bot level, wifi lobby, hero selection, in-game display, results and touch controls. Sizes are points on a screen 402 high.</summary>
    public sealed partial class Ui : MonoBehaviour
    {
        public VisualElement root; public PanelSettings panel; VisualElement screen, hud; App app; Camera cam;
        const float High = 402; static bool Web => Application.platform == RuntimePlatform.WebGLPlayer;     // a browser cannot open wifi rooms
        static readonly Color Bone = new Color32(234, 223, 200, 255), Lamp = new Color32(240, 201, 135, 255); static readonly Color[] Side = { new Color32(108, 196, 242, 255), new Color32(255, 74, 69, 255) };
        static readonly string[] LevelName = { "Łatwy", "Średni", "Trudny" };
        /// <summary>How good the bots are: 0 easy, 1 medium, 2 hard. The last choice is remembered.</summary>
        public static int BotLevel { get => Mathf.Clamp(PlayerPrefs.GetInt("botlevel", 1), 0, 2); set => PlayerPrefs.SetInt("botlevel", Mathf.Clamp(value, 0, 2)); }

        // ---------- small helpers ----------
        static VisualElement El(VisualElement p, string cls = "") => Add(p, new VisualElement { pickingMode = PickingMode.Ignore }, cls);
        static Label Txt(VisualElement p, string t, string cls = "") => Add(p, new Label(t) { pickingMode = PickingMode.Ignore }, cls);
        static E Add<E>(VisualElement p, E e, string cls) where E : VisualElement { foreach (var c in cls.Split(' ')) if (c != "") e.AddToClassList(c); p?.Add(e); return e; }
        /// <summary>White interface icon from UI/ikony (coloured by the style sheet), or a full-colour picture when there is none.</summary>
        static Texture2D Glyph(string n) { var t = Resources.Load<Texture2D>("UI/ikony/" + n); if (!t) t = Art.Icon(n); if (!t) t = Resources.Load<Texture2D>("UI/ikony/cel"); return t; }
        static VisualElement Pic(VisualElement p, Texture2D t, string cls = "pic") { var e = El(p, cls); e.style.backgroundImage = new StyleBackground(t); return e; }
        static VisualElement Sign(VisualElement p, string n, Color? c = null, string cls = "pic") { var e = Pic(p, Glyph(n), cls); if (c != null) e.style.unityBackgroundImageTintColor = c.Value; return e; }
        static Button Bare(VisualElement p, string t, Action a, string cls) { var b = new Button(() => { Sfx.I.Play("click", .5f); a(); }) { text = t }; b.RemoveFromClassList("unity-button"); return Add(p, b, cls); }
        /// <summary>A short button shows a piece of the stone at its own size instead of a squeezed whole.</summary>
        static Button Btn(VisualElement p, string t, Action a, string cls = "") { var b = Bare(p, t, a, "btn " + cls); b.RegisterCallback<GeometryChangedEvent>(e => b.EnableInClassList("short", e.newRect.width < 250)); return b; }
        static Button Square(VisualElement p, string icon, Action a, out Label cap) { var b = Bare(p, "", a, "square"); Sign(b, icon); cap = Txt(b, "", "cap"); return b; }
        static TextField Field(VisualElement p, string v, int max) { var f = new TextField { value = v, maxLength = max }; return Add(p, f, "field"); }
        /// <summary>Plays an entrance: the element starts in the given state and settles into its normal place.</summary>
        static E In<E>(E e, string from, int delay) where E : VisualElement { e.AddToClassList("a"); e.AddToClassList(from); e.schedule.Execute(() => e.RemoveFromClassList(from)).StartingIn(30 + delay); return e; }
        static void Blink(VisualElement e, string cls, int ms = 30) { e.AddToClassList(cls); e.schedule.Execute(() => e.RemoveFromClassList(cls)).StartingIn(ms); }
        static void Set(Label l, string t) { if (l.text != t) l.text = t; }
        static void Focus(VisualElement e) { if (!Controls.Touch) e.Focus(); }
        
        // Colours and names go by side, not by team number: 0 is the team of the player at this screen (always blue), 1 the other one (always red)
        static string Ink(int side) => side == 0 ? "blue-t" : "red-t"; static string SideName(int side) => side == 0 ? "Twoja drużyna" : "Przeciwnicy";

        public void Init(App a, Camera c)
        {
            app = a; cam = c; panel = Instantiate(Resources.Load<PanelSettings>("UI/Panel")); panel.referenceResolution = new Vector2Int(874, (int)High); panel.match = 1; var d = gameObject.AddComponent<UIDocument>(); d.panelSettings = panel; root = d.rootVisualElement; root.styleSheets.Add(Resources.Load<StyleSheet>("UI/Wyrwa")); root.AddToClassList("root");
            var v = Environment.GetCommandLineArgs(); int i = Array.IndexOf(v, "-safe"); if (i >= 0 && i + 1 < v.Length) { var q = v[i + 1].Split(','); fake = new Vector4(float.Parse(q[0]), 0, float.Parse(q[1]), float.Parse(q[2])); }     // pretend to have a notch: left, right, bottom
            skipLevel = Array.IndexOf(v, "-selftest") >= 0 && Array.IndexOf(v, "castles") < 0;
        }
        bool skipLevel;      // the automatic play test does not know the bot level step
        public void Clear() { root.Clear(); cross = null; Crosshair.Free(); safes.Clear(); root.EnableInClassList("touch", Controls.Touch); screen = hud = flicker = null; tags = null; game = null; joinList = null; lobbyBody = roomBack = null; select = null; heads.Clear(); pause = end = null; chips = null; order = null; news = null; ClearDuo(); }
        VisualElement Screen(string bg) { Clear(); screen = El(root, "fill"); if (bg != null) El(screen, "fill bg " + bg); return screen; }

        // ---------- notch, rounded corners, home bar ----------
        readonly List<VisualElement> safes = new List<VisualElement>(); Vector4 inset, fake;
        VisualElement Safe(VisualElement p) { var e = El(p, "fill"); safes.Add(e); Fit(e); return e; }
        void Fit(VisualElement e) { e.style.left = inset.x; e.style.top = inset.y; e.style.right = inset.z; e.style.bottom = inset.w; }
        void Update()
        {
            int sw = Mathf.Max(1, UnityEngine.Screen.width), sh = Mathf.Max(1, UnityEngine.Screen.height), tall = Mathf.Max((int)High, 700 * sh / sw); if (panel.referenceResolution.y != tall) panel.referenceResolution = new Vector2Int(874, tall);     // a tablet is less wide: shrink until 700 fit
            float k = tall / (float)sh; var r = UnityEngine.Screen.safeArea; var n = Vector4.Max(new Vector4(20, 0, 20, 12), Vector4.Max(fake, new Vector4(r.xMin, UnityEngine.Screen.height - r.yMax, UnityEngine.Screen.width - r.xMax, r.yMin) * k)); if ((n - inset).sqrMagnitude > .1f) { inset = n; foreach (var e in safes) Fit(e); }
            if (flicker != null) { float f = .90f + .10f * Mathf.PerlinNoise(Time.time * 2.3f, 0) + (Mathf.PerlinNoise(Time.time * .7f, 5) > .72f ? .05f * Mathf.PerlinNoise(Time.time * 11, 9) : 0); f = Mathf.Min(1, f + .06f); flicker.style.unityBackgroundImageTintColor = new Color(f, f * .985f, f * .97f, 1); }
        }

        // ---------- menu ----------
        VisualElement flicker, choices;
        public void Menu(string error)
        {
            var s = Screen("menu-bg"); var team = El(s, "squad"); In(El(team, "fill squad-back"), "from-right", 160); flicker = In(El(team, "fill squad-front"), "from-right", 40); El(s, "menu-shade"); var safe = Safe(s); var m = El(safe, "menu"); In(Pic(m, Art.Icon("logo"), "logo"), "from-big", 0);
            choices = El(m, "choices"); Choices(true); var r = In(El(m, "set"), "from-left", 260); var box = El(r, "nook named"); var f = Field(box, app.PlayerName, 14); f.RegisterValueChangedCallback(e => app.PlayerName = e.newValue); Txt(box, "Twoja nazwa", "cap");
            Label tc = null, vc = null; Square(r, "pad", () => { Controls.Touch = !Controls.Touch; root.EnableInClassList("touch", Controls.Touch); tc.text = TouchText; }, out tc); tc.text = TouchText; Square(r, "glos", () => { app.CycleVolume(); vc.text = VolText; }, out vc); vc.text = VolText;
            if (!Application.isMobilePlatform && !Web) Btn(safe, "Wyjdź", Application.Quit, "flat leave"); if (!string.IsNullOrEmpty(error)) { var e = Txt(m, error, "alert"); e.style.position = Position.Absolute; e.style.left = 334; e.style.top = 114; e.style.width = 250; }
        }
        static string TouchText => Controls.Touch ? "Dotyk" : "Klawiatura"; static string VolText => $"{Mathf.RoundToInt(AudioListener.volume * 100)}%";
        void Choices(bool first = false)
        {
            choices.Clear(); int d = first ? 90 : 0; Button Put(VisualElement p, string t, Action a, string cls) { var b = In(Btn(p, t, a, cls), "from-left", d); d += 45; return b; }
            Action host = null, join = null; OnlineActions(ref host, ref join); bool online = host != null && join != null; Focus(Put(choices, "Graj z botami", () => Choose(false), "main left"));
            if (Web) { if (online) { Put(choices, "Utwórz pokój online", host, "left"); Put(choices, "Dołącz kodem", join, "alt left"); } return; }
            VisualElement Pair() => El(choices, "pair");
            if (online) { var r = Pair(); Put(r, "Utwórz pokój online", host, "half"); Put(r, "Dołącz kodem", join, "alt half"); }
            if (Couch.Possible) { var r = online ? Pair() : choices; string cls = online ? "half" : "left"; Put(r, "Graj na 2 pady", () => app.OpenDuo(), cls); Put(r, "Gra po wifi", Wifi, "alt " + cls); }
            else if (online) Put(choices, "Gra po wifi", Wifi, "alt left"); else { Put(choices, "Utwórz pokój na wifi", () => Choose(true), "left"); Put(choices, "Dołącz do pokoju", () => app.OpenJoin(), "alt left"); }
        }
        /// <summary>Takes the place of the menu buttons: opening a room or joining one.</summary>
        void Ways(string title, string open, Action host, string enter, Action join)
        {
            choices.Clear(); var h = In(El(choices, "level-head"), "from-left", 0); Square(h, "wroc", () => Choices(), out _); Txt(h, title, "h1");
            var b = In(Btn(choices, open, host, "left"), "from-left", 40); b.style.marginTop = 58; Focus(b); In(Btn(choices, enter, join, "alt left"), "from-left", 80);
        }
        VisualElement joinList; Label joinHint; string shownGames;
        public void Join(string error)
        {
            var s = Screen("menu-bg"); El(s, "fill shade soft"); var p = In(El(Safe(s), "panel wide"), "from-left", 0); Txt(p, "Pokoje w tej sieci wifi", "h1"); joinHint = Txt(p, "Szukam pokoi…", "muted wrap"); joinList = El(p); joinList.style.minHeight = 118; shownGames = null;
            if (!string.IsNullOrEmpty(error)) Txt(p, error, "alert"); Txt(p, "Pokoju nie widać? Wpisz adres, który gospodarz ma na ekranie.", "muted small wrap"); var r = El(p, "foot"); r.style.marginTop = 2; Btn(r, "Wróć", () => app.ToMenu()); var f = Field(El(r, "nook grow"), "", 21); Btn(r, "Połącz", () => app.JoinAddress(f.value), "alt");
        }
        public void Games(List<FoundGame> l)
        {
            if (joinList == null) return; string key = ""; foreach (var g in l) key += g.name + g.address + g.players + g.inMatch; if (key == shownGames) return; shownGames = key; joinList.Clear(); joinHint.text = "Szukam pokoi… Gospodarz musi być w tej samej sieci wifi i mieć otwarty pokój."; joinHint.style.display = l.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            foreach (var g in l) { var r = El(joinList, "line room"); Txt(r, "Pokój gracza " + g.name, "name"); Txt(r, $"{g.players} z {g.max} graczy" + (g.inMatch ? ", trwa mecz" : ""), "state muted"); var b = Btn(r, "Dołącz", () => app.JoinGame(g.address), "main low"); b.SetEnabled(g.players < g.max); }
        }

        // ---------- in the match ----------
        sealed class Skill { public VisualElement box; public Label cd; public Dial dial; public bool ready = true; }
        sealed class Tag { public VisualElement box, fill, mute, ward; public Label name; public bool low; }
        sealed class Num { public Label l; public Vector3 at; public float t; }
        /// <summary>What crates gave him, as signs under his health: a shield while he wears armour, a flame with the seconds of frenzy that are left.</summary>
        sealed class Boons
        {
            readonly VisualElement ward, rage; readonly Label left; bool had; int shown;
            public Boons(VisualElement parent, string cls) { var b = El(parent, "boons " + cls); ward = El(b, "boon"); Sign(ward, "pancerz", Plate); rage = El(b, "boon"); Sign(rage, "szal", Rage); left = Txt(rage, ""); ward.style.display = rage.style.display = DisplayStyle.None; }
            public void Show(in PlayerState p)
            {
                bool on = p.alive && p.armor; if (on != had) { had = on; ward.style.display = on ? DisplayStyle.Flex : DisplayStyle.None; if (on) Blink(ward, "pop"); }
                int n = p.alive ? Mathf.CeilToInt(p.frenzy) : 0; if (n == shown) return; if (n > shown) Blink(rage, "pop"); shown = n; rage.style.display = n > 0 ? DisplayStyle.Flex : DisplayStyle.None; left.text = n.ToString();
            }
        }
        static readonly Color Plate = new Color32(214, 228, 240, 255), Rage = new Color32(255, 158, 72, 255); Boons boons;
        Session game; Label clock, sa, sb, hpNum, shots, goal, bigT, bigS, selT, doomTime; VisualElement life, aim, feed, under, toast, toastRow, select, layer, end, pause, help, curse, haunt; Blood blood; Fuse fuse; int shownA, shownB, shownGun; byte shownHero; float toastT, helpT, goT, curseIn; string selKey; static bool helped;
        readonly List<Skill> skills = new List<Skill>(); Tag[] tags; readonly List<Num> nums = new List<Num>(); readonly List<(VisualElement e, float t)> kills = new List<(VisualElement, float)>(); public bool Paused => pause != null;

        public void Match(Session s, MatchView v, bool canSkip)
        {
            Clear(); game = s; ClearSmith(); length = Arenas.Get(s.map.arena).rules().Duration; nums.Clear(); kills.Clear(); shownA = shownB = 0; goT = curseIn = 0; curse = toastRow = null; hud = El(root, "fill"); layer = El(hud, "fill"); if (s.second < 0 || Flagged) Arrows(s); haunt = El(hud, "fill haunt"); haunt.style.opacity = 0; tags = new Tag[Tune.MaxPlayers]; var h = Safe(hud); if (s.second < 0) cross = Add(root, new Crosshair(), "");
            if (s.second >= 0) { DuoMatch(s, h); return; }
            life = El(h, "life"); El(life, "bar"); blood = Add(life, new Blood(), "blood"); hpNum = Txt(life, "100", "hp"); avatar = Add(El(h, "avatar"), new Face(false, s.players[s.me].hero), "face"); boons = new Boons(h, ""); var pb = Square(h, "pauza", TogglePause, out _); pb.AddToClassList("pause"); pb.focusable = false;
            var top = ScoreBoard(hud, s); feed = El(h, "feed"); under = El(hud, "under"); FlagMatch(top); goal = Txt(under, Arenas.Get(s.map.arena).goal, "goal strip");
            var bg = El(hud, "big"); bigT = Txt(bg, "", "t g hit"); bigS = Txt(bg, "", "sub strip"); toast = El(h, "toast"); Pads(h, s.players[s.me].hero);
            help = null; if (!Controls.Touch && !helped) { helped = true; helpT = 14; help = El(h, "help strip"); foreach (var l in new[] { "A i D: bieg, spacja: skok", "Mysz: celowanie i strzał", "Shift, E, Q: umiejętności" }) Txt(help, l); }
            Select(s, canSkip, true);
        }

        /// <summary>Pointers to the flags, to team mates and to the opponents they see. They count on a screen 900 high, this display is 402 high.
        /// They keep clear of whatever is added after them, so this comes right after the layer with the name tags.</summary>
        void Arrows(Session s)
        {
            const float k = High / 900; var a = new AllyArrows(hud, cam, s, Flagged, s.second < 0); a.style.right = a.style.bottom = StyleKeyword.Auto; a.style.width = a.style.height = Length.Percent(100 / k);
            a.style.transformOrigin = new TransformOrigin(0, 0); a.style.scale = new Scale(new Vector3(k, k, 1));
        }

        bool skippable;
        void Select(Session s, bool canSkip, bool first)
        {
            skippable = canSkip; select?.RemoveFromHierarchy(); selKey = SelKey(s); var me = s.players[s.me]; var hero = Heroes.All[me.hero]; select = El(root, "fill"); El(select, "fill bg pick-bg"); E M<E>(E e, string f, int wait) where E : VisualElement => first ? In(e, f, wait) : e;
            El(select, "select-shade"); M(Pic(El(El(Safe(select), "fill"), "stand"), Art.Icon(hero.art), "hero"), "from-big", 0); var p = Safe(select); Txt(p, "Wybierz bohatera", "g pick-title"); var l = El(p, "mates"); Txt(l, "Twoja drużyna", "cap " + Ink(0)); string rivals = ""; int d = 80;
            for (int i = 0; i < s.players.Length; i++)
            {
                if (s.names[i] == null || !s.players[i].used || Boss(s, i)) continue; if (s.Side(s.players[i].team) != 0) { rivals += (rivals == "" ? "" : ", ") + s.names[i].Replace(' ', '\u00a0'); continue; }
                var b = M(El(l, "seat blue mate"), "from-left", d += 50); Add(El(b, "niche"), new Face(true, s.players[i].hero) { whole = true }, "face"); var w = El(b); Txt(w, s.names[i] + (i == s.me ? " (ty)" : ""), "n"); Txt(w, Heroes.All[s.players[i].hero].name, "s");
            }
            if (rivals != "") { Txt(l, SideName(1), "cap foes " + Ink(1)); Txt(l, rivals, "rivals"); } Button mine = null; var tiles = El(p, "tiles");
            for (int i = 0; i < Heroes.All.Length; i++) { if (Heroes.All[i].boss) continue; byte n = (byte)i; var b = Bare(tiles, "", () => app.PickHero(n), "tile" + (i == me.hero ? " on" : "")); Add(b, new Face(true, n) { whole = true }, "face"); Txt(b, Heroes.All[i].name, "cap"); b.tooltip = Heroes.All[i].name; if (i == me.hero) mine = b; }
            if (!first) Focus(mine);
            var fu = El(p, "fuse"); fuse = Add(fu, new Fuse(), "fill"); selT = Txt(fu, Mathf.CeilToInt(Mathf.Max(0, s.timer)).ToString(), "count hit"); var c = M(El(p, "sheet"), "from-right", 120); Txt(c, hero.name, "h1"); Txt(c, hero.title, "title");
            void Row(string icon, string n, string t, string about) { var r = El(c, "skill-row" + (about == "" ? " slim" : "")); Sign(El(r, "niche"), icon); var w = El(r, "about"); var o = El(w, "row"); Txt(o, n, "n"); Txt(o, t, "t"); if (about != "") Txt(w, about, "say wrap"); }
            Row(hero.weaponIcon, hero.weapons[0].name, "", ""); foreach (var k in hero.skills) Row(k.icon, k.name, k.cooldown > 0 ? $"{k.cooldown:0.#} s" : "bez czekania", k.text ?? "");
            if (canSkip) { var go = M(Btn(p, "Graj od razu", () => app.SkipSelect(), "main pick go"), "from-right", 200); if (first) Focus(go); }
        }
        static string SelKey(Session s) { string k = ""; for (int i = 0; i < s.players.Length; i++) if (s.players[i].used) k += s.names[i] + s.players[i].team + "." + s.players[i].hero + (i == s.me ? "!" : "|"); return k; }

        public void OnEvent(GameEvent e)
        {
            if (game == null) return; if (e.a != e.b && (e.type == Ev.Hurt && e.b == game.me || e.type == Ev.Kill && e.a == game.me)) cross?.Hit(e.type == Ev.Kill);
            switch (e.type)
            {
                case Ev.Kill:
                    {
                        var k = In(El(feed, "kill"), "from-right", 0); if (e.a >= 0 && e.a != e.b) Txt(k, game.names[e.a], Boss(game, e.a) ? "bone-t" : Ink(game.Side(game.players[e.a].team))); Sign(k, Heroes.KillIcon((Cause)e.kind) ?? "czaszka", Bone); Txt(k, game.names[e.b], Ink(game.Side(game.players[e.b].team))); kills.Add((k, 5)); if (kills.Count > 3) { kills[0].e.RemoveFromHierarchy(); kills.RemoveAt(0); }
                        if (game.second < 0 && e.a == game.me && e.b != game.me) Toast(Art.Icon("skull"), "Pokonany: " + game.names[e.b], Bone, true); break;
                    }
                case Ev.Hurt: if (e.b == game.me || e.a == game.me || game.Local(e.b) || game.Local(e.a)) { var l = Txt(layer, Mathf.Max(1, Mathf.RoundToInt(e.value)).ToString(), "dmg"); l.style.color = game.Local(e.a) && !game.Local(e.b) ? Lamp : Color.white; l.style.fontSize = Mathf.Lerp(18, 28, e.value / 60); nums.Add(new Num { l = l, at = new Vector3(e.pos.x + UnityEngine.Random.Range(-.5f, .5f), e.pos.y + 1, 0) }); } break;
                case Ev.Pickup:
                    if (!game.Local(e.a)) break; int r = Mathf.Min(e.kind, (byte)3);
                    if (e.b == (sbyte)CrateContent.Weapon) { var own = Heroes.All[game.players[e.a].hero]; Toast(Art.Icon(own.weaponIcon + r), $"{own.weapons[r].name}, strzały: {own.weapons[r].shots}", Color.Lerp(Art.Rarity[r], Color.white, .5f)); } else if (e.b == (sbyte)CrateContent.Medkit) Toast(Art.Icon("medkit"), $"Apteczka: +{Tune.MedkitHeal:0} zdrowia", Bone);
                    else if (e.b == (sbyte)CrateContent.Armor) Toast(Art.Icon("armor"), "Pancerz: zatrzyma jeden mocny cios", Bone); else if (e.b == (sbyte)CrateContent.Frenzy) Toast(Art.Icon("frenzy"), $"Szał na {Tune.FrenzyTime:0} s: szybszy bieg i ataki", Bone); else Toast(Art.Icon("bomb"), "To była bomba!", Lamp); break;
                case Ev.ArmorBreak: if (game.Local(e.a)) Toast(Art.Icon("armor"), "Pancerz przyjął cios i pękł", Bone); break;
                case Ev.SmithIn: case Ev.SmithDown: SmithEvent(e); break;
                case Ev.HoardIn: case Ev.HoardOut: case Ev.HoardLoot: case Ev.HoardShut: case Ev.HoardLooted: HoardEvent(e); break;
                case Ev.FlagTaken: case Ev.FlagDropped: case Ev.FlagHome: case Ev.FlagScored: case Ev.Overtime: FlagEvent(e); break;
                case Ev.PhaseChange: if (e.kind == (byte)Phase.Playing) { goT = 1.1f; Sfx.I.Play("go", .8f, .3f); } if (e.kind == (byte)Phase.Ended) { Sfx.I.Play(game.winner == game.players[game.me].team || Versus && game.winner < 2 ? "win" : "lose", .9f); } break;
            }
        }
        void Toast(Texture2D icon, string t, Color c, bool great = false) { toast.Clear(); toastRow = El(toast, "row slamin pre" + (great ? " great g" : "")); Pic(toastRow, icon); Txt(toastRow, t).style.color = c; var r = toastRow; r.schedule.Execute(() => r.RemoveFromClassList("pre")).StartingIn(30); toastT = great ? 1.8f : 2.2f; }
        /// <summary>True when the pointer is over a button, so pressing it does not also fire.</summary>
        public bool OverButton { get { var m = UnityEngine.InputSystem.Mouse.current; if (m == null || root?.panel == null) return false; var p = m.position.ReadValue(); p.y = UnityEngine.Screen.height - p.y; return root.panel.Pick(RuntimePanelUtils.ScreenToPanel(root.panel, p)) is Button; } }

        public void Tick(float dt)
        {
            if (game == null) return; var g = game; var p = g.players[g.me]; bool sel = g.phase == Phase.HeroSelect;
            cross?.Tick(g, cam, (g.phase == Phase.DropIn || g.phase == Phase.Playing) && pause == null && Controls.ByMouse && Application.isFocused && !OverButton, dt);
            if (select != null) { if (!sel) { select.RemoveFromHierarchy(); select = null; } else { if (SelKey(g) != selKey) Select(g, skippable, false); float t = Mathf.Max(0, g.timer); string n = Mathf.CeilToInt(t).ToString(); fuse.Show(t / Tune.HeroSelectTime, t < 5); if (selT.text != n) { selT.text = n; selT.EnableInClassList("late", t < 5); if (t < 5) { Sfx.I.Play("tick", .5f); Blink(selT, "pop"); } } } }
            hud.style.display = sel ? DisplayStyle.None : DisplayStyle.Flex; if (sel) return; if (g.second < 0 && p.hero != shownHero && p.used) { var parent = pads.parent; pads.RemoveFromHierarchy(); Pads(parent, p.hero); avatar.Show(p.hero); }
            float left = g.phase == Phase.Playing ? Mathf.Max(0, g.timer) : g.phase == Phase.DropIn ? length : 0; Set(clock, $"{(int)left / 60}:{(int)left % 60:00}"); clock.EnableInClassList("late", g.phase == Phase.Playing && left < 30); Pop(sa, g.score[g.Own], ref shownA); Pop(sb, g.score[1 - g.Own], ref shownB); ScoreTick();
            if (g.second >= 0) DuoTick(dt); else {
            // health: the bar gives way to the clock on narrow screens
            float bar = Mathf.Min(172, root.layout.width * .5f - 232 - inset.x), hp = p.alive ? Mathf.Max(0, p.hp) : 0; if (bar > 60) life.style.width = bar + 20; else bar = 172; blood.Show(hp / Tune.MaxHp, dt); Set(hpNum, Mathf.CeilToInt(hp).ToString()); float full = hp / Tune.MaxHp * (bar - 12); hpNum.EnableInClassList("out", full < 36); hpNum.style.left = full < 36 ? 23 + full : 27; boons.Show(p);
            if (shownGun != p.weapon) { shownGun = p.weapon; aim.style.unityBackgroundImageTintColor = p.weapon == 0 ? Lamp : Color.Lerp(Art.Rarity[p.weapon], Color.white, .35f); Blink(aim.parent.parent, "pop"); } Set(shots, p.weapon == 0 || p.Golden ? "" : p.shots.ToString());
            Curse(p.alive ? p.silence : 0, dt); var def = Heroes.All[p.hero].skills;
            for (int i = 0; i < skills.Count && i < def.Length; i++) { var k = skills[i]; float cd = p.Cd(i); bool ready = cd <= 0; if (ready != k.ready) { k.ready = ready; k.box.EnableInClassList("wait", !ready); if (ready && p.alive && p.silence <= 0) Blink(k.box, "pop"); } k.dial.Show(def[i].cooldown > 0 ? cd / def[i].cooldown : 0); k.box.EnableInClassList("lit", p.alive && (Heroes.Rules(p.hero)?.Lit(p, def[i].kind) ?? false)); Set(k.cd, ready ? "" : Mathf.CeilToInt(cd).ToString()); k.box.EnableInClassList("locked", p.silence > 0); }
            }
            FlagTick(dt); SmithTick(dt); goT -= dt; string big = "", sub = ""; bool word = false; if (g.phase == Phase.DropIn) big = Mathf.CeilToInt(Mathf.Max(.01f, g.timer)).ToString(); else if (goT > 0) big = "Start!"; else if (g.phase == Phase.Playing && !p.alive && g.second < 0) { big = "Odpadasz"; sub = $"Wracasz za {Mathf.CeilToInt(Mathf.Max(0, p.respawn))} s"; } else if (g.phase == Phase.Playing && shoutT > 0) { big = shoutBig; sub = shoutSub; word = chips != null; }
            bigT.parent.EnableInClassList("flagword", word); bigT.parent.EnableInClassList("low", word && news != null);      // whoever brought the flag stands in the middle: these words keep out of his way
            if (bigT.text != big) { bigT.text = big; bigT.EnableInClassList("fall", big == "Odpadasz"); if (big != "") Blink(bigT, "pop"); } Set(bigS, sub); bigS.style.display = sub == "" ? DisplayStyle.None : DisplayStyle.Flex;
            if (goal != null && g.phase == Phase.Playing && g.timer < length - 10) { var o = goal; goal = null; o.AddToClassList("gone"); o.schedule.Execute(() => o.RemoveFromHierarchy()).StartingIn(450); }
            if (toastRow != null) { toastT -= dt; if (toastT < .25f) toastRow.AddToClassList("out"); if (toastT <= 0) { toastRow.RemoveFromHierarchy(); toastRow = null; } }
            if (help != null) { helpT -= dt; if (helpT < .6f || g.phase == Phase.Ended) help.AddToClassList("gone"); if (helpT <= 0) { help.RemoveFromHierarchy(); help = null; } }
            for (int i = kills.Count - 1; i >= 0; i--) { var (e, t) = kills[i]; t -= dt; kills[i] = (e, t); if (t < .3f) e.style.opacity = 0; if (t < 0) { e.RemoveFromHierarchy(); kills.RemoveAt(i); } }
            Tags(); for (int i = nums.Count - 1; i >= 0; i--) { var n = nums[i]; n.t += dt; if (n.t > .85f) { n.l.RemoveFromHierarchy(); nums.RemoveAt(i); continue; } Place(n.l, n.at + Vector3.up * (1.7f * (1 - Mathf.Pow(1 - n.t / .85f, 3)))); float z = 1 + .6f * Mathf.Pow(Mathf.Clamp01(1 - n.t / .16f), 2); n.l.style.scale = new Scale(new Vector3(z, z, 1)); n.l.style.opacity = Mathf.Clamp01((.85f - n.t) * 4); }
            if (g.phase == Phase.Ended && end == null && g.timer < Tune.EndTime - 1.6f) End();
        }
        /// <summary>Doom took hold of this player: sign and words under the clock, seconds over the locked skills, violet at the edges of the screen.</summary>
        void Curse(float silence, float dt)
        {
            bool on = silence > 0; if (on && curse == null) { var c = curse = El(null, "curse slamin pre"); under.Insert(0, c); Sign(c, "doom"); Txt(c, "Doom: bez umiejętności"); c.schedule.Execute(() => c.RemoveFromClassList("pre")).StartingIn(30); }
            if (!on && curse != null) { var c = curse; curse = null; c.AddToClassList("out"); c.schedule.Execute(() => c.RemoveFromHierarchy()).StartingIn(240); }
            curseIn = Mathf.MoveTowards(curseIn, on ? 1 : 0, dt * (on ? 5 : 3)); haunt.style.opacity = curseIn * (.40f + .14f * Mathf.Sin(Time.time * 2.6f)); Set(doomTime, on ? Mathf.CeilToInt(silence).ToString() : "");
        }
        float length;      // of a match on this map, in seconds
        void Pop(Label l, int v, ref int shown) { if (v == shown) return; shown = v; l.text = v.ToString(); Blink(l, "pop"); }
        bool Place(VisualElement e, Vector3 w) { var v = cam.WorldToViewportPoint(w); var r = root.layout; e.style.left = v.x * r.width; e.style.top = (1 - v.y) * r.height; return v.x > -.05f && v.x < 1.05f && v.y > -.05f && v.y < 1.05f; }
        void Tags()
        {
            for (int i = 0; i < tags.Length && i < game.players.Length; i++)
            {
                var p = game.players[i]; if (!p.used || Boss(game, i)) continue; var t = tags[i];
                if (t == null) { t = tags[i] = new Tag { box = El(layer, "tag") }; t.mute = Sign(t.box, "doom", null, i != game.me && p.team == game.players[game.me].team ? "pic mute high" : "pic mute"); var line = El(t.box); t.name = Txt(line, game.names[i], "who"); t.name.style.color = i == game.me ? new Color(1, .97f, .90f) : Side[game.Side(p.team)]; if (game.second >= 0 && game.Local(i)) Badge(t.name, i); t.ward = Sign(line, "pancerz", Plate, "pic ward"); t.fill = El(El(t.box, "bar")); t.fill.style.backgroundColor = Side[game.Side(p.team)]; }
                Set(t.name, game.names[i]); bool on = p.alive && Place(t.box, new Vector3(p.pos.x, p.pos.y + 3.0f, 0)); if (on && game.second >= 0) Dodge(t, p); t.box.style.display = on ? DisplayStyle.Flex : DisplayStyle.None; if (on) { t.fill.style.width = Length.Percent(p.hp); t.mute.style.display = p.silence > 0 ? DisplayStyle.Flex : DisplayStyle.None; t.ward.style.display = p.armor ? DisplayStyle.Flex : DisplayStyle.None; }
            }
        }

        void End()
        {
            end = El(root, "fill shade"); var s = In(El(Safe(end), "panel result"), "from-big", 0); bool draw = game.winner == 2, won = game.winner == game.players[game.me].team; Txt(s, draw ? "Remis" : Versus ? (won ? "Wygrywa Gracz 1!" : "Wygrywa Gracz 2!") : won ? "Wygrana!" : "Przegrana", "h1").style.fontSize = 46;
            // One column for each team: its score, then its people, the best one first
            bool flags = Flagged; int Worth(int i) => (flags ? game.players[i].caps * 10000 : 0) + game.players[i].kills * 10 + (flags ? game.players[i].returns : 0); var tl = El(s, "tally");
            for (int side = 0; side < 2; side++)
            {
                int team = side == 0 ? game.Own : 1 - game.Own; var col = El(tl, "col" + (side == 0 ? " gap" : "")); var b = El(col, "sum " + (side == 0 ? "blue-b" : "red-b")); Txt(b, Versus ? "Drużyna gracza " + (side + 1) : SideName(side)); Txt(b, game.score[team].ToString(), "n");
                int face = -1; Label Tr(string cls, string a, params string[] v) { var r = El(col, "tr " + cls + (flags ? " many" : "")); if (face >= 0) Add(r, new Face(true, (byte)face) { whole = true }, "face"); var n = Txt(r, a, "nm"); foreach (var q in v) Txt(r, q, "num"); return n; }
                if (flags) Tr("head", "Gracz", "Flagi", "Zwroty", "Elimin.", "Porażki"); else Tr("head", "Gracz", "Eliminacje", "Porażki"); var o = new List<int>(); for (int i = 0; i < game.players.Length; i++) if (game.players[i].used && game.players[i].team == team) o.Add(i); o.Sort((x, y) => Worth(y) - Worth(x));
                foreach (var i in o) { var q = game.players[i]; face = q.hero; string cls = game.Local(i) ? "me" : ""; (flags ? Tr(cls, game.names[i], q.caps.ToString(), q.returns.ToString(), q.kills.ToString(), q.deaths.ToString()) : Tr(cls, game.names[i], q.kills.ToString(), q.deaths.ToString())).AddToClassList(Ink(side)); }
            }
            var bt = El(s, "foot"); if (app.Offline) { Btn(bt, "Menu", () => app.ToMenu(), "alt"); Focus(Btn(bt, "Jeszcze raz", () => app.Again(), "main low grow")); } else Txt(bt, "Za chwilę wracamy do pokoju", "muted").style.marginLeft = 12;
        }
        public void TogglePause()
        {
            if (game == null || end != null) return; if (pause != null) { pause.RemoveFromHierarchy(); pause = null; return; }
            pause = El(root, "fill shade"); var s = In(El(Safe(pause), "panel narrow"), "from-big", 0); s.AddToClassList("quick"); Txt(s, "Pauza", "h1"); if (Couch.Lost >= 0 && game.second >= 0) Txt(s, $"Pad gracza {Couch.Lost + 1} jest rozłączony. Włącz go i wciśnij na nim A.", "alert"); if (!app.Offline) Txt(s, "Inni grają dalej.", "muted"); var f = El(s); f.style.marginLeft = f.style.marginRight = f.style.marginBottom = -10;
            Focus(Btn(f, "Wróć do gry", TogglePause, "main low")); Button vb = null; vb = Btn(f, "", () => { app.CycleVolume(); vb.text = "Dźwięk " + VolText; }); vb.text = "Dźwięk " + VolText; Btn(f, "Zakończ mecz", () => app.ToMenu(), "alt");
        }

        // ---------- shooting stick, jump and one button for each skill on an arc around the thumb ----------
        VisualElement pads; Face avatar; Crosshair cross; const float ShootX = 60, ShootY = 84;     // from the lower right corner of the safe area
        void Pads(VisualElement parent, byte hero)
        {
            shownHero = hero; skills.Clear(); pads = new VisualElement { pickingMode = PickingMode.Ignore }; pads.AddToClassList("fill"); parent.Insert(0, pads); var def = Heroes.All[hero].skills;
            var sh = Round("shoot", ShootX, ShootY, 116, "Mysz"); var a = El(sh, "aim"); aim = Sign(a, "cel"); shots = Txt(sh, "", "shots"); shownGun = -1; var j = Round("jump", 152, 64, 84, "Spacja"); Sign(j, "skok"); if (Controls.Touch) { Stick(sh, a, 46, 26, true); Hold(j, b => Controls.tJump = b); MoveStick(); }
            for (int i = 0; i < def.Length; i++)
            {
                float w = (145 - 35 * i) * Mathf.Deg2Rad; int n = i; var b = Round("skill", ShootX - 104 * Mathf.Cos(w), ShootY + 104 * Mathf.Sin(w), 70, i == 0 ? "Shift" : i == 1 ? "E" : "Q"); var k = new Skill { box = b, dial = new Dial() }; k.dial.AddToClassList("fill"); b.Insert(1, k.dial); Sign(b, def[i].icon, null, "pic icon"); k.cd = Txt(b, "", "cd"); El(b, "flash"); Sign(El(b, "lock"), "doom"); b.Q(className: "keycap")?.BringToFront(); skills.Add(k);
                if (Controls.Touch) Hold(b, on => { if (n == 0) Controls.tDrill = on; else if (n == 1) Controls.tFoam = on; else Controls.tSkill3 = on; if (on && b.ClassListContains("locked")) { b.AddToClassList("shake-l"); b.schedule.Execute(() => { b.RemoveFromClassList("shake-l"); b.AddToClassList("shake-r"); }).StartingIn(45); b.schedule.Execute(() => b.RemoveFromClassList("shake-r")).StartingIn(90); } });
            }
            if (!Controls.Touch)
            {   // on a keyboard these only show what is ready: smaller, and no jump button
                j.style.display = DisplayStyle.None; pads.style.transformOrigin = new TransformOrigin(Length.Percent(100), Length.Percent(100)); pads.style.scale = new Scale(new Vector2(.72f, .72f));
            }
            doomTime = Txt(pads, "", "doom-time"); doomTime.style.right = 34; doomTime.style.bottom = 224;
        }
        VisualElement Round(string cls, float right, float bottom, float size, string key) { var b = El(pads, "round " + cls); b.style.width = b.style.height = size; b.style.right = right - size / 2; b.style.bottom = bottom - size / 2; El(b, "stone"); if (!Controls.Touch) Txt(b, key, "keycap"); return b; }
        void MoveStick() { var s = El(pads); s.style.position = Position.Absolute; s.style.width = s.style.height = 190; s.style.left = 78 - 95; s.style.bottom = 90 - 95; s.style.alignItems = Align.Center; s.style.justifyContent = Justify.Center; var m = El(s, "move row"); m.style.width = m.style.height = 128; m.style.justifyContent = Justify.Center; El(m, "stone"); Stick(s, El(m, "knob"), 46, 34, false); }
        void Stick(VisualElement s, VisualElement knob, float reach, float travel, bool right)
        {
            s.pickingMode = PickingMode.Position; int id = -1;
            void Move(Vector2 p) { var d = (p - new Vector2(s.layout.width, s.layout.height) * .5f) / reach; if (d.magnitude > 1) d.Normalize(); knob.style.translate = new Translate(d.x * travel, d.y * travel); d.y = -d.y; if (right) Controls.stickAim = d; else Controls.stickMove = d; }
            void Up() { id = -1; knob.style.translate = new Translate(0, 0); s.RemoveFromClassList("down"); if (right) Controls.stickAim = default; else Controls.stickMove = default; }
            s.RegisterCallback<PointerDownEvent>(e => { if (id >= 0) return; id = e.pointerId; s.CapturePointer(id); if (right) s.AddToClassList("down"); Move(e.localPosition); e.StopPropagation(); }); s.RegisterCallback<PointerMoveEvent>(e => { if (e.pointerId == id) Move(e.localPosition); }); s.RegisterCallback<PointerUpEvent>(e => { if (e.pointerId == id) { s.ReleasePointer(id); Up(); } }); s.RegisterCallback<PointerCaptureOutEvent>(e => Up());
        }
        static void Hold(VisualElement b, Action<bool> set)
        {
            b.pickingMode = PickingMode.Position; void Up() { set(false); b.RemoveFromClassList("down"); }
            b.RegisterCallback<PointerDownEvent>(e => { b.CapturePointer(e.pointerId); set(true); b.AddToClassList("down"); }); b.RegisterCallback<PointerUpEvent>(e => { b.ReleasePointer(e.pointerId); Up(); }); b.RegisterCallback<PointerCaptureOutEvent>(e => Up());
        }
        void OnDisable() { Controls.stickAim = Controls.stickMove = default; Controls.tJump = Controls.tDrill = Controls.tFoam = Controls.tSkill3 = false; }

        // ---------- shapes drawn by the game ----------
        abstract class Drawn : VisualElement
        {
            protected Drawn() { pickingMode = PickingMode.Ignore; generateVisualContent += c => { if (contentRect.width > 1) Draw(c, contentRect.width, contentRect.height); }; }
            protected abstract void Draw(MeshGenerationContext c, float w, float h);
            protected static void Poly(Painter2D p, Color c, params Vector2[] v) { p.fillColor = c; p.BeginPath(); p.MoveTo(v[0]); for (int i = 1; i < v.Length; i++) p.LineTo(v[i]); p.ClosePath(); p.Fill(); }
            protected static Vector2 V(float x, float y) => new Vector2(x, y);
        }
        /// <summary>Health: bone that breaks off. What was just lost stays white for a moment, then turns to dark blood.</summary>
        sealed class Blood : Drawn
        {
            float v = 1, lag = 1, t = 9; bool low;
            public void Show(float hp, float dt) { t += dt; if (hp < v - .001f) { if (t > .55f) lag = v; t = 0; } else if (hp > lag) lag = hp; bool move = t < .6f || hp != v || low; v = hp; low = hp > 0 && hp < .3f; if (move || low) MarkDirtyRepaint(); }
            protected override void Draw(MeshGenerationContext c, float w, float h)
            {
                var p = c.painter2D; float beat = low ? .5f + .5f * Mathf.Cos(Time.time * Mathf.PI * 2 / .8f) : 0; Color blood = low ? Color.Lerp(new Color32(109, 7, 22, 255), new Color32(160, 13, 32, 255), beat) : (Color)new Color32(61, 7, 14, 255);
                void Bar(float to, Color a, Color b) { float x = to * w; if (x < 1) return; float k = Mathf.Min(6, x); Poly(p, a, V(0, 0), V(x - k * .4f, 0), V(x, h * .38f), V(x - k * .55f, h * .7f), V(0, h * .7f)); Poly(p, b, V(0, h * .7f), V(x - k * .55f, h * .7f), V(x - k, h), V(0, h)); }
                Bar(1, blood, Color.Lerp(blood, Color.black, .25f)); if (t < .55f && lag > v) { var l = Color.Lerp(Color.white, blood, (t - .3f) / .25f); Bar(lag, l, l); } Bar(v, low ? Color.Lerp(Bone, Color.white, .5f + .5f * beat) : Bone, new Color32(143, 133, 122, 255));
            }
        }
        /// <summary>Time to the start: a burning fuse.</summary>
        sealed class Fuse : Drawn
        {
            float v = 1; bool late; public void Show(float t, bool l) { v = Mathf.Clamp01(t); late = l; MarkDirtyRepaint(); }
            protected override void Draw(MeshGenerationContext c, float w, float h)
            {
                var p = c.painter2D; float len = w - 62; Vector2 At(float s) => V(4 + s * len, 27 + 5 * Mathf.Sin(s * 5.2f + .5f)); void Rope(float a, float b, float wide, Color col) { if (b - a < .01f) return; p.strokeColor = col; p.lineWidth = wide; p.lineCap = LineCap.Round; p.BeginPath(); p.MoveTo(At(a)); for (int i = 1; i <= 20; i++) p.LineTo(At(Mathf.Lerp(a, b, i / 20f))); p.Stroke(); }
                Rope(0, 1, 2.6f, new Color32(26, 18, 14, 255)); Rope(0, v, 8, new Color32(20, 14, 10, 255)); Rope(0, v, 5.4f, new Color32(178, 146, 98, 255)); p.strokeColor = new Color32(88, 64, 38, 255); p.lineWidth = 1.5f; p.lineCap = LineCap.Butt; for (float s = .03f; s < v; s += .05f) { var a = At(s); p.BeginPath(); p.MoveTo(a + V(-1.6f, -2.7f)); p.LineTo(a + V(1.6f, 2.7f)); p.Stroke(); }
                var o = At(v); float f = (.85f + .3f * Mathf.PerlinNoise(Time.time * 13, 0)) * (late ? 1.35f : 1), turn = Mathf.PerlinNoise(Time.time * 5, 3) * 1.4f; void Star(float r0, float r1, Color col) { var q = new Vector2[16]; for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8 + turn; q[i] = o + V(Mathf.Cos(a), Mathf.Sin(a)) * (i % 2 == 0 ? r0 * (i % 4 == 0 ? 1 : .72f) : r1); } Poly(p, col, q); }
                Star(15 * f, 6.5f * f, new Color32(214, 74, 18, 255)); Star(11.5f * f, 4.2f * f, new Color32(255, 190, 92, 255)); Star(6 * f, 2.6f * f, new Color32(255, 248, 226, 255));
            }
        }
        /// <summary>Wedge that shows how much of a cooldown is left.</summary>
        sealed class Dial : Drawn
        {
            float v; public void Show(float t) { t = Mathf.Clamp01(t); if (Mathf.Abs(t - v) < .004f && (t > 0 || v == 0)) return; v = t; MarkDirtyRepaint(); }
            protected override void Draw(MeshGenerationContext c, float w, float h) { if (v <= 0) return; var p = c.painter2D; p.fillColor = new Color32(98, 92, 80, 190); p.BeginPath(); p.MoveTo(V(w / 2, h / 2)); p.Arc(V(w / 2, h / 2), w / 2 - 12.5f, -90 - 360 * v, -90); p.ClosePath(); p.Fill(); }
        }
        /// <summary>Close-up of the hero's head, with the corner of the stone broken off.</summary>
        sealed class Face : Drawn
        {
            static readonly Rect Head = new Rect(0, 0, 1, 1);     // part of <hero>_face.png, from its lower left corner
            /// <summary>Nothing broken off: for faces that sit in a frame of their own.</summary>
            public bool whole; readonly bool big; byte hero; public Face(bool big, byte hero) { this.big = big; this.hero = hero; }
            public void Show(byte h) { if (h == hero) return; hero = h; MarkDirtyRepaint(); }
            protected override void Draw(MeshGenerationContext c, float w, float h)
            {
                var t = Art.Icon(Heroes.All[hero].art + "_face"); if (!t) return; var q = whole ? new[] { V(0, 1), V(0, 0), V(.5f, 0), V(1, 0), V(1, .5f), V(1, 1) } : big ? new[] { V(0, 1), V(0, 0), V(.60f, 0), V(.72f, .27f), V(1, .36f), V(1, 1) } : new[] { V(0, 1), V(0, .02f), V(.55f, 0), V(.60f, .20f), V(1, .33f), V(1, 1) }; var m = c.Allocate(6, 12, t); var v = new Vertex[6];
                for (int i = 0; i < 6; i++) v[i] = new Vertex { position = new Vector3(q[i].x * w, q[i].y * h, Vertex.nearZ), tint = Color.white, uv = new Vector2(Head.x + q[i].x * Head.width, Head.y + (1 - q[i].y) * Head.height) }; m.SetAllVertices(v); m.SetAllIndices(new ushort[] { 0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 5 });
            }
        }
    }
}
