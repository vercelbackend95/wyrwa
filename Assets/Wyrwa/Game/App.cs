using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Wyrwa
{
    /// <summary>Starts everything and moves between menu, lobby and match.</summary>
    public sealed class App : MonoBehaviour
    {
        enum At { Menu, Join, JoinCode, Opening, HostLobby, GuestLobby, Duo, Match }
        At at; Camera cam; Ui ui; MatchView view; Session session; HostServer server; ClientSession client; Lan.Finder finder; bool skipped; string playerName;
        public int Humans => server?.Humans ?? 1; public bool Offline => server == null && client == null; double Now => Time.realtimeSinceStartupAsDouble;
        public string PlayerName { get => playerName; set { playerName = string.IsNullOrWhiteSpace(value) ? "Gracz" : value.Trim(); PlayerPrefs.SetString("name", playerName); } }

        /// <summary>On a computer the game always opens on the whole screen, whatever was remembered from the last time. Alt+Enter gives a window until it is closed.
        /// "-screen-fullscreen 0" on the command line starts it in a window, for instance to run it twice side by side.</summary>
        static void WholeScreen()
        {
            if (Application.isEditor || Application.isBatchMode || Application.isMobilePlatform || Application.platform == RuntimePlatform.WebGLPlayer || Array.Exists(Environment.GetCommandLineArgs(), a => a.StartsWith("-screen-"))) return;
            var d = Display.main; UnityEngine.Screen.SetResolution(d.systemWidth, d.systemHeight, FullScreenMode.FullScreenWindow);
        }
        void Awake()
        {
            WholeScreen(); Online.Address = Relay();
            Application.targetFrameRate = Application.isMobilePlatform ? 60 : 144; Application.runInBackground = true; UnityEngine.Screen.sleepTimeout = SleepTimeout.NeverSleep; Controls.Touch = Application.isMobilePlatform;
            playerName = PlayerPrefs.GetString("name", "Gracz"); AudioListener.volume = PlayerPrefs.GetFloat("volume", .7f); RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            new GameObject("Sound").AddComponent<Sfx>(); cam = MatchView.MakeCamera(); ui = new GameObject("Interface").AddComponent<Ui>(); ui.Init(this, cam); string invited = Invited(); if (invited != "") JoinCode(invited); else ToMenu(); Rehearsal.Begin(cam); gameObject.AddComponent<Sharpness>(); gameObject.AddComponent<SelfTest>().Begin(this, cam, ui);
        }
        public void CycleVolume() { float v = AudioListener.volume; v = v > .85f ? 0 : v > .55f ? 1 : v > .2f ? .7f : .35f; AudioListener.volume = v; PlayerPrefs.SetFloat("volume", v); }

        /// <summary>For tests: "-hero 1" on the command line plays that hero and leaves the remembered choice alone. -1 = not given.</summary>
        public static readonly int Forced = Given("-hero"); static int Given(string what) { var v = Environment.GetCommandLineArgs(); int i = Array.IndexOf(v, what); return i >= 0 && i + 1 < v.Length && int.TryParse(v[i + 1], out int n) ? n : -1; }
        /// <summary>The map and mode of the next match, a place in Arenas.All. The last choice is remembered. The automatic tests begin on the first map, or on the one after "-arena", and leave the remembered choice alone.</summary>
        public static int Arena { get => Mathf.Clamp(arena >= 0 ? arena : arena = Given("-arena") is int n && n >= 0 ? n : Tested ? 0 : PlayerPrefs.GetInt("arena", 0), 0, Arenas.All.Length - 1); set { arena = value; if (!Tested) PlayerPrefs.SetInt("arena", value); } }
        static int arena = -1; static readonly bool Tested = Array.Exists(Environment.GetCommandLineArgs(), a => a == "-arena" || a.EndsWith("test") && a[0] == '-');
        /// <summary>The hero of the player at this screen. The last choice is remembered.</summary>
        public static byte Hero { get => Heroes.Playable(Forced >= 0 ? Forced : PlayerPrefs.GetInt("hero", 0)); set => PlayerPrefs.SetInt("hero", value); }
        /// <summary>A choice on the hero screen: alone at once, over wifi the host decides and everybody sees it.</summary>
        public void PickHero(byte h) { Hero = h; if (client != null) client.SetHero(h); else if (session is HostSession g && g.me >= 0) { g.world.Choose(g.me, h); if (server != null) server.slots[g.me].hero = h; } }

        void Drop(bool net)
        {
            Couch.Stop(); if (view) Destroy(view.gameObject); view = null; if (session != null && session != client) session.Dispose(); session = null; if (!net) return;
            client?.Dispose(); client = null; server?.Dispose(); server = null; finder?.Dispose(); finder = null;
        }
        static List<PlayerSetup> Bots(string me)
        {
            var l = new List<PlayerSetup> { new PlayerSetup { team = 0, name = me, hero = Hero } }; for (int i = 1; i < Teams.All; i++) { var b = HostServer.Bot(i); l.Add(new PlayerSetup { bot = true, team = b.team, name = b.name }); } Teams.Cast(l, Seed); return l;
        }
        static uint Seed => (uint)UnityEngine.Random.Range(1, int.MaxValue);

        /// <summary>What is behind the menu and the lobbies: the empty map with the camera drifting over it. Nobody plays there, the rules never run and it makes no sound.</summary>
        void Backdrop() { var h = new HostSession(new List<PlayerSetup>(), Seed, -1, null); h.me = 0; session = h; view = MatchView.Create(h, cam, true); Sfx.I.Hush(true); }
        public void ToMenu() => ToMenu(null);
        public void ToMenu(string error) { Drop(true); at = At.Menu; Backdrop(); ui.Menu(error); }
        public void PlayBots() { Drop(true); skipped = false; Enter(new HostSession(Bots(playerName), Seed, 0, null, Ui.BotLevel, -1, Arena)); }
        void Enter(Session s) { at = At.Match; session = s; Sfx.I.Hush(false); view = MatchView.Create(s, cam, false); view.onEvent = ui.OnEvent; if (s.second >= 0) view.onEvent += Couch.OnEvent; ui.Match(s, view, Offline); }
        /// <summary>Two people with two gamepads at this screen. Together: both in one team, bots fill it up. Otherwise each has a team of bots.</summary>
        public void PlayDuo()
        {
            Drop(true); skipped = true; int other = Couch.Together ? 2 : 1; var l = new List<PlayerSetup>(); for (int i = 0; i < Teams.All; i++) { var b = HostServer.Bot(i); bool man = i == 0 || i == other; l.Add(new PlayerSetup { bot = !man, team = b.team, name = i == 0 ? "Gracz 1" : man ? "Gracz 2" : b.name, hero = man ? Couch.Hero(i == 0 ? 0 : 1) : (byte)0 }); } Teams.Cast(l, Seed);
            var h = new HostSession(l, Seed, 0, null, Ui.BotLevel, other, Couch.Arena); h.world.timer = 0; Couch.Start(h); Enter(h);
        }
        public void OpenDuo() { Drop(true); Backdrop(); at = At.Duo; Couch.Open(); ui.DuoRoom(); }
        /// <summary>The same kind of match once more.</summary>
        public void Again() { if (session != null && session.second >= 0) PlayDuo(); else PlayBots(); }
        public void SkipSelect() { if (session is HostSession h && Offline && !skipped) { skipped = true; h.world.timer = 0; } }

        public void HostRoom()
        {
            try { Drop(true); server = new HostServer(playerName, Teams.Size); server.slots[0].hero = Hero; Backdrop(); at = At.HostLobby; ui.Lobby(); } catch (System.Net.Sockets.SocketException e) { ToMenu("Nie udało się otworzyć pokoju: " + e.Message); }
        }
        // ---------- over the internet ----------
        /// <summary>Address of the server that joins players: Resources/online.txt, or "-relay" on the command line for tests. It is no secret. Empty turns playing over the internet off.</summary>
        static string Relay() { var v = Environment.GetCommandLineArgs(); int i = Array.IndexOf(v, "-relay"); if (i >= 0 && i + 1 < v.Length) return v[i + 1]; var t = Resources.Load<TextAsset>("online"); return t ? t.text.Trim() : ""; }
        /// <summary>In a browser the page can be opened with a code: ...?pokoj=ABCDE goes straight to that room.</summary>
        static string Invited() { if (Online.Address == "" || Application.platform != RuntimePlatform.WebGLPlayer) return ""; string u = Application.absoluteURL; int i = u.IndexOf("pokoj=", StringComparison.Ordinal); if (i < 0) return ""; u = u.Substring(i + 6); i = u.IndexOfAny(new[] { '&', '#' }); u = Online.Clean(i >= 0 ? u.Substring(0, i) : u); return u.Length == Online.CodeLength ? u : ""; }
        /// <summary>The code of the room on the internet, "" on the wifi and alone.</summary>
        public string RoomCode => server?.room?.code ?? client?.Room?.code ?? "";
        public void HostOnline() { Drop(true); server = new HostServer(playerName, Teams.Size, new Online()); server.slots[0].hero = Hero; Backdrop(); at = At.Opening; ui.Waiting("Zakładam pokój"); }
        public void OpenJoinCode() => OpenJoinCode(null);
        void OpenJoinCode(string error, string typed = "") { Drop(true); Backdrop(); at = At.JoinCode; ui.JoinCode(error, typed); }
        public void JoinCode(string text)
        {
            string code = Online.Clean(text); if (code.Length != Online.CodeLength) { OpenJoinCode($"Kod ma {Online.CodeLength} znaków.", code); return; }
            Drop(true); client = new ClientSession(new Online(code), playerName); client.SetHero(Hero); Backdrop(); at = At.Opening; ui.Waiting("Szukam pokoju");
        }
        /// <summary>Waits until the room is there. True: something changed.</summary>
        bool Opened()
        {
            if (server != null) { if (server.Error != null) ToMenu(server.Error); else if (RoomCode != "") { at = At.HostLobby; ui.Lobby(); } else return false; return true; }
            client.Update(Now, 0, default); if (client.error != null) { OpenJoinCode(client.error, client.Room.code); return true; } if (!client.connected || client.lobby.Length == 0) return false; at = At.GuestLobby; ui.Lobby(); return true;
        }

        public void OpenJoin() => OpenJoin(null);
        void OpenJoin(string error) { Drop(true); Backdrop(); at = At.Join; try { finder = new Lan.Finder(); } catch (System.Net.Sockets.SocketException) { error = "Nie można szukać pokoi w tej sieci. Wpisz adres ręcznie."; } ui.Join(error); }
        public void JoinAddress(string text)
        {
            var p = text.Trim().Split(':'); int port = Lan.Port + 1; if (!IPAddress.TryParse(p[0], out var ip) || (p.Length > 1 && !int.TryParse(p[1], out port)) || port < 1 || port > 65535) { OpenJoin("Ten adres nie wygląda dobrze. Przykład: 192.168.0.12:47812"); return; }
            JoinGame(new IPEndPoint(ip, port));
        }
        public void JoinGame(IPEndPoint a)
        {
            try { var c = new ClientSession(a, playerName); Drop(true); client = c; c.SetHero(Hero); Backdrop(); at = At.GuestLobby; ui.Lobby(); } catch (Exception e) when (e is IOException || e is System.Net.Sockets.SocketException) { OpenJoin("Nie udało się połączyć z pokojem. Sprawdź, czy gospodarz nadal go ma otwarty."); }
        }
        public void SwitchTeam(byte t) { if (server != null) server.SetTeam(0, t); else client?.SetTeam(t); }
        public void ToggleReady() { if (client == null) return; foreach (var s in client.lobby) if (s.you) client.Ready(!s.ready); }
        public void StartHosted() { if (server == null || !server.AllReady) return; if (view) Destroy(view.gameObject); var h = new HostSession(server.Setup(), Seed, 0, server, Ui.BotLevel, -1, server.Arena); server.Begin(h.world); Enter(h); }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .1f); server?.Update(Now); var k = Keyboard.current;
            if (at == At.Match && k != null && k.escapeKey.wasPressedThisFrame) ui.TogglePause();
            if (at == At.Duo) { ui.DuoState(); if (Couch.Pick()) { PlayDuo(); return; } if (Couch.left) { ToMenu(); return; } }
            if (at == At.Match && session != null && session.second >= 0) Couch.Tick(ui); else if (at == At.Match && Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame) ui.TogglePause();
            if (at == At.Join) { finder?.Update(Now); if (finder != null) ui.Games(finder.games); }
            if (at == At.Opening && Opened()) return;
            if (at == At.HostLobby && server?.Error != null) { ToMenu(server.Error); return; }
            if (at == At.HostLobby && server != null) { server.BotLevel = Ui.BotLevel; server.Arena = Arena; var ip = server.room != null ? null : Lan.LocalAddresses(); ui.LobbyState(server.slots, 0, true, playerName, ip == null ? "" : (ip.Count > 0 ? ip[0].ToString() : "127.0.0.1") + ":" + server.port); }
            if (client != null && at != At.Opening)
            {
                if (at == At.GuestLobby) { client.Update(Now, 0, default); int you = -1; for (int i = 0; i < client.lobby.Length; i++) if (client.lobby[i].you) you = i; if (client.lobby.Length > 0) ui.LobbyState(client.lobby, you, false, client.hostName, "", client.botLevel, client.arena); if (client.justStarted && client.players.Length > 0) { client.justStarted = false; Drop(false); Enter(client); } }
                if (client.error != null) { ToMenu(client.error); return; }
                if (client.backToLobby) { client.backToLobby = false; Drop(false); Backdrop(); at = At.GuestLobby; ui.Lobby(); }
            }
            if (session == null || view == null) return;
            if (at == At.Match)
            {
                var me = session.players[session.me]; var input = SelfTest.Drive != null ? SelfTest.Drive(session) : ui.Paused ? default : session.second >= 0 ? Couch.Read(0) : Controls.Read(cam, new Vector2(me.pos.x, me.pos.y), me.facing, ui.OverButton, Controls.Steered(me));
                if (session is HostSession pair && pair.second >= 0) pair.input2 = ui.Paused ? default : Couch.Read(1);
                if (!(ui.Paused && Offline)) session.Update(Now, dt, input);
                if (session is HostSession h && h.finished && server != null) { server.EndMatch(); Drop(false); Backdrop(); at = At.HostLobby; ui.Lobby(); return; }
                view.Tick(dt); ui.Tick(dt);
            }
            else view.Tick(dt);      // only the picture: the match behind the menu must stand still
        }
        void OnDestroy() { Drop(true); }
    }
}
