using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;

namespace Wyrwa
{
    /// <summary>Runs only with "-arrowtest folder -plan local|touch|host|guest": stages the ally and enemy arrows, checks them and saves pictures.</summary>
    public sealed class ArrowTest : MonoBehaviour
    {
        App app; Ui ui; Camera cam; RenderTexture a, b; string dir; int w = 1600, h = 900, bad;
        static string Arg(string n) { var v = Environment.GetCommandLineArgs(); int i = Array.IndexOf(v, n); return i >= 0 && i + 1 < v.Length ? v[i + 1] : null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Go() { if (Arg("-arrowtest") != null) new GameObject("Arrow test").AddComponent<ArrowTest>(); }

        IEnumerator Start()
        {
            dir = Arg("-arrowtest"); Directory.CreateDirectory(dir); AudioListener.volume = 0; Application.logMessageReceived += (m, s, t) => { if (t == LogType.Error || t == LogType.Exception) bad++; }; yield return null;
            app = FindAnyObjectByType<App>(); ui = FindAnyObjectByType<Ui>(); cam = Camera.main ? Camera.main : FindAnyObjectByType<Camera>(); if (Arg("-size") is string z) { var q = z.Split('x'); w = int.Parse(q[0]); h = int.Parse(q[1]); }
            a = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; b = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.aspect = w / (float)h; ui.panel.targetTexture = b; ui.panel.clearColor = true; ui.panel.colorClearValue = Color.clear;
            string plan = Arg("-plan"); Controls.Touch = plan == "touch"; SelfTest.Drive = s => new PlayerInput { aim = s.players[s.me].aim };
            yield return plan == "host" ? Host() : plan == "guest" ? Guest() : Local(); Debug.Log($"ARROWTEST {plan} done, problems {bad}"); Application.Quit(bad > 0 ? 3 : 0);
        }
        void Update() { if (Time.realtimeSinceStartup > 75) { Debug.LogError("ARROWTEST timed out"); Application.Quit(4); enabled = false; } }
        Session Now => (Session)typeof(App).GetField("session", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(app);
        IEnumerator Shot(string n) { yield return new WaitForEndOfFrame(); var rq = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = a }; UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, rq); Save(a, n + "_a"); Save(b, n + "_b"); }
        void Save(RenderTexture r, string n) { RenderTexture.active = r; var t = new Texture2D(r.width, r.height, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, r.width, r.height), 0, 0); t.Apply(); RenderTexture.active = null; File.WriteAllBytes(Path.Combine(dir, n + ".png"), t.EncodeToPNG()); Destroy(t); }
        void Want(string what, int friends, int foes) { var c = ui.root.Q<AllyArrows>()?.Count ?? (-1, -1); bool ok = c == (friends, foes); if (!ok) bad++; Debug.Log($"ARROWTEST {(ok ? "ok" : "FAIL")} {what}: blue {c.Item1}, red {c.Item2}"); }

        static void Put(World g, int i, float x, float y) { ref var p = ref g.players[i]; p.alive = true; p.hp = Tune.MaxHp; p.pos = new V2(x, y); p.vel = default; p.shield = 0; }
        static void Still(World g) { for (int i = 0; i < 4; i++) { g.ReplaceIdle(i); g.inputs[i] = default; } g.Bench(4); g.timer = 200; }
        /// <summary>Two pairs far apart. 2 and 3 stand in a tunnel with a brick wall between them, which is blown open later.</summary>
        static void Stage(World g) { Still(g); Put(g, 0, 53, 34); Put(g, 1, 60, 34); Put(g, 2, 14, 18.6f); Put(g, 3, 22, 20.2f); }
        static void Open(World g) { g.Carve(new V2(17.8f, 19.6f), 1.9f, -1); g.Carve(new V2(17.8f, 19.6f), 1.9f, -1); }

