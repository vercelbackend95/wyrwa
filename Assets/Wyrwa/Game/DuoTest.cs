using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

namespace Wyrwa
{
    /// <summary>Runs only with "-duotest folder": two made-up gamepads walk through joining and a match for two at one screen. Checks what happens and saves pictures.</summary>
    public sealed class DuoTest : MonoBehaviour
    {
        App app; Ui ui; Camera cam; RenderTexture a, b; string dir; int w = 1600, h = 900, bad; readonly Gamepad[] pad = new Gamepad[2];
        static string Arg(string n) { var v = Environment.GetCommandLineArgs(); int i = Array.IndexOf(v, n); return i >= 0 && i + 1 < v.Length ? v[i + 1] : null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Go() { if (Arg("-duotest") != null) new GameObject("Duo test").AddComponent<DuoTest>(); }

        IEnumerator Start()
        {
            dir = Arg("-duotest"); Directory.CreateDirectory(dir); AudioListener.volume = 0; Application.logMessageReceived += (m, s, t) => { if (t == LogType.Error || t == LogType.Exception) bad++; }; yield return null;
            app = FindAnyObjectByType<App>(); ui = FindAnyObjectByType<Ui>(); cam = Camera.main ? Camera.main : FindAnyObjectByType<Camera>(); if (Arg("-size") is string z) { var q = z.Split('x'); w = int.Parse(q[0]); h = int.Parse(q[1]); }
            a = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; b = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.aspect = w / (float)h; ui.panel.targetTexture = b; ui.panel.clearColor = true; ui.panel.colorClearValue = Color.clear;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; for (int i = 0; i < 2; i++) pad[i] = InputSystem.AddDevice<Gamepad>("Test pad " + (i + 1));
            bool together = Couch.Together; yield return Run(); Couch.Together = together; Debug.Log($"DUOTEST done, problems {bad}"); Application.Quit(bad > 0 ? 3 : 0);
        }
        void Update() { if (Time.realtimeSinceStartup > 110) { Debug.LogError("DUOTEST timed out"); Application.Quit(4); enabled = false; } }
        Session Now => (Session)typeof(App).GetField("session", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(app);
        IEnumerator Shot(string n) { yield return new WaitForEndOfFrame(); var rq = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = a }; UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, rq); Save(a, n + "_a"); Save(b, n + "_b"); }
        void Save(RenderTexture r, string n) { RenderTexture.active = r; var t = new Texture2D(r.width, r.height, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, r.width, r.height), 0, 0); t.Apply(); RenderTexture.active = null; File.WriteAllBytes(Path.Combine(dir, n + ".png"), t.EncodeToPNG()); Destroy(t); }
        void Want(bool ok, string what) { if (!ok) bad++; Debug.Log($"DUOTEST {(ok ? "ok" : "FAIL")} {what}"); }

        void Hold(int i, Vector2 left, Vector2 right, params GamepadButton[] on) { var s = new GamepadState { leftStick = left, rightStick = right }; foreach (var k in on) s = s.WithButton(k); InputSystem.QueueStateEvent(pad[i], s); }
        void Free() { Hold(0, default, default); Hold(1, default, default); }
        IEnumerator Tap(int i, GamepadButton k) { Hold(i, default, default, k); yield return null; yield return null; Hold(i, default, default); yield return null; yield return null; }
        static void Put(World g, int i, float x, float y) { ref var p = ref g.players[i]; p.alive = true; p.hp = Tune.MaxHp; p.pos = new V2(x, y); p.vel = default; p.shield = 0; }
        bool Seen(int i, float edge = 0) { var p = Now.players[i].pos; var v = cam.WorldToViewportPoint(new Vector3(p.x, p.y + .85f, 0)); return v.x > edge && v.x < 1 - edge && v.y > edge && v.y < 1 - edge; }

