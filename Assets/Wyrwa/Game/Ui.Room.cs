using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Wyrwa
{
    /// <summary>A room before the match, over wifi or over the internet: both teams face each other, the map with its rules stands between them, and the chosen map fills the background.</summary>
    public sealed partial class Ui
    {
        // Filled in by Ui.Online.cs. Without it the menu offers no play over the internet.
        /// <summary>What the two buttons for play over the internet do: opening a room, and joining one by its code.</summary>
        partial void OnlineActions(ref Action host, ref Action join);
        /// <summary>The code of the open room, "" when it is open only in the wifi.</summary>
        partial void OnlineCode(ref string code);

        VisualElement roomBack, lobbyBody; string lobbyKey; float copied; static int shownBack;
        /// <summary>An empty screen with the given map behind it, out of focus.</summary>
        VisualElement MapScreen(int arena) { var s = Screen(null); roomBack = El(s, "fill bg"); shownBack = -1; Behind(arena); El(s, "fill veil"); return In(El(Safe(s), "fill"), "from-low", 0); }
        void Behind(int arena) { if (arena < 0 || arena == shownBack || roomBack == null) return; shownBack = arena; roomBack.style.backgroundImage = Resources.Load<Texture2D>("UI/pokoj" + arena); }

        public void Lobby() { lobbyBody = MapScreen(App.Arena); lobbyKey = null; copied = 0; }
        /// <summary>botLevel and arena: what the host chose, for guests; -1 when the room does not say.</summary>
        public void LobbyState(Slot[] slots, int you, bool host, string hostName, string address, int botLevel = -1, int arena = -1)
        {
            if (lobbyBody == null) return; if (host) { botLevel = BotLevel; arena = App.Arena; } string code = ""; OnlineCode(ref code); code = code ?? ""; bool told = Time.unscaledTime < copied;
            string key = you + address + botLevel + "," + arena + code + told; foreach (var q in slots) key += q.name + q.team + q.ready + q.bot + q.hero; if (key == lobbyKey) return; lobbyKey = key; var p = lobbyBody; p.Clear(); Behind(arena);

            var r = El(p, "room-head"); Txt(r, host ? "Twój pokój" : "Pokój gracza " + hostName, "h1 room-title");
            if (code != "")
            {
                var c = El(r, "code"); Txt(c, "Kod", "cap"); Txt(c, code, "signs"); Btn(r, told ? "Skopiowano" : "Kopiuj kod", () => { GUIUtility.systemCopyBuffer = code; copied = Time.unscaledTime + 2; }, "flat copy");
            }
            else Txt(r, host ? $"Znajomi w tej samej sieci wifi zobaczą go w „Dołącz do pokoju”. Adres: {address}" : "", "muted wrap room-say");

            r = El(p, "sides"); int own = you >= 0 ? slots[you].team : 0; Side_(0); var mid = El(r, "between"); Side_(1);
            void Side_(int side)
            {
                int t = side == 0 ? own : 1 - own; var b = El(r, "side " + (side == 0 ? "ours" : "theirs")); var top = El(b, "side-head"); Txt(top, SideName(side), "g side-name " + Ink(side));
                if (you >= 0 && t != own) Btn(top, "Przejdź tutaj", () => app.SwitchTeam((byte)t), "flat hop");
                for (int i = 0; i < slots.Length; i++) if (slots[i].team == t) Seat(b, side, slots[i], i == you);
            }
            BigMap(mid, arena < 0 ? 0 : arena, host ? () => App.Arena = (App.Arena + 1) % Arenas.All.Length : null, host ? "Zmień mapę" : "");
            if (botLevel >= 0) Bots(mid, botLevel, host ? () => BotLevel = (BotLevel + 1) % 3 : null, "");

            bool all = true; foreach (var q in slots) all &= q.ready; r = El(p, "room-foot"); Btn(r, "Opuść pokój", () => app.ToMenu(), "alt"); Txt(r, host ? "" : "Mecz zacznie gospodarz, gdy wszyscy będą gotowi.", "muted wrap room-note");
            if (host) Btn(r, all ? "Zacznij mecz" : "Czekam na gotowość graczy", () => app.StartHosted(), "main low start").SetEnabled(all); else { bool rd = you >= 0 && slots[you].ready; Btn(r, rd ? "Cofnij gotowość" : "Gotowy", () => app.ToggleReady(), rd ? "start" : "main low start"); }
        }
        /// <summary>One place in a team: a person with the head of his hero, or a bot.</summary>
        static void Seat(VisualElement p, int side, in Slot q, bool me)
        {
            var l = El(p, "seat " + (side == 0 ? "blue" : "red") + (q.bot ? " bot" : "")); var n = El(l, "niche"); if (q.bot) Sign(n, "gracz", Side[side]); else Add(n, new Face(true, q.hero) { whole = true }, "face");
            Txt(l, q.name + (me ? " (ty)" : ""), "name"); Txt(l, q.bot ? "bot" : q.ready ? "gotowy" : "czeka", "state " + (q.ready && !q.bot ? "lamp" : "muted"));
        }
        /// <summary>The chosen map in a frame, with its mode and rules. With an action it is a button that goes on to the next one.</summary>
        static VisualElement BigMap(VisualElement p, int arena, Action next, string hint)
        {
            var a = Arenas.Get(arena); VisualElement b = next != null ? Bare(p, "", next, "map-big") : El(p, "map-big"); Pic(b, MapPicture(arena), "map-pic"); if (hint != "") Txt(b, hint, "map-turn"); var t = El(b, "map-name"); Txt(t, a.name, "g"); Txt(t, a.mode, "small"); El(b, "rim"); return b;
        }
        /// <summary>How good the bots are, in words and skulls. With an action it is a button that goes on to the next level.</summary>
        static VisualElement Bots(VisualElement p, int level, Action next, string hint)
        {
            VisualElement b = next != null ? Bare(p, "", next, "bots") : El(p, "bots"); Txt(b, "Boty", "small muted"); Txt(b, LevelName[level], "g"); var k = El(b, "row"); for (int j = 0; j < 3; j++) Sign(k, "czaszka", j <= level ? Lamp : new Color(1, 1, 1, .16f)); if (hint != "") Txt(b, hint, "map-turn"); return b;
        }
    }
}
