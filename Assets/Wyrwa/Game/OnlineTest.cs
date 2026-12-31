using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;

namespace Wyrwa
{
    /// <summary>Runs only with "-onlinetest folder -plan host|guest|screens": two copies of the game meet in a room on the real server and play. The host leaves the code in the folder.
    /// "-seconds 40" is how long they play, "-wait 60" how long the host waits for a guest.</summary>
    public sealed class OnlineTest : MonoBehaviour
    {
        App app; Ui ui; Camera cam; RenderTexture a, b; string dir, plan; int w = 1600, h = 900, bad;
        static string Arg(string n) { var v = Environment.GetCommandLineArgs(); int i = Array.IndexOf(v, n); return i >= 0 && i + 1 < v.Length ? v[i + 1] : null; }
        static float Num(string n, float d) => float.TryParse(Arg(n), out float v) ? v : d;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Go() { if (Arg("-onlinetest") != null) new GameObject("Online test").AddComponent<OnlineTest>(); }

        IEnumerator Start()
        {
            dir = Arg("-onlinetest"); plan = Arg("-plan"); Directory.CreateDirectory(dir); AudioListener.volume = 0; Application.logMessageReceived += (m, s, t) => { if (t == LogType.Error || t == LogType.Exception) bad++; }; yield return null;
            app = FindAnyObjectByType<App>(); ui = FindAnyObjectByType<Ui>(); cam = Camera.main ? Camera.main : FindAnyObjectByType<Camera>(); if (Arg("-size") is string z) { var q = z.Split('x'); w = int.Parse(q[0]); h = int.Parse(q[1]); }
            a = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; b = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.aspect = w / (float)h; ui.panel.targetTexture = b; ui.panel.clearColor = true; ui.panel.colorClearValue = Color.clear;
            yield return plan == "host" ? Host() : plan == "guest" ? Guest() : Screens(); Debug.Log($"ONLINETEST {plan} done, problems {bad}"); Application.Quit(bad > 0 ? 3 : 0);
        }
        void Update() { if (Time.realtimeSinceStartup > 60 + Num("-seconds", 20) + Num("-wait", 30)) { Debug.LogError("ONLINETEST timed out"); Application.Quit(4); enabled = false; } }
        T Field<T>(string n) where T : class => typeof(App).GetField(n, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(app) as T;
        string At => typeof(App).GetField("at", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(app).ToString();
        void Want(bool ok, string what) { if (ok) Debug.Log("ONLINETEST ok " + what); else Debug.LogError("ONLINETEST FAIL " + what); }
        IEnumerator Until(Func<bool> done, float s) { float e = Time.realtimeSinceStartup + s; while (!done() && Time.realtimeSinceStartup < e) yield return null; }
        IEnumerator Shot(string n) { yield return new WaitForEndOfFrame(); var rq = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = a }; UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, rq); Save(a, n + "_a"); Save(b, n + "_b"); }
        void Save(RenderTexture r, string n) { RenderTexture.active = r; var t = new Texture2D(r.width, r.height, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, r.width, r.height), 0, 0); t.Apply(); RenderTexture.active = null; File.WriteAllBytes(Path.Combine(dir, n + ".png"), t.EncodeToPNG()); Destroy(t); }
        IEnumerator Click(string text)
        {
            Button f = null; ui.root.Query<Button>().ForEach(q => { if (q.text == text) f = q; }); if (f == null) { Debug.LogError("Button not found: " + text); yield break; }
            using (var e = NavigationSubmitEvent.GetPooled()) { e.target = f; f.SendEvent(e); } yield return null; yield return null;
        }
        Bot brain; uint last; PlayerInput keep;
        void Auto() => SelfTest.Drive = s =>
        {
            if (s is HostSession g) { brain ??= new Bot(s.me, 77) { skill = .7f }; if (g.world.tick != last) { last = g.world.tick; keep = brain.Think(g.world); } return keep; }
            float t = Time.time; return new PlayerInput { move = (sbyte)(Mathf.Sin(t * .7f) > 0 ? 100 : -100), aim = t * 1.3f % 6.28f - 3.14f, buttons = Btn.Fire | (t % 1.1f < .3f ? Btn.Jump : 0) | (t % 5 < .1f ? Btn.Drill : 0) };
        };
        string CodeFile => Path.Combine(dir, "code.txt");

