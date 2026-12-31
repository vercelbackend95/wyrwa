using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Wyrwa
{
    /// <summary>Runs only with "-selftest folder": plays through every screen with no window and saves pictures.</summary>
    public sealed partial class SelfTest : MonoBehaviour
    {
        public static Func<Session, PlayerInput> Drive; string dir; Camera cam; Ui ui; App app; RenderTexture a, b; int w = 1600, h = 900; int errors;
        static string Arg(string n) { var v = Environment.GetCommandLineArgs(); int i = Array.IndexOf(v, n); return i >= 0 && i + 1 < v.Length ? v[i + 1] : null; }
        public void Begin(App app, Camera cam, Ui ui)
        {
            dir = Arg("-selftest"); if (dir == null) { Destroy(this); return; } this.app = app; this.cam = cam; this.ui = ui; if (Arg("-size") is string z) { var q = z.Split('x'); w = int.Parse(q[0]); h = int.Parse(q[1]); }
            Directory.CreateDirectory(dir); if (Arg("-plan") == "input") { AudioListener.volume = 0; Application.logMessageReceived += (m, s, t) => { if (t == LogType.Error || t == LogType.Exception) errors++; }; StartCoroutine(RealInput()); return; } a = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; b = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.aspect = w / (float)h; ui.panel.targetTexture = b; ui.panel.clearColor = true; ui.panel.colorClearValue = Color.clear;
            AudioListener.volume = 0; Application.logMessageReceived += (m, s, t) => { if (t == LogType.Error || t == LogType.Exception) errors++; }; StartCoroutine(Arg("-plan") switch { "host" => Host(), "guest" => Guest(), "touch" => TouchRun(), "input" => RealInput(), "look" => LookRun(), "castles" => CastleRun(), "smith" => SmithRun(), "hoard" => HoardRun(), "load" => LoadRun(), "water" => WaterRun(), "cross" => CrossRun(), "views" => ViewsRun(), _ => Main() });
        }
        void Update() { if (Time.realtimeSinceStartup > 120) { Debug.LogError("SELFTEST timed out"); Application.Quit(4); enabled = false; } }
        IEnumerator Shot(string n) { yield return new WaitForEndOfFrame(); var rq = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = a }; UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, rq); Save(a, n + "_a"); Save(b, n + "_b"); }
        void Save(RenderTexture r, string n) { RenderTexture.active = r; var t = new Texture2D(r.width, r.height, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, r.width, r.height), 0, 0); t.Apply(); RenderTexture.active = null; File.WriteAllBytes(Path.Combine(dir, n + ".png"), t.EncodeToPNG()); Destroy(t); }
        Bot brain; uint last; PlayerInput keep;
        void Auto() { brain = null; Drive = s => { if (s is HostSession hs) { if (brain == null) brain = new Bot(s.me, 77) { skill = .7f }; if (hs.world.tick != last) { last = hs.world.tick; keep = brain.Think(hs.world); } return keep; } float t = Time.time; return new PlayerInput { move = (sbyte)(Mathf.Sin(t * .7f) > 0 ? 100 : -100), aim = t * 1.3f % 6.28f - 3.14f, buttons = Btn.Fire | (t % 1.1f < .3f ? Btn.Jump : 0) | (t % 5 < .1f ? Btn.Drill : 0) | (t % 7 < .1f ? Btn.Foam : 0) }; }; }
        IEnumerator Click(string text)
        {   // presses the button the way a keyboard or gamepad does; the "input" plan covers the mouse
            UnityEngine.UIElements.Button b = null; UnityEngine.UIElements.UQueryExtensions.Query<UnityEngine.UIElements.Button>(ui.root).ForEach(q => { if (q.text == text) b = q; }); if (b == null) { Debug.LogError("Button not found: " + text); yield break; }
            using (var e = UnityEngine.UIElements.NavigationSubmitEvent.GetPooled()) { e.target = b; b.SendEvent(e); } yield return null; yield return null;
        }
        void Quit(string n) { Debug.Log($"SELFTEST {n} done, errors {errors}"); Application.Quit(errors > 0 ? 3 : 0); }

        IEnumerator Main()
        {
            yield return new WaitForSeconds(2.5f); yield return Shot("1_menu"); yield return Click("Gra po wifi"); yield return Click("Dołącz do pokoju"); yield return new WaitForSeconds(.5f); yield return Shot("2_join"); yield return Click("Wróć"); yield return Click("Graj z botami"); yield return new WaitForSeconds(3); yield return Shot("3_select"); Auto(); yield return Click("Graj od razu"); yield return new WaitForSeconds(1.5f); yield return Shot("4_drop");
            float t0 = Time.realtimeSinceStartup; int f0 = Time.frameCount; float worst = 0; for (int i = 0; i < 5; i++) { for (int q = 0; q < 4; q++) yield return null; float e = Time.time + 5; while (Time.time < e) { worst = Mathf.Max(worst, Time.unscaledDeltaTime); yield return null; } yield return Shot("5_play" + i); }
            Debug.Log($"SELFTEST fps {(Time.frameCount - f0) / (Time.realtimeSinceStartup - t0):0} worst frame {worst * 1000:0} ms"); ui.TogglePause(); yield return new WaitForSeconds(.6f); yield return Shot("6_pause"); ui.TogglePause(); var h = Current as HostSession; h.world.score[0] = TeamDeathmatch.Goal; yield return new WaitForSeconds(3); yield return Shot("7_end"); Quit("main");
        }
        Session Current => (Session)typeof(App).GetField("session", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(app);
        /// <summary>In a real window: mouse and keyboard events go through the same path as a person's.</summary>
        IEnumerator RealInput()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; var m = Mouse.current ?? InputSystem.AddDevice<Mouse>(); var k = Keyboard.current ?? InputSystem.AddDevice<Keyboard>(); int moves = 0, downs = 0, ups = 0; Vector2 seen = default; ui.root.panel.visualTree.RegisterCallback<UnityEngine.UIElements.PointerMoveEvent>(q => { moves++; seen = q.position; }, UnityEngine.UIElements.TrickleDown.TrickleDown); ui.root.panel.visualTree.RegisterCallback<UnityEngine.UIElements.PointerDownEvent>(q => { downs++; Debug.Log($"SELFTEST down {q.position} button {q.button} target {q.target}"); }, UnityEngine.UIElements.TrickleDown.TrickleDown); ui.root.panel.visualTree.RegisterCallback<UnityEngine.UIElements.PointerUpEvent>(q => ups++, UnityEngine.UIElements.TrickleDown.TrickleDown); yield return new WaitForSeconds(1.5f);
            IEnumerator Mouse_(Vector2 p, bool down) { var st = new MouseState { position = p }; if (down) st = st.WithButton(MouseButton.Left); InputSystem.QueueStateEvent(m, st); yield return null; yield return null; }
            IEnumerator Press(string text) { UnityEngine.UIElements.Button b = null; UnityEngine.UIElements.UQueryExtensions.Query<UnityEngine.UIElements.Button>(ui.root).ForEach(q => { if (q.text == text) b = q; }); if (b == null) { Debug.LogError("No button " + text); yield break; } var c = b.worldBound.center; float s = Screen.height / ui.root.layout.height; var p = new Vector2(c.x * s, Screen.height - c.y * s); yield return Mouse_(p, false); yield return Mouse_(p, true); yield return Mouse_(p, false); }
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "w1.png")); yield return Press("Graj z botami"); yield return new WaitForSeconds(.5f); Debug.Log($"SELFTEST focus {Application.isFocused} moves {moves} downs {downs} ups {ups} seen {seen} mice {InputSystem.devices.Count}"); Debug.Log("SELFTEST mouse starts match: " + (Current.phase == Phase.HeroSelect && app.Offline && FindAnyObjectByType<MatchView>().demo == false)); yield return Press("Graj od razu"); yield return new WaitForSeconds(3.6f);
            var h = Current as HostSession; float x = h.players[0].pos.x; int shots = 0; h.world.players[0].shield = 20; bool left = x > 56; var ks = new KeyboardState(left ? Key.A : Key.D); InputSystem.QueueStateEvent(k, ks); float e = Time.time + .8f; float top = h.players[0].pos.y; while (Time.time < e) yield return null; Debug.Log($"SELFTEST keyboard run {h.players[0].pos.x - x:0.0}, shield {h.world.players[0].shield:0.0}");
            float y = h.players[0].pos.y; InputSystem.QueueStateEvent(k, new KeyboardState(Key.Space)); e = Time.time + .3f; while (Time.time < e) { top = Mathf.Max(top, h.players[0].pos.y); yield return null; } Debug.Log($"SELFTEST keyboard jump {top - y:0.0}"); InputSystem.QueueStateEvent(k, new KeyboardState());
            float cd = 0; yield return Mouse_(new Vector2(Screen.width * .7f, Screen.height * .4f), true); e = Time.time + 1.5f; while (Time.time < e) { cd = Mathf.Max(cd, h.world.players[0].fireCd); shots = Mathf.Max(shots, h.rockets.Count + h.world.tridents.Count); yield return null; } Debug.Log($"SELFTEST mouse fire: shots in the air {shots}, cooldown {cd:0.00}, aim {h.players[0].aim:0.00}"); ScreenCapture.CaptureScreenshot(Path.Combine(dir, "w2.png")); yield return Mouse_(new Vector2(Screen.width * .7f, Screen.height * .4f), false); InputSystem.QueueStateEvent(k, new KeyboardState(Key.Escape)); yield return null; yield return null; yield return null; Debug.Log("SELFTEST escape pauses: " + ui.Paused); yield return new WaitForSeconds(.4f); Quit("input");
        }
        /// <summary>Fixed cameras for judging the art. Pictures: menu, lobby-free; "-only name,name" limits which are taken.</summary>
        IEnumerator LookRun()
        {
            var only = Arg("-only")?.Split(','); bool Want(string n) => only == null || Array.IndexOf(only, n) >= 0;
            if (Want("menu")) { yield return new WaitForSeconds(2); yield return Shot("menu"); }
            yield return Click("Graj z botami"); if (Want("select")) { yield return new WaitForSeconds(2.5f); yield return Shot("select"); }
            var idle = new PlayerInput(); Drive = s => idle; yield return Click("Graj od razu"); yield return new WaitForSeconds(4); var w = (Current as HostSession).world;
            for (int i = 0; i < 4; i++) w.ReplaceIdle(i); w.Bench(4);
            void Put(int i, float x, float y, int face) { ref var p = ref w.players[i]; p.alive = true; p.hp = Tune.MaxHp; p.pos = new V2(x, y); p.vel = default; p.facing = (sbyte)face; p.aim = face > 0 ? .1f : Mathf.PI - .1f; p.shield = 0; p.weapon = 0; w.inputs[i] = new PlayerInput { aim = p.aim }; if (i == 0) idle = w.inputs[i]; }
            IEnumerator View(string n, float x, float y, float z, bool hud = false) { if (!Want(n)) yield break; MatchView.Look = new Vector3(x, y, z); yield return new WaitForSeconds(.45f); yield return Shot(hud ? n : "x_" + n); }
            Put(0, 53, 34, 1); Put(1, 58, 34, -1); Put(2, 30, 40, 1); Put(3, 31, 20, 1);
            yield return View("wide", 56, 34, 118); yield return View("surface", 52, 34.5f, 33); yield return View("left", 18, 37, 33); yield return View("bridges", 30, 51, 33); yield return View("tunnel", 31, 20.5f, 33); yield return View("hall", 56, 20, 33); yield return View("deep", 56, 9, 33); yield return View("deepside", 14, 8, 33);
            Put(0, 54.6f, 34, 1); Put(1, 57.4f, 34, -1); yield return new WaitForSeconds(.7f); yield return View("heroes", 56, w.players[0].pos.y + .9f, 10); Put(0, 53, 5.5f, 1); Put(1, 59, 5.5f, -1); yield return new WaitForSeconds(.8f); yield return View("heroesdeep", 56, w.players[0].pos.y + 1.6f, 14);
            // The devil's three skills, on the surface and in the dark
            foreach (var (tag, sx, sy) in new[] { ("", 52f, 34f), ("deep", 53f, 5.5f) })
            {
                IEnumerator Press(Btn b) { idle.buttons = b; yield return new WaitForSeconds(.06f); idle.buttons = 0; }
                IEnumerator Stage(float gap) { Put(0, sx, sy, 1); Put(1, sx + gap, sy, -1); w.players[0].hero = w.players[1].hero = 0; w.players[0].cd1 = w.players[0].cd2 = w.players[0].cd3 = 0; w.players[1].silence = 0; yield return new WaitForSeconds(.7f); w.players[0].aim = 0; idle.aim = (w.players[1].Center - w.players[0].Center).Angle; MatchView.Look = new Vector3(sx + gap * .5f, w.players[0].pos.y + 1.6f, 19); yield return new WaitForSeconds(.3f); }
                if (Want("fire" + tag)) { yield return Stage(4.2f); yield return Press(Btn.Skill1); yield return new WaitForSeconds(.45f); yield return Shot("fire" + tag); yield return new WaitForSeconds(1.2f); }
                if (Want("doom" + tag)) { yield return Stage(7); yield return Press(Btn.Skill2); yield return new WaitForSeconds(.05f); yield return Shot("doom" + tag + "1"); yield return new WaitForSeconds(.9f); yield return Shot("doom" + tag + "2"); }
                if (Want("slam" + tag)) { yield return Stage(3); yield return Press(Btn.Skill3); yield return new WaitForSeconds(.10f); yield return Shot("slam" + tag + "1"); while (w.players[0].slam == 1) yield return null; yield return null; yield return Shot("slam" + tag + "2"); while (w.players[0].slam != 0) yield return null; yield return new WaitForSeconds(.07f); yield return Shot("slam" + tag + "3"); yield return new WaitForSeconds(.5f); yield return Shot("slam" + tag + "4"); yield return new WaitForSeconds(.6f); yield return Shot("slam" + tag + "5"); }
            }
            // The three crates side by side: springing out of the ground and standing, in daylight and in the dark
            foreach (var (tag, cx, cy) in new[] { ("", 55f, 34f), ("deep", 56f, 5.5f), ("tunnel", 31f, 20f), ("edge", 45f, 28f) }) if (Want("crates" + tag))
            {
                Put(0, cx - 4.5f, cy, 1); Put(1, cx + 5.5f, cy, -1); yield return new WaitForSeconds(.7f); w.crates.Clear(); float gy = w.players[0].pos.y + 1; ushort id = 60000;
                foreach (var (c, x) in new[] { (CrateContent.Medkit, -2f), (CrateContent.Armor, .5f), (CrateContent.Frenzy, 3f) }) w.crates.Add(new Crate { id = id++, pos = new V2(cx + x, gy), revealed = true, content = c });
                MatchView.Look = new Vector3(cx + .5f, gy + 1.2f, 17); yield return new WaitForSeconds(.2f); yield return Shot("x_crates" + tag + "1"); yield return new WaitForSeconds(1.2f); yield return Shot("x_crates" + tag + "2"); MatchView.Look = new Vector3(cx + .5f, gy + 2, 33); yield return new WaitForSeconds(.4f); yield return Shot("crates" + tag + "3"); w.crates.Clear();
            }
            // What they give: he takes armour and frenzy, runs in both, and the armour stops one blow
            foreach (var (tag, cx, cy) in new[] { ("", 52f, 34f), ("deep", 53f, 5.5f) }) if (Want("boons" + tag))
            {
                Put(0, cx, cy, 1); Put(1, cx + 5, cy, -1); w.players[0].hero = w.players[1].hero = 0; w.crates.Clear(); w.players[0].hp = 40; w.players[1].armor = true; yield return new WaitForSeconds(.7f); float gy = w.players[0].pos.y + 1; ushort id = 60100;
                IEnumerator Take(CrateContent c, float wait) { w.crates.Add(new Crate { id = id++, pos = new V2(w.players[0].pos.x, gy), revealed = true, content = c, age = 1 }); yield return new WaitForSeconds(wait); }
                MatchView.Look = new Vector3(cx + 2, gy + .8f, 15); yield return Take(CrateContent.Medkit, .22f); yield return Shot("boons" + tag + "1"); yield return new WaitForSeconds(.6f); yield return Take(CrateContent.Armor, .22f); yield return Shot("boons" + tag + "2"); yield return new WaitForSeconds(.8f); yield return Shot("boons" + tag + "3");
                yield return Take(CrateContent.Frenzy, .16f); yield return Shot("boons" + tag + "4"); MatchView.Look = new Vector3(cx + 2, gy + 1.2f, 21); idle.move = 1; yield return new WaitForSeconds(.35f); yield return Shot("boons" + tag + "5"); idle.move = 0; yield return new WaitForSeconds(.5f);
                var at = w.players[0].pos; MatchView.Look = new Vector3(at.x, gy + .8f, 15); float hp = w.players[0].hp; int n = w.events.Count; w.Damage(0, 1, 30, new V2(-4, 3), Cause.Rocket); for (; n < w.events.Count; n++) Current.fx.Add(w.events[n]); yield return new WaitForSeconds(.06f); yield return Shot("boons" + tag + "6"); yield return new WaitForSeconds(.25f); yield return Shot("boons" + tag + "7"); Debug.Log($"SELFTEST boons{tag} a blow of 30 on armour took {hp - w.players[0].hp:0}, armour left: {w.players[0].armor}"); w.players[0].frenzy = 0; w.players[1].armor = false; yield return new WaitForSeconds(.6f);
            }
            // Aqua the Surfer against a devil: himself, the wave rolling and hitting, the ride, the board holding off a rocket
            int aqua = Array.FindIndex(Heroes.All, d => d.rules is AquaRules);
            foreach (var (tag, sx, sy) in new[] { ("aqua", 51f, 34f), ("aquadeep", 48f, 5.5f) }) if (Want(tag))
            {
                IEnumerator Press(Btn b) { idle.buttons = b; yield return new WaitForSeconds(.06f); idle.buttons = 0; }
                IEnumerator Stage(float gap, float zoom) { Put(0, sx, sy, 1); Put(1, sx + gap, sy, -1); w.players[0].hero = (byte)aqua; w.players[1].hero = 0; w.players[0].cd1 = w.players[0].cd2 = w.players[0].cd3 = 0; w.players[0].silence = 0; w.waves.Clear(); yield return new WaitForSeconds(.9f); MatchView.Look = new Vector3(sx + gap * .5f, w.players[0].pos.y + 2, zoom); yield return new WaitForSeconds(.35f); }
                yield return Stage(3, 8); w.players[1].hero = (byte)aqua; yield return new WaitForSeconds(.3f); yield return Shot("x_" + tag + "6"); w.players[0].hero = 0; w.players[1].cd1 = w.players[1].cd3 = 0; w.inputs[1] = new PlayerInput { aim = Mathf.PI, buttons = Btn.Skill3 }; yield return new WaitForSeconds(.45f); yield return Shot("x_" + tag + "7"); w.inputs[1] = new PlayerInput { aim = Mathf.PI }; yield return new WaitForSeconds(1.5f); yield return Stage(3, 8); yield return Shot("x_" + tag + "0"); float e = Time.realtimeSinceStartup; int f = Time.frameCount; yield return new WaitForSeconds(1); Debug.Log($"SELFTEST {tag} fps without a wave {(Time.frameCount - f) / (Time.realtimeSinceStartup - e):0}");
                yield return Stage(7, 21); yield return Press(Btn.Skill1); yield return new WaitForSeconds(.16f); yield return Shot(tag + "1"); yield return new WaitForSeconds(.22f); yield return Shot(tag + "2");
                yield return Stage(7, 21); yield return Press(Btn.Skill1); e = Time.realtimeSinceStartup; f = Time.frameCount; float slow = 0; while (Time.realtimeSinceStartup - e < 1) { slow = Mathf.Max(slow, Time.unscaledDeltaTime); yield return null; } Debug.Log($"SELFTEST {tag} fps with a wave {(Time.frameCount - f) / (Time.realtimeSinceStartup - e):0}, worst frame {slow * 1000:0} ms");
                yield return Stage(6, 21); yield return Press(Btn.Skill2); yield return new WaitForSeconds(.12f); yield return Shot(tag + "3"); yield return new WaitForSeconds(.2f); yield return Shot(tag + "4"); yield return new WaitForSeconds(1);
                yield return Stage(6, 15); yield return Press(Btn.Skill3); w.inputs[1] = new PlayerInput { aim = Mathf.PI - .03f, buttons = Btn.Fire }; e = Time.time + .8f; while (Time.time < e && w.rockets.Count + w.tridents.Count == 0) yield return null; w.inputs[1] = new PlayerInput { aim = Mathf.PI }; while (Time.time < e && w.rockets.Count + w.tridents.Count > 0) yield return null; yield return new WaitForSeconds(.05f); yield return Shot(tag + "5"); Debug.Log($"SELFTEST {tag} health behind the board {w.players[0].hp:0}"); yield return new WaitForSeconds(1.6f);
                // his jet: at an enemy, along an empty line, upwards while running, from the board
                yield return Stage(6, 15); idle.buttons = Btn.Fire; yield return new WaitForSeconds(.35f); yield return Shot(tag + "8"); yield return new WaitForSeconds(.4f); yield return Shot(tag + "9"); idle.buttons = 0; Debug.Log($"SELFTEST {tag} health of the devil in the jet {w.players[1].hp:0}"); yield return new WaitForSeconds(.5f);
                yield return Stage(14, 24); idle.buttons = Btn.Fire; yield return new WaitForSeconds(.6f); yield return Shot(tag + "10"); e = Time.realtimeSinceStartup; f = Time.frameCount; yield return new WaitForSeconds(1); idle.buttons = 0; Debug.Log($"SELFTEST {tag} fps with the jet {(Time.frameCount - f) / (Time.realtimeSinceStartup - e):0}"); yield return new WaitForSeconds(.4f);
                yield return Stage(3, 8); idle.buttons = Btn.Fire; yield return new WaitForSeconds(.3f); yield return Shot("x_" + tag + "11"); idle.buttons = 0; yield return new WaitForSeconds(.4f);
                w.players[0].hero = 0;
            }
            // Spindle and Grok, each in daylight and in the dark. 0 himself next to an enemy of his kind, then his skills
            foreach (var (tag, no, sx, sy) in new[] { ("spindle", (int)Spindle.Number, 51f, 34f), ("spindledeep", (int)Spindle.Number, 48f, 5.5f), ("grok", Array.FindIndex(Heroes.All, d => d.rules is GrokRules), 51f, 34f), ("grokdeep", Array.FindIndex(Heroes.All, d => d.rules is GrokRules), 53f, 5.5f) }) if (Want(tag))
            {
                IEnumerator Press(Btn b) { idle.buttons = b; yield return new WaitForSeconds(.06f); idle.buttons = 0; }
                float px = sx; void Be(int q, int hero) { ref var p = ref w.players[q]; p.hero = (byte)hero; p.cd1 = p.cd2 = p.cd3 = 0; p.silence = 0; }
                IEnumerator Stage(int mine, int his, float gap, float zoom) { w.mines.Clear(); w.spiders.Clear(); w.hooks.Clear(); Put(2, 30, 40, 1); Put(3, 100, 40, 1); Put(0, px, sy, 1); Put(1, px + gap, sy, -1); Be(0, mine); Be(1, his); yield return new WaitForSeconds(.9f); MatchView.Look = new Vector3(px + gap * .5f, w.players[0].pos.y + 2, zoom); yield return new WaitForSeconds(.35f); }
                yield return Stage(no, no, 3, 8); yield return Shot("x_" + tag + "0");
                if (no == Spindle.Number)
                {
                    // his fist: the punch, the turn of the arm in two pictures, the strong blow gathering and landing; then the same strong blow into the ground
                    foreach (var (pic, n, wait, down) in new[] { ("9", 0, .05f, 0f), ("a", 1, .05f, 0f), ("b", 1, .11f, 0f), ("c", 2, .08f, 0f), ("d", 2, .17f, 0f), ("e", 2, .21f, -.9f) })
                    {
                        yield return Stage(no, 0, down < 0 ? 6 : 2.1f, 11); idle.aim = down; w.players[0].aim = down; w.players[0].fireCd = 0; w.players[0].combo = (byte)n; w.players[0].chain = 1; yield return Press(Btn.Fire); yield return new WaitForSeconds(Mathf.Max(0, wait - .06f)); yield return Shot(tag + pic); yield return new WaitForSeconds(.6f); idle.aim = 0;
                    }
                    yield return Stage(0, no, 9, 19); w.inputs[1] = new PlayerInput { aim = Mathf.PI, buttons = Btn.Skill3 }; yield return new WaitForSeconds(.06f); w.inputs[1] = new PlayerInput { aim = Mathf.PI }; for (int q = 0; q < 4; q++) { yield return new WaitForSeconds(.09f); yield return Shot(tag + "8" + q); } w.spiders.Clear(); yield return new WaitForSeconds(.5f);
                    yield return Stage(no, 0, 5, 17); yield return Press(Btn.Skill1); yield return new WaitForSeconds(1); yield return Shot(tag + "1"); w.players[1].pos = w.players[0].pos + new V2(.3f, .1f); w.players[0].pos.x -= 4; yield return new WaitForSeconds(.3f); yield return Shot(tag + "2"); yield return new WaitForSeconds(.32f); yield return Shot(tag + "3"); yield return new WaitForSeconds(1);
                    yield return Stage(no, 0, 9, 24); idle.aim = -.25f; w.players[0].aim = -.25f; yield return Press(Btn.Skill2); yield return new WaitForSeconds(.7f); yield return Shot(tag + "4"); float e = Time.time + 3; idle.aim = .2f; while (Time.time < e && w.players[0].Busy) { MatchView.Look = new Vector3(w.players[0].pos.x, w.players[0].pos.y + 2, 20); yield return null; } yield return new WaitForSeconds(.08f); yield return Shot(tag + "5"); yield return new WaitForSeconds(1.2f);
                    px += 14; yield return Stage(no, 0, 6, 17); yield return Press(Btn.Skill3); yield return new WaitForSeconds(.25f); yield return Shot(tag + "6"); e = Time.time + 4; while (Time.time < e && !w.players[1].Held) yield return null; yield return new WaitForSeconds(.45f); yield return Shot(tag + "7"); yield return new WaitForSeconds(2);
                }
                else
                {
                    yield return Stage(no, 0, 8, 19); yield return Press(Btn.Skill1); yield return new WaitForSeconds(.14f); yield return Shot(tag + "1"); float e = Time.time + 1; while (Time.time < e && !w.players[1].Held) yield return null; yield return new WaitForSeconds(.08f); yield return Shot(tag + "2"); yield return new WaitForSeconds(1);
                    yield return Stage(no, 0, 2.4f, 15); yield return Press(Btn.Skill2); yield return new WaitForSeconds(1.1f); yield return Shot(tag + "3"); Debug.Log($"SELFTEST {tag} stench: Grok {w.players[0].hp:0}, enemy {w.players[1].hp:0}"); yield return Press(Btn.Skill2); yield return new WaitForSeconds(.5f);
                    yield return Stage(no, 0, 1.5f, 13); yield return Press(Btn.Skill3); yield return new WaitForSeconds(.5f); yield return Shot(tag + "4"); yield return Press(Btn.Skill2); yield return new WaitForSeconds(.5f); yield return Shot(tag + "5"); yield return Press(Btn.Skill2); yield return new WaitForSeconds(1);
                    // the shotgun: at the muzzle, in flight, close up, from afar, and what is left in a wall
                    yield return Stage(no, 0, 5, 14); yield return Press(Btn.Fire); yield return null; yield return Shot(tag + "6"); yield return new WaitForSeconds(.02f); yield return Shot(tag + "7"); yield return new WaitForSeconds(.35f); yield return Shot(tag + "8"); yield return new WaitForSeconds(.7f);
                    yield return Stage(no, 0, 2.2f, 12); yield return Press(Btn.Fire); yield return new WaitForSeconds(.03f); yield return Shot(tag + "9"); Debug.Log($"SELFTEST {tag} shotgun close: enemy {w.players[1].hp:0}"); yield return new WaitForSeconds(1);
                    yield return Stage(no, 0, 9, 19); w.players[0].weapon = 3; w.players[0].shots = 5; yield return new WaitForSeconds(.1f); yield return Press(Btn.Fire); yield return new WaitForSeconds(.08f); yield return Shot(tag + "10"); yield return new WaitForSeconds(.5f); Debug.Log($"SELFTEST {tag} legendary shotgun far: enemy {w.players[1].hp:0}"); yield return new WaitForSeconds(.7f); w.players[0].weapon = 0;
                    yield return Stage(no, 0, 9, 14); idle.aim = -.5f; w.players[0].aim = -.5f; yield return Press(Btn.Fire); yield return new WaitForSeconds(.9f); yield return Shot(tag + "11"); idle.aim = 0; yield return new WaitForSeconds(.3f);
                }
                w.players[0].hero = w.players[1].hero = 0;
            }
            // The devil in daylight and in the dark: himself next to an enemy of his kind, the trident in the hand, leaving it, in flight, in the enemy, in a wall, then upwards and the four rarities
            foreach (var (tag, sx, sy) in new[] { ("devil", 51f, 34f), ("devildeep", 48f, 5.5f) }) if (Want(tag))
            {
                IEnumerator Throw(float aim) { idle.aim = aim; w.players[0].aim = aim; w.players[0].fireCd = 0; idle.buttons = Btn.Fire; yield return new WaitForSeconds(.04f); idle.buttons = 0; }
                IEnumerator Stage(float gap, float zoom, int kind = 0) { w.tridents.Clear(); Put(2, 30, 40, 1); Put(3, 100, 40, 1); Put(0, sx, sy, 1); Put(1, sx + gap, sy, -1); w.players[0].hero = w.players[1].hero = 0; w.players[0].weapon = (byte)kind; w.players[0].shots = 5; idle.aim = 0; w.players[0].aim = 0; yield return new WaitForSeconds(1.4f); MatchView.Look = new Vector3(sx + gap * .5f, w.players[0].pos.y + 1.6f, zoom); yield return new WaitForSeconds(.35f); }
                yield return Stage(3, 8); yield return Shot("x_" + tag + "0"); yield return Stage(2.6f, 6.5f); yield return Shot("x_" + tag + "1");
                yield return Stage(7, 15); yield return Throw(0); yield return Shot(tag + "2"); yield return new WaitForSeconds(.08f); yield return Shot(tag + "3"); float e = Time.time + 1; while (Time.time < e && w.players[1].hp > 99) yield return null; yield return null; yield return Shot(tag + "4"); yield return new WaitForSeconds(.2f); yield return Shot(tag + "5"); Debug.Log($"SELFTEST {tag} trident: enemy {w.players[1].hp:0}");
                yield return Stage(9, 14); yield return Throw(-.45f); yield return new WaitForSeconds(.3f); yield return Shot(tag + "6"); yield return new WaitForSeconds(.35f); yield return Shot(tag + "7"); yield return new WaitForSeconds(.5f); yield return Shot(tag + "8");
                yield return Stage(6, 11); yield return Throw(1.1f); yield return Shot(tag + "9"); yield return new WaitForSeconds(.5f);
                for (int k = 1; k < 4; k++) { yield return Stage(9, 15, k); yield return Shot(tag + "k" + k + "a"); yield return Throw(.12f); yield return new WaitForSeconds(.08f); yield return Shot(tag + "k" + k + "b"); yield return new WaitForSeconds(.6f); }
                w.players[0].weapon = 0; w.tridents.Clear();
            }
            // The ice sorceress in daylight and in the dark: herself next to an enemy of her kind, spear, wall growing and shot at, platform overhead, step through a devil, rain
            foreach (var (tag, sx, sy) in new[] { ("frost", 51f, 34f), ("frostdeep", 48f, 5.5f) }) if (Want(tag))
            {
                byte no = (byte)Array.FindIndex(Heroes.All, d => d.rules is FrostRules); float px = sx;
                IEnumerator Press(Btn b, float aim = 0) { idle.aim = aim; w.players[0].aim = aim; idle.buttons = b; yield return new WaitForSeconds(.06f); idle.buttons = 0; }
                void Be(int q, byte hero) { ref var p = ref w.players[q]; p.hero = hero; p.cd1 = p.cd2 = p.cd3 = 0; p.silence = 0; }
                IEnumerator Stage(byte his, float gap, float zoom) { Put(2, 30, 40, 1); Put(3, 100, 40, 1); Put(0, px, sy, 1); Put(1, px + gap, sy, -1); Be(0, no); Be(1, his); idle.aim = 0; yield return new WaitForSeconds(.9f); MatchView.Look = new Vector3(px + gap * .5f, w.players[0].pos.y + 2, zoom); yield return new WaitForSeconds(.35f); }
                yield return Stage(no, 3, 8); yield return Shot("x_" + tag + "0");
                yield return Stage(0, 7, 17); yield return Press(Btn.Fire); yield return new WaitForSeconds(.03f); yield return Shot(tag + "1"); yield return new WaitForSeconds(.10f); yield return Shot(tag + "2");
                yield return Stage(0, 9, 21); yield return Press(Btn.Skill1); yield return new WaitForSeconds(.10f); yield return Shot(tag + "3"); yield return new WaitForSeconds(.6f); yield return Shot(tag + "4"); w.inputs[1] = new PlayerInput { aim = Mathf.PI - .1f, buttons = Btn.Fire }; yield return new WaitForSeconds(2); w.inputs[1] = new PlayerInput { aim = Mathf.PI }; yield return Shot(tag + "5"); yield return new WaitForSeconds(6);
                yield return Stage(0, 7, 17); yield return Press(Btn.Skill1, 1.5f); yield return new WaitForSeconds(.7f); yield return Shot(tag + "6"); yield return new WaitForSeconds(7);
                yield return Stage(0, 3.5f, 15); yield return Press(Btn.Skill2); yield return new WaitForSeconds(.10f); yield return Shot(tag + "7"); yield return new WaitForSeconds(.45f); yield return Shot(tag + "8"); yield return new WaitForSeconds(.40f); yield return Shot(tag + "9"); yield return new WaitForSeconds(1);
                yield return Stage(0, 7, 21); float e = Time.realtimeSinceStartup; int f = Time.frameCount; yield return Press(Btn.Skill3); yield return new WaitForSeconds(.5f); yield return Shot(tag + "a"); yield return new WaitForSeconds(.8f); yield return Shot(tag + "b"); yield return new WaitForSeconds(.5f); yield return Shot(tag + "c"); Debug.Log($"SELFTEST {tag} fps in the rain {(Time.frameCount - f) / (Time.realtimeSinceStartup - e):0}"); yield return new WaitForSeconds(2);
                yield return new WaitForSeconds(2); foreach (var (what, skill) in new[] { ("nothing", (Btn)0), ("wall", Btn.Skill1), ("rain", Btn.Skill3) })
                {   // the same without pictures, which cost time themselves
                    yield return Stage(0, 7, 21); if (skill != 0) yield return Press(skill); float t0 = Time.realtimeSinceStartup, worst = 0; int f0 = Time.frameCount; while (Time.realtimeSinceStartup < t0 + 2.5f) { yield return null; worst = Mathf.Max(worst, Time.unscaledDeltaTime); } Debug.Log($"SELFTEST {tag} with {what}: {(Time.frameCount - f0) / (Time.realtimeSinceStartup - t0):0} fps, worst frame {worst * 1000:0} ms");
                }
                w.players[0].hero = w.players[1].hero = 0; idle.aim = 0;
            }
            // The Agent in daylight and in the dark: himself next to an enemy of his kind, the rifle, the grenade, the knife in a devil, the needle and the healing, the four rarities
            foreach (var (tag, sx, sy) in new[] { ("agent", 51f, 34f), ("agentdeep", 48f, 5.5f) }) if (Want(tag))
            {
                byte no = (byte)Array.FindIndex(Heroes.All, d => d.rules is AgentRules);
                IEnumerator Press(Btn b, float aim = 0) { idle.aim = aim; w.players[0].aim = aim; idle.buttons = b; yield return new WaitForSeconds(.06f); idle.buttons = 0; }
                void Be(int q, byte hero) { ref var p = ref w.players[q]; p.hero = hero; p.cd1 = p.cd2 = p.cd3 = 0; p.silence = 0; p.weapon = 0; }
                IEnumerator Stage(byte his, float gap, float zoom) { Put(2, 30, 40, 1); Put(3, 100, 40, 1); Put(0, sx, sy, 1); Put(1, sx + gap, sy, -1); Be(0, no); Be(1, his); idle.aim = 0; idle.buttons = 0; yield return new WaitForSeconds(.9f); MatchView.Look = new Vector3(sx + gap * .5f, w.players[0].pos.y + 2, zoom); yield return new WaitForSeconds(.35f); }
                yield return Stage(no, 3, 8); yield return Shot("x_" + tag + "0");
                yield return Stage(0, 7, 17); idle.buttons = Btn.Fire; yield return new WaitForSeconds(.45f); yield return Shot(tag + "1"); yield return new WaitForSeconds(.03f); yield return Shot(tag + "2"); idle.buttons = 0; Debug.Log($"SELFTEST {tag} health of the devil under fire {w.players[1].hp:0}");
                yield return Stage(0, 8, 21); yield return Press(Btn.Skill1, .35f); yield return Shot(tag + "3"); yield return new WaitForSeconds(.25f); yield return Shot(tag + "4"); yield return new WaitForSeconds(1.2f);
                yield return Stage(0, 2.4f, 9); yield return Press(Btn.Skill2); yield return Shot(tag + "5"); yield return new WaitForSeconds(.05f); yield return Shot(tag + "6"); Debug.Log($"SELFTEST {tag} health of the devil after the knife {w.players[1].hp:0}"); yield return new WaitForSeconds(1);
                yield return Stage(0, 5, 9); w.players[0].hp = 40; yield return Press(Btn.Skill3); yield return new WaitForSeconds(.2f); yield return Shot(tag + "7"); yield return new WaitForSeconds(.8f); yield return Shot(tag + "8"); yield return new WaitForSeconds(2.2f); Debug.Log($"SELFTEST {tag} health after healing from 40: {w.players[0].hp:0}");
                yield return Stage(no, 3, 8); for (byte k = 1; k < 4; k++) { w.players[0].weapon = k; idle.buttons = Btn.Fire; w.players[1].hp = 100; yield return new WaitForSeconds(.3f); yield return Shot(tag + (char)('`' + k)); }
                w.players[0].weapon = 0; w.players[0].hero = w.players[1].hero = 0; idle.aim = 0; idle.buttons = 0;
            }
            Put(0, 50, 34, 1); Put(1, 57, 34, -1); yield return new WaitForSeconds(.6f); MatchView.Look = new Vector3(55, w.players[1].pos.y + 2, 26); w.Explode(new V2(57.2f, w.players[1].pos.y + .4f), 1.95f, 30, 12, 0, Cause.Rocket); yield return new WaitForSeconds(.07f); if (Want("boom")) yield return Shot("boom1"); yield return new WaitForSeconds(.18f); if (Want("boom")) yield return Shot("boom2");
            yield return new WaitForSeconds(1); if (Want("kill")) { MatchView.Look = new Vector3(w.players[1].pos.x, w.players[1].pos.y + 1, 22); w.Damage(1, 0, 200, new V2(6, 6), Cause.Rocket); yield return new WaitForSeconds(.10f); yield return Shot("kill1"); yield return new WaitForSeconds(.35f); yield return Shot("kill2"); yield return new WaitForSeconds(1.4f); yield return Shot("kill3"); }
            MatchView.Look = new Vector3(31, 20.5f, 28); w.Explode(new V2(34, 18), 2.9f, 1, 1, 0, Cause.Rocket); yield return new WaitForSeconds(.08f); if (Want("boomdeep")) yield return Shot("boomdeep"); Quit("look");
        }
        IEnumerator TouchRun() { Controls.Touch = true; yield return Click("Graj z botami"); Auto(); yield return Click("Graj od razu"); yield return new WaitForSeconds(6); yield return Shot("t_touch");
            // The attack and the three skills with the sticks and buttons of the touch screen. The bots stand still meanwhile
            if (Current is HostSession h && h.world != null)
            {
                Drive = null; var w = h.world; void Ready() { ref var p = ref w.players[0]; p.alive = true; p.hp = 100; p.pos = new V2(51, 34); p.vel = default; p.cd1 = p.cd2 = p.cd3 = p.fireCd = 0; } for (int i = 0; i < 4; i++) w.ReplaceIdle(i); w.Bench(4); w.inputs[1] = w.inputs[2] = w.inputs[3] = default; w.timer = 280;
                for (int k = 0; k < 4; k++)
                {
                    Ready(); yield return new WaitForSeconds(1); bool did = false; var skill = Heroes.All[w.players[0].hero]; Controls.stickAim = new Vector2(k == 0 ? .9f : .4f, .1f); yield return null; if (k == 1) Controls.tDrill = true; if (k == 2) Controls.tFoam = true; if (k == 3) Controls.tSkill3 = true;
                    float e = Time.time + .4f; while (Time.time < e) { var p = w.players[0]; did |= k == 0 ? p.fireCd > 0 : (k == 1 ? p.cd1 : k == 2 ? p.cd2 : p.cd3) > 0; if (Time.time > e - .3f) Controls.tDrill = Controls.tFoam = Controls.tSkill3 = false; yield return null; }
                    Controls.stickAim = default; Debug.Log($"SELFTEST touch {(k == 0 ? "attack" : "skill " + k)} of {skill.name}: {did}"); yield return Shot("t_touch" + k); yield return new WaitForSeconds(2.5f);
                }
            }
            Quit("touch"); }
        IEnumerator Host()
        {
            yield return Click("Gra po wifi"); yield return Click("Utwórz pokój na wifi"); yield return new WaitForSeconds(1); float e = Time.time + 25; while (Time.time < e) { bool go = false; UnityEngine.UIElements.UQueryExtensions.Query<UnityEngine.UIElements.Button>(ui.root).ForEach(q => { if (q.text == "Zacznij mecz") go = true; }); if (go && app.Humans >= 2) break; yield return new WaitForSeconds(.2f); }
            yield return Shot("h1_lobby"); Auto(); yield return Click("Zacznij mecz"); yield return new WaitForSeconds(1); (Current as HostSession).world.timer = .1f; yield return new WaitForSeconds(13); yield return Shot("h2_play"); var w = (Current as HostSession).world; if (w.mode.Flags) yield return HandIn(w); Debug.Log($"SELFTEST host score {w.score[0]}:{w.score[1]} terrain {w.terrain.Hash()}"); w.score[1] = TeamDeathmatch.Goal; yield return new WaitForSeconds(11); yield return Shot("h3_back"); Quit("host");
        }
        /// <summary>The guest is put at the other flag and then at the place beside his own. Everything after that goes the usual way over the network.</summary>
        IEnumerator HandIn(World w)
        {
            int g = 1; while (g < w.players.Length - 1 && w.players[g].bot) g++; int t = w.players[g].team; for (int i = 0; i < w.players.Length; i++) if (i != g && w.players[i].bot) w.ReplaceIdle(i);
            for (int k = 0; k < 2; k++) if (w.flags[k].by >= 0) w.players[w.flags[k].by].flag = false; w.mode.Start(w); w.players[g].alive = true; w.players[g].hp = Tune.MaxHp; w.players[g].pos = w.map.flagBase[1 - t]; w.players[g].vel = default; float e = Time.time + 2; while (Time.time < e && !w.players[g].flag) yield return null;
            if (!w.players[g].flag) Debug.LogError("SELFTEST FAILED the guest takes no flag"); w.players[g].pos = w.map.flagDrop[t]; w.players[g].vel = default; e = Time.time + 2; while (Time.time < e && w.players[g].caps == 0) yield return null; yield return new WaitForSeconds(2);
        }
        IEnumerator Guest()
        {
            yield return Click("Gra po wifi"); yield return Click("Dołącz do pokoju"); float e = Time.time + 20; bool ok = false; while (Time.time < e && !ok) { UnityEngine.UIElements.UQueryExtensions.Query<UnityEngine.UIElements.Button>(ui.root).ForEach(q => { if (q.text == "Dołącz") ok = true; }); yield return new WaitForSeconds(.2f); }
            yield return Shot("g1_found"); yield return Click("Dołącz"); yield return new WaitForSeconds(1); yield return Click("Gotowy"); yield return new WaitForSeconds(.5f); yield return Shot("g2_lobby"); Auto(); e = Time.time + 15; while (Time.time < e && !(Current is ClientSession)) yield return null; yield return new WaitForSeconds(.6f); yield return Shot("g3_select"); yield return new WaitForSeconds(12); yield return Shot("g4_play"); var c = Current as ClientSession; if (c.hasFlags) { e = Time.time + 8; while (Time.time < e && c.players[c.me].caps == 0) yield return null; if (c.players[c.me].caps > 0 && c.score[c.Own] > 0) Debug.Log("SELFTEST ok the guest handed in a flag and sees the point"); else Debug.LogError("SELFTEST FAILED no point for the guest"); } Debug.Log($"SELFTEST guest score {c.score[0]}:{c.score[1]} resyncs {c.resyncs} correction {c.maxCorrection:0.00}"); yield return new WaitForSeconds(13); yield return Shot("g5_back"); Quit("guest");
        }
    }
}
