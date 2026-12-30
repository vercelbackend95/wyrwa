using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Wyrwa
{
    /// <summary>Runs only with "-selftest folder": plays through every screen with no window and saves pictures.</summary>
    public sealed class SelfTest : MonoBehaviour
    {
        public static Func<Session, PlayerInput> Drive; string dir; Camera cam; Ui ui; App app; RenderTexture a, b; int w = 1600, h = 900; int errors;
        static string Arg(string n) { var v = Environment.GetCommandLineArgs(); int i = Array.IndexOf(v, n); return i >= 0 && i + 1 < v.Length ? v[i + 1] : null; }
        public void Begin(App app, Camera cam, Ui ui)
        {
            dir = Arg("-selftest"); if (dir == null) { Destroy(this); return; } this.app = app; this.cam = cam; this.ui = ui; if (Arg("-size") is string z) { var q = z.Split('x'); w = int.Parse(q[0]); h = int.Parse(q[1]); }
            Directory.CreateDirectory(dir); if (Arg("-plan") == "input") { AudioListener.volume = 0; Application.logMessageReceived += (m, s, t) => { if (t == LogType.Error || t == LogType.Exception) errors++; }; StartCoroutine(RealInput()); return; } a = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; b = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.aspect = w / (float)h; ui.panel.targetTexture = b; ui.panel.clearColor = true; ui.panel.colorClearValue = Color.clear;
            AudioListener.volume = 0; Application.logMessageReceived += (m, s, t) => { if (t == LogType.Error || t == LogType.Exception) errors++; }; StartCoroutine(Arg("-plan") switch { "host" => Host(), "guest" => Guest(), "touch" => TouchRun(), "input" => RealInput(), _ => Main() });
        }
        void Update() { if (Time.realtimeSinceStartup > 70) { Debug.LogError("SELFTEST timed out"); Application.Quit(4); enabled = false; } }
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
            yield return new WaitForSeconds(2.5f); yield return Shot("1_menu"); yield return Click("Dołącz do pokoju"); yield return new WaitForSeconds(.5f); yield return Shot("2_join"); yield return Click("Wróć"); yield return Click("Graj z botami"); yield return new WaitForSeconds(3); yield return Shot("3_select"); Auto(); yield return Click("Graj od razu"); yield return new WaitForSeconds(1.5f); yield return Shot("4_drop");
            float t0 = Time.realtimeSinceStartup; int f0 = Time.frameCount; float worst = 0; for (int i = 0; i < 5; i++) { for (int q = 0; q < 4; q++) yield return null; float e = Time.time + 5; while (Time.time < e) { worst = Mathf.Max(worst, Time.unscaledDeltaTime); yield return null; } yield return Shot("5_play" + i); }
            Debug.Log($"SELFTEST fps {(Time.frameCount - f0) / (Time.realtimeSinceStartup - t0):0} worst frame {worst * 1000:0} ms"); ui.TogglePause(); yield return null; yield return Shot("6_pause"); ui.TogglePause(); var h = Current as HostSession; h.world.score[0] = 20; yield return new WaitForSeconds(3); yield return Shot("7_end"); Quit("main");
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
            float cd = 0; yield return Mouse_(new Vector2(Screen.width * .7f, Screen.height * .4f), true); e = Time.time + 1.5f; while (Time.time < e) { cd = Mathf.Max(cd, h.world.players[0].fireCd); shots = Mathf.Max(shots, h.rockets.Count); yield return null; } Debug.Log($"SELFTEST mouse fire: rockets {shots}, cooldown {cd:0.00}, aim {h.players[0].aim:0.00}"); ScreenCapture.CaptureScreenshot(Path.Combine(dir, "w2.png")); yield return Mouse_(new Vector2(Screen.width * .7f, Screen.height * .4f), false); InputSystem.QueueStateEvent(k, new KeyboardState(Key.Escape)); yield return null; yield return null; yield return null; Debug.Log("SELFTEST escape pauses: " + ui.Paused); yield return new WaitForSeconds(.4f); Quit("input");
        }
        IEnumerator TouchRun() { Controls.Touch = true; yield return Click("Graj z botami"); Auto(); yield return Click("Graj od razu"); yield return new WaitForSeconds(6); yield return Shot("t_touch"); Quit("touch"); }
        IEnumerator Host()
        {
            yield return Click("Utwórz pokój na wifi"); yield return new WaitForSeconds(1); float e = Time.time + 25; while (Time.time < e) { bool go = false; UnityEngine.UIElements.UQueryExtensions.Query<UnityEngine.UIElements.Button>(ui.root).ForEach(q => { if (q.text == "Zacznij mecz") go = true; }); if (go && app.Humans >= 2) break; yield return new WaitForSeconds(.2f); }
            yield return Shot("h1_lobby"); Auto(); yield return Click("Zacznij mecz"); yield return new WaitForSeconds(1); (Current as HostSession).world.timer = .1f; yield return new WaitForSeconds(13); yield return Shot("h2_play"); var w = (Current as HostSession).world; Debug.Log($"SELFTEST host score {w.score[0]}:{w.score[1]} terrain {w.terrain.Hash()}"); w.score[1] = 20; yield return new WaitForSeconds(11); yield return Shot("h3_back"); Quit("host");
        }
        IEnumerator Guest()
        {
            yield return Click("Dołącz do pokoju"); float e = Time.time + 20; bool ok = false; while (Time.time < e && !ok) { UnityEngine.UIElements.UQueryExtensions.Query<UnityEngine.UIElements.Button>(ui.root).ForEach(q => { if (q.text == "Dołącz") ok = true; }); yield return new WaitForSeconds(.2f); }
            yield return Shot("g1_found"); yield return Click("Dołącz"); yield return new WaitForSeconds(1); yield return Click("Gotowy"); yield return new WaitForSeconds(.5f); yield return Shot("g2_lobby"); Auto(); e = Time.time + 15; while (Time.time < e && !(Current is ClientSession)) yield return null; yield return new WaitForSeconds(.6f); yield return Shot("g3_select"); yield return new WaitForSeconds(12); yield return Shot("g4_play"); var c = Current as ClientSession; Debug.Log($"SELFTEST guest score {c.score[0]}:{c.score[1]} resyncs {c.resyncs} correction {c.maxCorrection:0.00}"); yield return new WaitForSeconds(13); yield return Shot("g5_back"); Quit("guest");
        }
    }
}