        IEnumerator Host()
        {
            File.Delete(CodeFile); yield return new WaitForSeconds(1.5f); app.HostOnline(); float t = Time.realtimeSinceStartup; yield return Until(() => app.RoomCode != "" && At == "HostLobby", 15);
            Want(app.RoomCode.Length == Online.CodeLength, $"a room after {Time.realtimeSinceStartup - t:0.0} s"); if (app.RoomCode == "") yield break; Debug.Log("ONLINETEST code " + app.RoomCode); File.WriteAllText(CodeFile, app.RoomCode);
            yield return Until(() => app.Humans > 1, Num("-wait", 30)); Want(app.Humans > 1, "a guest came"); var srv = Field<HostServer>("server"); yield return Until(() => srv.AllReady, 30); Want(srv.AllReady, "the guest is ready"); yield return new WaitForSeconds(.4f); yield return Shot("host_1_room");
            app.StartHosted(); Auto(); yield return new WaitForSeconds(1); var s = Field<HostSession>("session"); s.world.timer = .1f; yield return Until(() => s.phase == Phase.Playing, 10); int sent = srv.room.sent; yield return new WaitForSeconds(Num("-seconds", 20) - 2); yield return Shot("host_2_match"); yield return new WaitForSeconds(2);
            Debug.Log($"ONLINETEST host sent {(srv.room.sent - sent) / Num("-seconds", 20):0} messages a second, score {s.score[0]}:{s.score[1]}"); Want(app.Humans > 1 && srv.Error == null, "the guest is still there"); s.world.score[0] = 999; yield return Until(() => At == "HostLobby", Tune.EndTime * 4); Want(At == "HostLobby" && app.RoomCode != "", $"back in the room (screen {At}, code {app.RoomCode}, phase {s.phase}, timer {s.timer:0.0}, {srv.Error})"); yield return new WaitForSeconds(2); app.ToMenu(); yield return new WaitForSeconds(1.5f);
        }
        IEnumerator Guest()
        {
            yield return Until(() => File.Exists(CodeFile), 30); yield return new WaitForSeconds(.3f); string code = Arg("-code") ?? File.ReadAllText(CodeFile); app.JoinCode(code.ToLowerInvariant()); float t = Time.realtimeSinceStartup; yield return Until(() => At == "GuestLobby", 15); Want(At == "GuestLobby", $"in the room after {Time.realtimeSinceStartup - t:0.0} s"); if (At != "GuestLobby") { yield return Shot("guest_0_failed"); yield break; }
            yield return new WaitForSeconds(.6f); app.ToggleReady(); yield return new WaitForSeconds(.5f); yield return Shot("guest_1_room"); Auto(); yield return Until(() => Field<Session>("session") is ClientSession, 30); var c = Field<ClientSession>("session"); Want(c != null, "the match begins"); if (c == null) yield break; yield return Until(() => c.phase == Phase.Playing, 20);
            float e = Time.time + Num("-seconds", 20) - 5; int sent = c.Room.sent; float from = Time.time, worst = 0; int far = 0, n = 0; while (Time.time < e) { var p = c.players[c.me]; if (p.alive) { n++; float d = (p.pos - c.real[c.me].pos).Len; worst = Mathf.Max(worst, d); if (d > 4) far++; } yield return null; }
            Debug.Log($"ONLINETEST guest sent {(c.Room.sent - sent) / (Time.time - from):0} messages a second, resyncs {c.resyncs}, biggest correction {c.maxCorrection:0.00}, far {far} of {n} frames, worst {worst:0.0}"); Want(c.error == null && c.players[c.me].used, "still connected"); yield return Shot("guest_2_match");
            yield return Until(() => At == "GuestLobby", 30); Want(At == "GuestLobby", "back in the room"); t = Time.realtimeSinceStartup; yield return Until(() => At == "Menu", 15); Want(At == "Menu" && Time.realtimeSinceStartup - t < 6, $"in the menu after the host left, {Time.realtimeSinceStartup - t:0.0} s after coming back (the host waits 2)"); yield return new WaitForSeconds(.5f); yield return Shot("guest_3_left");
        }
        IEnumerator Screens()
        {
            yield return new WaitForSeconds(2); yield return Shot("s1_menu"); app.OpenJoinCode(); yield return new WaitForSeconds(.6f); yield return Shot("s3_code");
            app.JoinCode("ab-c"); yield return new WaitForSeconds(.6f); Want(At == "JoinCode", "a short code is not looked for"); yield return Shot("s4_short"); app.JoinCode("zzzzz"); yield return null; yield return null; Want(At == "Opening" || At == "JoinCode", "looking for the room"); yield return new WaitForSeconds(.05f); yield return Shot("s5_waiting"); yield return Until(() => At == "JoinCode", 15); Want(At == "JoinCode", "a wrong code leads back"); yield return new WaitForSeconds(.6f); yield return Shot("s6_wrong");
            Controls.Touch = true; app.OpenJoinCode(); yield return new WaitForSeconds(.6f); yield return Click("K"); yield return Click("7"); yield return Click("M"); yield return Click("Usuń"); yield return Click("W"); yield return Shot("s7_touch"); app.ToMenu(); yield return new WaitForSeconds(.6f); yield return Shot("s8_menu");
            Controls.Touch = false; string was = Online.Address; Online.Address = "ws://127.0.0.1:1"; app.HostOnline(); yield return Until(() => At == "Menu", 20); Want(At == "Menu", "no server: back in the menu"); yield return new WaitForSeconds(.6f); yield return Shot("s9_noserver"); Online.Address = was;
        }
    }
}