        IEnumerator Run()
        {
            yield return new WaitForSeconds(1); Couch.Together = true; yield return Shot("1_menu"); app.OpenDuo(); yield return null; yield return null; yield return null; yield return new WaitForSeconds(.4f); yield return Shot("2_empty");
            yield return Tap(0, GamepadButton.South); Want(Couch.pads[0] == pad[0] && Couch.pads[1] == null, "the first pad joins as player 1"); yield return Tap(1, GamepadButton.South); Want(Couch.pads[1] == pad[1], "the second pad joins as player 2");
            yield return Tap(0, GamepadButton.South); Want(Couch.ready[0] && !Couch.ready[1], "player 1 ready"); yield return Tap(1, GamepadButton.DpadRight); Want(!Couch.Together && !Couch.ready[0], "another kind of match asks both again"); yield return Tap(1, GamepadButton.DpadLeft); yield return Tap(0, GamepadButton.South); yield return new WaitForSeconds(.3f); yield return Shot("3_joined");
            yield return Tap(1, GamepadButton.South); yield return new WaitForSeconds(.5f); var s = Now as HostSession; Want(s != null && s.second == 2, "the match starts, together"); if (s == null || s.second < 0) yield break;
            Want(Seen(0) && Seen(2), "both come in inside the picture"); yield return new WaitForSeconds(3); var g = s.world; for (int i = 0; i < 4; i++) g.ReplaceIdle(i); g.Bench(4); g.inputs[1] = g.inputs[3] = default; g.timer = 280;

            // Close together: each pad moves only its own hero
            Put(g, 0, 53, 34); Put(g, 2, 60, 34); Put(g, 1, 66, 36); Put(g, 3, 10, 47); Free(); yield return new WaitForSeconds(2.2f); yield return Shot("4_close"); float x0 = g.players[0].pos.x, x2 = g.players[2].pos.x; Hold(0, Vector2.left, default); yield return new WaitForSeconds(.35f); Want(g.players[0].pos.x < x0 - 1 && Mathf.Abs(g.players[2].pos.x - x2) < .5f, "the left stick of pad 1 moves only player 1");
            x0 = g.players[0].pos.x; Free(); yield return new WaitForSeconds(.3f); Hold(1, default, new Vector2(.7f, .7f), GamepadButton.RightShoulder); int fired = 0; float e = Time.time + .5f; while (Time.time < e) { if (g.players[2].fireCd > 0) fired++; yield return null; } Want(fired > 0 && Mathf.Abs(g.players[2].aim - .785f) < .1f && Mathf.Abs(g.players[0].aim - .785f) > .3f, "pad 2 aims and shoots for player 2"); Free();
            Hold(0, default, Vector2.right, GamepadButton.West); yield return new WaitForSeconds(.5f); Want(g.players[0].cd1 > 0 && g.players[2].cd1 <= 0, "X breathes fire for player 1 only"); yield return Shot("5_fire"); Free();

            // Far apart on two levels, then too far
            if (g.mode.Flags) { Put(g, 0, 38, 42); Put(g, 2, 70, 28.2f); } else { Put(g, 0, 38, 47); Put(g, 2, 74, 34); } yield return new WaitForSeconds(1.2f); Want(Seen(0, .02f) && Seen(2, .02f), "far apart: both in one picture"); yield return Shot("6_far");
            Put(g, 0, 10, 47); Put(g, 2, 53, 34); yield return new WaitForSeconds(.5f); Put(g, 2, 66, 36); Hold(1, Vector2.right, default); e = Time.time + 1; while (Time.time < e && g.duo.leaver < 0) yield return null; yield return new WaitForSeconds(.8f); Want(g.duo.leaver == 2 && Seen(0), "whoever runs off leaves the picture, the other one stays in it"); yield return Shot("7_too_far"); yield return new WaitForSeconds(2); Free(); Want(g.duo.hops == 1 && (g.players[0].pos - g.players[2].pos).Len < 20, "and is brought back"); yield return new WaitForSeconds(.5f); yield return Shot("8_back");

            // A bot is carried along both cards and the clock: its name must stay readable everywhere
            Put(g, 0, 10, 47); Put(g, 2, 53, 34); yield return new WaitForSeconds(1.5f); int covered = 0, spots = 0, frames = 0; float slow = 0, from = Time.realtimeSinceStartup;
            foreach (float vy in new[] { .97f, .86f, .75f, .66f }) foreach (float vx in new[] { .05f, .13f, .21f, .3f, .5f, .7f, .79f, .87f, .95f })
            {
                e = Time.time + .22f; while (Time.time < e) { var ray = cam.ViewportPointToRay(new Vector3(vx, vy, 0)); var at = ray.GetPoint(-ray.origin.z / ray.direction.z); Put(g, 1, at.x, at.y - 3); frames++; slow = Mathf.Max(slow, Time.unscaledDeltaTime); yield return null; }
                int c = ui.Covered(); if (c > 0) Debug.Log($"DUOTEST name covered at {vx:0.00} {vy:0.00}"); covered += c; if (++spots == 3 || spots == 21) yield return Shot(spots == 3 ? "8a_tag" : "8b_tag");
            }
            Want(covered == 0, $"names are never under the skill buttons ({spots} places)"); Debug.Log($"DUOTEST fps {frames / (Time.realtimeSinceStartup - from):0}, worst frame {slow * 1000:0} ms, pictures included"); Put(g, 1, 66, 36);

            // Dead, silenced, a rare weapon
            Put(g, 0, 53, 34); Put(g, 2, 58, 34); yield return new WaitForSeconds(1.5f); g.players[0].silence = 5; g.players[0].weapon = 3; g.players[0].shots = 5; g.players[0].hp = 35; g.players[2].shield = 0; g.Damage(2, 1, 500, new V2(4, 6), Cause.Rocket); yield return new WaitForSeconds(.5f); yield return Shot("9_down"); yield return new WaitForSeconds(g.mode.Flags ? Tune.FlagRespawn : 3); Want(g.players[2].alive && Seen(2) && Seen(0), "comes back to life inside the picture");

            // A pad is switched off in the middle of the match
            InputSystem.RemoveDevice(pad[1]); yield return null; yield return null; yield return new WaitForSeconds(.4f); Want(ui.Paused, "a lost pad pauses the match"); yield return Shot("10_lost"); uint tick = g.tick; yield return new WaitForSeconds(.3f); Want(g.tick == tick, "nothing happens meanwhile");
            pad[1] = InputSystem.AddDevice<Gamepad>("Test pad 3"); yield return null; yield return Tap(1, GamepadButton.South); Want(Couch.Lost < 0 && Couch.pads[1] == pad[1], "another pad takes its place"); if (ui.Paused) ui.TogglePause(); yield return Tap(0, GamepadButton.Start); Want(ui.Paused, "Start pauses"); yield return Tap(0, GamepadButton.Start); Want(!ui.Paused, "and goes on");
            g.score[0] = TeamDeathmatch.Goal; yield return new WaitForSeconds(2.6f); yield return Shot("11_end");

            // Against each other
            Couch.Together = false; app.PlayDuo(); yield return new WaitForSeconds(3.6f); s = Now as HostSession; g = s.world; Want(s.second == 1 && g.players[0].team != g.players[1].team && g.players[2].bot && g.players[3].bot && g.players[Teams.All - 1].used, "against each other, bots fill both sides"); Want(Seen(0) && Seen(1), "both in the picture"); for (int i = 0; i < 4; i++) g.ReplaceIdle(i); g.Bench(4); Put(g, 0, 50, 34); Put(g, 1, 58, 34); Put(g, 2, 44, 36); Put(g, 3, 66, 36); Hold(0, default, Vector2.right); Hold(1, default, Vector2.left); yield return new WaitForSeconds(2); yield return Shot("12_against"); g.score[1] = TeamDeathmatch.Goal; yield return new WaitForSeconds(2.6f); yield return Shot("13_against_end"); Free();
        }
    }
}
