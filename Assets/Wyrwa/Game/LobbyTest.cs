using System;
using System.Collections;
using System.Reflection;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>Runs only with "-lobbytest": goes through the menu and every lobby, before and after matches, and checks that no match runs or is heard there.</summary>
    public sealed class LobbyTest : MonoBehaviour
    {
        App app; int bad;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Go() { if (Array.IndexOf(Environment.GetCommandLineArgs(), "-lobbytest") >= 0) new GameObject("Lobby test").AddComponent<LobbyTest>(); }

        IEnumerator Start()
        {
            AudioListener.volume = 0; Application.logMessageReceived += (m, s, t) => { if (t == LogType.Error || t == LogType.Exception) bad++; }; yield return null; app = FindAnyObjectByType<App>();
            yield return Run(); Debug.Log($"LOBBYTEST done, problems {bad}"); Application.Quit(bad > 0 ? 3 : 0);
        }
        void Update() { if (Time.realtimeSinceStartup > 110) { Debug.LogError("LOBBYTEST timed out"); Application.Quit(4); enabled = false; } }
        HostSession Now => typeof(App).GetField("session", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(app) as HostSession;
        void Want(bool ok, string what) { if (!ok) bad++; Debug.Log($"LOBBYTEST {(ok ? "ok" : "FAIL")} {what}"); }

        /// <summary>Loudest sound right now, buttons left out.</summary>
        static float Loud(out string name) { float v = 0; name = ""; foreach (var a in Sfx.I.GetComponents<AudioSource>()) if (a.isPlaying && a.clip && !a.clip.name.StartsWith("click") && a.volume > v) { v = a.volume; name = a.clip.name; } return v; }

        /// <summary>Leaves the sounds one second to fade, then watches for three.</summary>
        IEnumerator Still(string where)
        {
            yield return new WaitForSeconds(1); var s = Now; float loud = 0; string what = ""; float e = Time.time + 3; while (Time.time < e) { float v = Loud(out string n); if (v > loud) { loud = v; what = n; } yield return null; }
            int people = 0; foreach (var p in s.players) if (p.used && !Heroes.All[p.hero].boss) people++; Want(s == Now && s.world.tick == 0 && people == 0, $"{where}: no match runs (ticks {s.world.tick}, heroes {people})"); Want(loud < .01f, $"{where}: silence (loudest {loud:0.00} {what})");
        }
        /// <summary>The other way round, or silence would prove nothing.</summary>
        IEnumerator Plays(string what)
        {
            Now.world.timer = 0; for (int i = 0; i < Tune.MaxPlayers; i++) if (Now.players[i].used) Now.world.ReplaceWithBot(i); float loud = 0; float e = Time.time + 8; while (Time.time < e) { loud = Mathf.Max(loud, Loud(out _)); yield return null; }
            Want(Now.world.tick > 300, $"{what}: the match runs (ticks {Now.world.tick})"); Want(loud > .1f, $"{what}: the match is heard (loudest {loud:0.00})");
        }

        IEnumerator Run()
        {
            yield return Still("menu after the start"); app.OpenJoin(); yield return Still("looking for a room"); app.OpenDuo(); yield return Still("room for two pads");
            app.PlayBots(); yield return Plays("bots"); app.ToMenu(); yield return Still("menu after leaving a match");
            app.PlayBots(); yield return Plays("bots again"); Now.world.score[0] = TeamDeathmatch.Goal; yield return new WaitForSeconds(3); Want(Now.phase == Phase.Ended, "the match ends"); app.ToMenu(); yield return Still("menu after a finished match");
            app.HostRoom(); yield return Still("wifi room"); app.StartHosted(); yield return Plays("wifi match"); Now.world.score[0] = TeamDeathmatch.Goal; yield return new WaitForSeconds(Tune.EndTime + 1); yield return Still("wifi room after a finished match"); app.ToMenu(); yield return Still("menu after the wifi room");
        }
    }
}