        IEnumerator Local()
        {
            app.PlayBots(); yield return null; app.SkipSelect(); yield return new WaitForSeconds(3.6f); var g = (Now as HostSession).world; Stage(g); yield return new WaitForSeconds(1.2f);
            Want("wall between ally and enemy", 1, 0); yield return Shot("1_wall"); Open(g); yield return new WaitForSeconds(.7f); Want("wall blown open", 1, 1); yield return Shot("2_open");
            Put(g, 3, 60, 40); yield return new WaitForSeconds(.6f); Want("enemy walked away", 1, 0); yield return Shot("3_away");
            // Every direction round the screen, to see that the pointers stay clear of the buttons
            foreach (var (n, x, y) in new[] { ("right", 100f, 34f), ("downright", 88f, 6f), ("up", 56f, 55f), ("down", 56f, 6f), ("downleft", 20f, 6f) }) { Put(g, 2, x, y); Put(g, 3, x + 3, y + 1.5f); Put(g, 1, 10, 47); yield return new WaitForSeconds(.35f); yield return Shot("4_" + n); }
            Put(g, 0, 50, 34); Put(g, 2, 56, 34); Put(g, 3, 68, 36); Put(g, 1, 10, 47); yield return new WaitForSeconds(.9f); yield return Shot("5_onscreen"); Debug.Log($"ARROWTEST on screen: ally sees {Sight.Sees(g.terrain, g.players[2], g.players[3])}, count {ui.root.Q<AllyArrows>().Count}");
            g.players[2].alive = false; g.players[2].respawn = 99; yield return null; yield return null; Want("ally beaten", 0, 0);
        }
        IEnumerator Host()
        {
            app.HostRoom(); float e = Time.time + 25; while (Time.time < e && app.Humans < 2) yield return null; yield return new WaitForSeconds(1.5f); app.StartHosted(); yield return new WaitForSeconds(1); var g = (Now as HostSession).world; if (g.phase == Phase.HeroSelect) g.timer = .1f; e = Time.time + 12; while (Time.time < e && g.phase != Phase.Playing) yield return null; Stage(g); yield return Both("h", () => Open(g), () => Put(g, 3, 100, 34)); yield return new WaitForSeconds(4);
        }
        IEnumerator Guest()
        {
            yield return new WaitForSeconds(1.5f); app.JoinAddress("127.0.0.1:" + (Arg("-port") ?? "47812")); yield return new WaitForSeconds(.7f); app.ToggleReady(); float e = Time.time + 30; while (Time.time < e && !(Now is ClientSession)) yield return null;
            var s = Now; while (Time.time < e && !(s.phase == Phase.Playing && s.players[2].pos.x > 13 && s.players[2].pos.x < 15 && s.players[3].pos.x > 21 && s.players[3].pos.x < 23)) yield return null; Debug.Log($"ARROWTEST guest is player {s.me}, team {s.players[s.me].team}"); 
            // The guest runs on its own clock, so it waits until it sees each change, then checks
            yield return new WaitForSeconds(.5f); Want("wall between ally and enemy", 1, 0); yield return Shot("g1_wall"); e = Time.time + 9; while (Time.time < e && ui.root.Q<AllyArrows>()?.Count != (1, 1)) yield return null; Want("wall blown open", 1, 1); yield return Shot("g2_open");
            e = Time.time + 8; while (Time.time < e && s.players[3].pos.x < 40) yield return null; yield return new WaitForSeconds(.5f); Want("pair parted", 1, 0); yield return Shot("g3_away");
        }
        /// <summary>A hole made by hand here is not sent as an event: the guest gets it with the terrain check every 5 s. The host: 1.8 s wall, 7 s open, then the pair is parted.</summary>
        IEnumerator Both(string n, Action open, Action part)
        {
            yield return new WaitForSeconds(1.2f); Want("wall between ally and enemy", 1, 0); yield return Shot(n + "1_wall"); yield return new WaitForSeconds(.6f); open?.Invoke(); yield return new WaitForSeconds(1); Want("wall blown open", 1, 1); yield return Shot(n + "2_open"); yield return new WaitForSeconds(6); part?.Invoke(); yield return new WaitForSeconds(1); Want("pair parted", 1, 0); yield return Shot(n + "3_away");
        }
    }
}
