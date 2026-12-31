using UnityEngine;
using UnityEngine.InputSystem;

namespace Wyrwa
{
    /// <summary>Two people with two gamepads at one screen: who holds which pad, joining, a pad that switches off, and rumble.</summary>
    public static class Couch
    {
        /// <summary>Colours of the two people. Not blue, red or violet: those already mean friends, opponents and Doom.</summary>
        public static readonly Color[] Ink = { new Color32(255, 190, 66, 255), new Color32(126, 226, 132, 255) };
        public static readonly Gamepad[] pads = new Gamepad[2]; public static readonly bool[] ready = new bool[2];
        /// <summary>Set when somebody backed out of the joining screen.</summary>
        public static bool left;
        static readonly float[] aim = new float[2], low = new float[2], high = new float[2], until = new float[2]; static HostSession match;

        /// <summary>Phones have no room for two people, a browser no reliable pads.</summary>
        public static bool Possible => !Application.isMobilePlatform && Application.platform != RuntimePlatform.WebGLPlayer;
        /// <summary>True: both on one side against bots. False: against each other. The last choice is remembered.</summary>
        public static bool Together { get => PlayerPrefs.GetInt("duotogether", 1) == 1; set => PlayerPrefs.SetInt("duotogether", value ? 1 : 0); }
        /// <summary>Which map the two play on. Rivals who would be sent to opposite ends of it cannot share one picture.</summary>
        public static int Arena => Together || Arenas.Get(App.Arena).rivalsAtOneScreen ? App.Arena : Arenas.Mine;
        /// <summary>The next map. Choosing one that rivals cannot share puts both on one side.</summary>
        public static void NextArena() { int n = (Arena + 1) % Arenas.All.Length; if (!Arenas.Get(n).rivalsAtOneScreen) Mode(true); App.Arena = n; ready[0] = ready[1] = false; Sfx.I.Play("click", .5f); }
        /// <summary>Whose pad is switched off, -1 when both work.</summary>
        public static int Lost => pads[0] == null || !pads[0].added ? 0 : pads[1] == null || !pads[1].added ? 1 : -1;

