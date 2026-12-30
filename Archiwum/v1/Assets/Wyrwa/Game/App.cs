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
        enum At { Menu, Join, HostLobby, GuestLobby, Match }
        At at; Camera cam; Ui ui; MatchView view; Session session; HostServer server; ClientSession client; Lan.Finder finder; bool skipped; string playerName;
        public int Humans => server?.Humans ?? 1; public bool Offline => server == null && client == null; double Now => Time.realtimeSinceStartupAsDouble;
        public string PlayerName { get => playerName; set { playerName = string.IsNullOrWhiteSpace(value) ? "Gracz" : value.Trim(); PlayerPrefs.SetString("name", playerName); } }

        void Awake()
        {
            Application.targetFrameRate = Application.isMobilePlatform ? 60 : 144; Application.runInBackground = true; UnityEngine.Screen.sleepTimeout = SleepTimeout.NeverSleep; Controls.Touch = Application.isMobilePlatform;
            playerName = PlayerPrefs.GetString("name", "Gracz"); AudioListener.volume = PlayerPrefs.GetFloat("volume", .7f); RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            new GameObject("Sound").AddComponent<Sfx>(); cam = MatchView.MakeCamera(); ui = new GameObject("Interface").AddComponent<Ui>(); ui.Init(this, cam); ToMenu(); gameObject.AddComponent<SelfTest>().Begin(this, cam, ui);
        }
        public void CycleVolume() { float v = AudioListener.volume; v = v > .85f ? 0 : v > .55f ? 1 : v > .2f ? .7f : .35f; AudioListener.volume = v; PlayerPrefs.SetFloat("volume", v); }

        void Drop(bool net)
        {
            if (view) Destroy(view.gameObject); view = null; if (session != null && session != client) session.Dispose(); session = null; if (!net) return;
            client?.Dispose(); client = null; server?.Dispose(); server = null; finder?.Dispose(); finder = null;
        }
        static List<PlayerSetup> Bots(string me)
        {
            var l = new List<PlayerSetup> { new PlayerSetup { team = 0, name = me } }; for (int i = 1; i < 4; i++) { var b = HostServer.Bot(i); l.Add(new PlayerSetup { bot = true, team = b.team, name = b.name }); } return l;
        }
        uint Seed => (uint)UnityEngine.Random.Range(1, int.MaxValue);

        void Demo() { var l = Bots("Bot Kilof"); l[0] = new PlayerSetup { bot = true, team = 0, name = "Bot Kilof" }; var h = new HostSession(l, Seed, -1, null); h.me = 0; h.world.timer = 0; session = h; view = MatchView.Create(h, cam, true); }
        public void ToMenu() => ToMenu(null);
        public void ToMenu(string error) { Drop(true); at = At.Menu; Demo(); ui.Menu(error); }
        public void PlayBots() { Drop(true); skipped = false; Enter(new HostSession(Bots(playerName), Seed, 0, null)); }
        void Enter(Session s) { at = At.Match; session = s; view = MatchView.Create(s, cam, false); view.onEvent = ui.OnEvent; ui.Match(s, view, Offline); }
        public void SkipSelect() { if (session is HostSession h && Offline && !skipped) { skipped = true; h.world.timer = 0; } }

        public void HostRoom()
        {
            try { Drop(true); server = new HostServer(playerName, 2); Demo(); at = At.HostLobby; ui.Lobby(); } catch (System.Net.Sockets.SocketException e) { ToMenu("Nie udało się otworzyć pokoju: " + e.Message); }
        }
        public void OpenJoin() => OpenJoin(null);
        void OpenJoin(string error) { Drop(true); Demo(); at = At.Join; try { finder = new Lan.Finder(); } catch (System.Net.Sockets.SocketException) { error = "Nie można szukać pokoi w tej sieci. Wpisz adres ręcznie."; } ui.Join(error); }
        public void JoinAddress(string text)
        {
            var p = text.Trim().Split(':'); int port = Lan.Port + 1; if (!IPAddress.TryParse(p[0], out var ip) || (p.Length > 1 && !int.TryParse(p[1], out port)) || port < 1 || port > 65535) { OpenJoin("Ten adres nie wygląda dobrze. Przykład: 192.168.0.12:47812"); return; }
            JoinGame(new IPEndPoint(ip, port));
        }
        public void JoinGame(IPEndPoint a)
        {
            try { var c = new ClientSession(a, playerName); Drop(true); client = c; Demo(); at = At.GuestLobby; ui.Lobby(); } catch (Exception e) when (e is IOException || e is System.Net.Sockets.SocketException) { OpenJoin("Nie udało się połączyć z pokojem. Sprawdź, czy gospodarz nadal go ma otwarty."); }
        }
        public void SwitchTeam(byte t) { if (server != null) server.SetTeam(0, t); else client?.SetTeam(t); }
        public void ToggleReady() { if (client == null) return; foreach (var s in client.lobby) if (s.you) client.Ready(!s.ready); }
        public void StartHosted() { if (server == null || !server.AllReady) return; if (view) Destroy(view.gameObject); var h = new HostSession(server.Setup(), Seed, 0, server); server.Begin(h.world); Enter(h); }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .1f); server?.Update(Now); var k = Keyboard.current;
            if (at == At.Match && k != null && k.escapeKey.wasPressedThisFrame) ui.TogglePause();
            if (at == At.Join) { finder?.Update(Now); if (finder != null) ui.Games(finder.games); }
            if (at == At.HostLobby && server != null) { var ip = Lan.LocalAddresses(); ui.LobbyState(server.slots, 0, true, playerName, (ip.Count > 0 ? ip[0].ToString() : "127.0.0.1") + ":" + server.port); }
            if (client != null)
            {
                if (at == At.GuestLobby) { client.Update(Now, 0, default); int you = -1; for (int i = 0; i < client.lobby.Length; i++) if (client.lobby[i].you) you = i; if (client.lobby.Length > 0) ui.LobbyState(client.lobby, you, false, client.hostName, ""); if (client.justStarted && client.players.Length > 0) { client.justStarted = false; Drop(false); Enter(client); } }
                if (client.error != null) { ToMenu(client.error); return; }
                if (client.backToLobby) { client.backToLobby = false; Drop(false); Demo(); at = At.GuestLobby; ui.Lobby(); }
            }
            if (session == null || view == null) return;
            if (at == At.Match)
            {
                var me = session.players[session.me]; var input = SelfTest.Drive != null ? SelfTest.Drive(session) : ui.Paused ? default : Controls.Read(cam, new Vector2(me.pos.x, me.pos.y), me.facing, ui.OverButton);
                if (!(ui.Paused && Offline)) session.Update(Now, dt, input);
                if (session is HostSession h && h.finished && server != null) { server.EndMatch(); Drop(false); Demo(); at = At.HostLobby; ui.Lobby(); return; }
                view.Tick(dt); ui.Tick(dt);
            }
            else { session.Update(Now, dt, default); if (session is HostSession h && h.finished) { Drop(false); Demo(); return; } view.Tick(dt); }
        }
        void OnDestroy() { Drop(true); }
    }
}
