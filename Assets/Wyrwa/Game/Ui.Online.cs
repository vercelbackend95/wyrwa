using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Wyrwa
{
    /// <summary>Playing over the internet: typing the code of a room, and waiting for it.</summary>
    public sealed partial class Ui
    {
        /// <summary>This copy of the game knows where the server is. Without it only the wifi is offered.</summary>
        static bool CanGoOnline => Online.Address != "";

        // The menu and the room (Ui.cs) ask here; what they look like is theirs
        partial void OnlineActions(ref Action host, ref Action join) { if (!CanGoOnline) return; host = app.HostOnline; join = app.OpenJoinCode; }
        partial void OnlineCode(ref string code) => code = app.RoomCode;

        // ---------- the code ----------
        /// <summary>Typing the code. On a touch screen the letters are on the screen itself: a browser on a phone does not open its keyboard for a game.</summary>
        public void JoinCode(string error, string typed = "")
        {
            var s = Screen("menu-bg"); El(s, "fill shade soft"); var p = In(El(Safe(s), "panel wide"), "from-left", 0); string code = Online.Clean(typed); Button go = null; Label big = null; TextField f = null;
            void Join() { if (code.Length == Online.CodeLength) app.JoinCode(code); }
            void Show() { go.SetEnabled(code.Length == Online.CodeLength); if (big != null) big.text = Spaced(code.PadRight(Online.CodeLength, '_')); }
            var top = El(p, "row"); Txt(top, "Wpisz kod pokoju", "h1").style.flexGrow = 1;
            if (Controls.Touch) { big = Txt(top, "", "h1 lamp"); big.style.fontSize = 40; }
            if (!string.IsNullOrEmpty(error)) Txt(p, error, "alert"); else if (!Controls.Touch) Txt(p, "Pięć znaków. Kod ma na ekranie każdy, kto już jest w pokoju.", "muted wrap");
            if (Controls.Touch)
            {
                var keys = El(p); keys.style.marginTop = 6; keys.style.marginLeft = keys.style.marginRight = -14; const int Row = 11;
                for (int i = 0; i <= Online.Letters.Length; i += Row)
                {
                    var r = El(keys, "row"); r.style.marginBottom = -8;
                    for (int j = i; j < Math.Min(i + Row, Online.Letters.Length); j++) { char c = Online.Letters[j]; Key(r, c.ToString(), () => { if (code.Length < Online.CodeLength) code += c; Show(); }); }
                    if (i + Row > Online.Letters.Length) Key(r, "Usuń", () => { if (code.Length > 0) code = code.Substring(0, code.Length - 1); Show(); }, 2);
                }
            }
            else
            {
                var box = El(p, "nook"); box.style.marginTop = 10; f = Field(box, code, 12); f.AddToClassList("code-field"); f.RegisterValueChangedCallback(e => { code = Online.Clean(e.newValue); if (e.newValue != code) f.SetValueWithoutNotify(code); Show(); });
                f.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) Join(); }, TrickleDown.TrickleDown); f.schedule.Execute(() => f.Focus()).StartingIn(60);
            }
            var foot = El(p, "foot"); if (Controls.Touch) foot.style.marginTop = 12; Btn(foot, "Wróć", () => app.ToMenu(), "alt"); go = Btn(foot, "Dołącz", Join, "main low grow"); Show();
        }
        static void Key(VisualElement r, string t, Action a, int wide = 1) { var b = Bare(r, t, a, "key"); b.style.flexGrow = wide; b.style.flexBasis = 0; b.style.height = 58; b.style.marginTop = 0; b.style.marginLeft = b.style.marginRight = -3; b.style.paddingLeft = b.style.paddingRight = 0; b.style.fontSize = 22; b.focusable = false; }
        static string Spaced(string s) => string.Join(" ", s.ToCharArray());

        /// <summary>While a room is being opened or looked for. It may take a few seconds.</summary>
        public void Waiting(string what)
        {
            var s = Screen("menu-bg"); El(s, "fill shade soft"); var p = In(El(Safe(s), "panel narrow"), "from-left", 0); var t = Txt(p, what, "h1 wait"); t.style.fontSize = 28; t.style.unityTextAlign = TextAnchor.MiddleCenter; int n = 0; t.schedule.Execute(() => t.text = what + new string('.', n = n % 3 + 1)).Every(400);
            var f = El(p, "foot"); Focus(Btn(f, "Wróć", () => app.ToMenu(), "alt grow"));
        }
    }
}