        // ---------- joining ----------
        /// <summary>Whoever still holds a pad from the last match keeps his place, but says again that he is ready.</summary>
        public static void Open() { left = false; ready[0] = ready[1] = false; for (int i = 0; i < 2; i++) if (pads[i] != null && !pads[i].added) pads[i] = null; if (pads[0] == null) { pads[0] = pads[1]; pads[1] = null; } opened = Time.frameCount; }
        static int opened, told = -1;
        /// <summary>One frame of the joining screen. True when both are ready.</summary>
        public static bool Pick()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) left = true;
            for (int i = 0; i < 2; i++) if (pads[i] != null && !pads[i].added) { pads[i] = null; ready[i] = false; }
            if (Time.frameCount <= opened + 1) return false;       // the press that opened this screen does not count here
            foreach (var g in Gamepad.all)
            {
                int i = g == pads[0] ? 0 : g == pads[1] ? 1 : -1;
                if (g.buttonSouth.wasPressedThisFrame || g.startButton.wasPressedThisFrame)
                {
                    if (i >= 0) { ready[i] = true; Sfx.I.Play("click", .5f); }
                    else if ((i = pads[0] == null ? 0 : pads[1] == null ? 1 : -1) >= 0) { pads[i] = g; ready[i] = false; Rumble(i, .3f, .5f, .18f); Sfx.I.Play("pickup", .5f); }
                    continue;
                }
                if (g.buttonEast.wasPressedThisFrame) { if (i < 0) left = true; else if (ready[i]) ready[i] = false; else pads[i] = null; Sfx.I.Play("click", .4f); continue; }
                if (i < 0) continue;
                if (g.dpad.left.wasPressedThisFrame || g.leftStick.left.wasPressedThisFrame) Mode(true); else if (g.dpad.right.wasPressedThisFrame || g.leftStick.right.wasPressedThisFrame) Mode(false);
                if (!ready[i]) { if (g.rightShoulder.wasPressedThisFrame || g.dpad.down.wasPressedThisFrame) NextHero(i, 1); else if (g.leftShoulder.wasPressedThisFrame || g.dpad.up.wasPressedThisFrame) NextHero(i, -1); }
                if (g.buttonWest.wasPressedThisFrame) NextArena();
                if (g.buttonNorth.wasPressedThisFrame) { Ui.BotLevel = (Ui.BotLevel + 1) % 3; Sfx.I.Play("click", .4f); }
            }
            Decay(); return ready[0] && ready[1] && Lost < 0;
        }
        /// <summary>A changed kind of match has to be confirmed by both again.</summary>
        public static void Mode(bool together) { if (Together == together) return; Together = together; ready[0] = ready[1] = false; Sfx.I.Play("click", .5f); }

        // ---------- in the match ----------
        public static void Start(HostSession h) { match = h; foreach (var q in stages) q.Know(h); told = -1; aim[0] = 0; aim[1] = Mathf.PI; }
        public static void Stop() { match = null; Quiet(); }
        public static PlayerInput Read(int i) => Controls.ReadPad(pads[i], ref aim[i], match != null && Controls.Steered(match.players[i == 0 ? match.me : match.second]));
        /// <summary>Which hero each of them plays. The last choice is remembered.</summary>
        public static byte Hero(int i) => Heroes.Playable(App.Forced >= 0 ? App.Forced : PlayerPrefs.GetInt("duohero" + i, 0));
        public static void NextHero(int i, int step) { int n = Heroes.All.Length, h = Hero(i); do h = (h + step + n) % n; while (Heroes.All[h].boss); PlayerPrefs.SetInt("duohero" + i, h); Sfx.I.Play("click", .5f); }

        /// <summary>Every frame of a match: Start pauses, a pad that went off pauses too, and any free pad can take its place with A.</summary>
        public static void Tick(Ui ui)
        {
            int lost = Lost; if (lost >= 0) foreach (var g in Gamepad.all) if (g != pads[1 - lost] && g.buttonSouth.wasPressedThisFrame) { pads[lost] = g; lost = Lost; break; }
            if (lost != told) { told = lost; if (ui.Paused) { ui.TogglePause(); ui.TogglePause(); } }       // draws the pause again, with or without the warning
            if (lost >= 0) { Quiet(); if (!ui.Paused) ui.TogglePause(); return; }
            foreach (var g in pads) if (g.startButton.wasPressedThisFrame) { ui.TogglePause(); break; }
            if (ui.Paused || !Application.isFocused) Quiet(); else Decay();
        }

        // ---------- rumble: each person feels only what happens to him ----------
        public static void OnEvent(GameEvent e)
        {
            if (match == null) return;
            switch (e.type)
            {
                case Ev.Hurt: Rumble(Who(e.a), Mathf.Clamp01(.2f + e.value / 60), .3f, e.value < 6 ? .08f : .22f); break;
                case Ev.Kill: Rumble(Who(e.b), 1, .7f, .45f); break;
                case Ev.Shot: Rumble(Who(e.a), 0, .35f, .07f); break;
                case Ev.Slam: Rumble(Who(e.a), .9f, .4f, .25f); break;
                case Ev.Doomed: Rumble(Who(e.a), .6f, .8f, .4f); break;
                case Ev.Spawn: Rumble(Who(e.a), .25f, .25f, .15f); break;
                case Ev.FlagTaken: Rumble(Who(e.a), .5f, .7f, .3f); break;
                case Ev.FlagHome: Rumble(Who(e.a), .2f, .6f, .2f); break;
                case Ev.FlagScored: Rumble(Who(e.a), 1, 1, .6f); break;
                default: foreach (var h in stages) h.Rumble(e, feel); break;
            }
        }
        static readonly HeroStage[] stages = HeroStage.All(); static readonly System.Action<int, float, float, float> feel = (hero, l, h, t) => Rumble(Who(hero), l, h, t);
        static int Who(int hero) => hero < 0 ? -1 : hero == match.me ? 0 : hero == match.second ? 1 : -1;
        static void Rumble(int i, float l, float h, float time)
        {
            if (i < 0 || pads[i] == null || !pads[i].added) return; bool on = Time.unscaledTime < until[i]; low[i] = on ? Mathf.Max(low[i], l) : l; high[i] = on ? Mathf.Max(high[i], h) : h;
            until[i] = Mathf.Max(on ? until[i] : 0, Time.unscaledTime + time); pads[i].SetMotorSpeeds(low[i], high[i]);
        }
        static void Decay() { for (int i = 0; i < 2; i++) if (until[i] > 0 && Time.unscaledTime >= until[i]) Hush(i); }
        static void Quiet() { for (int i = 0; i < 2; i++) if (until[i] > 0) Hush(i); }
        static void Hush(int i) { until[i] = low[i] = high[i] = 0; if (pads[i] != null && pads[i].added) pads[i].SetMotorSpeeds(0, 0); }
    }
}
