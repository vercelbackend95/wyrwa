using UnityEngine;
using UnityEngine.UIElements;

namespace Wyrwa
{
    /// <summary>What everybody reads about the vault: that it is open and for how long, who is looting it and how far they are, what it gave, and how to go in and out.</summary>
    public sealed partial class Ui
    {
        Label hoardName; readonly Label[] hoardKey = new Label[2]; VisualElement hoardBar, hoardFill, hoardFade; float hoardDark;
        static readonly Color GoldInk = new Color32(255, 206, 112, 255);
        void ClearHoard() { hoardName = null; hoardKey[0] = hoardKey[1] = null; hoardBar = hoardFill = hoardFade = null; hoardDark = 0; }

        void HoardTick(float dt)
        {
            if (!game.hasSmith || under == null) return; var h = game.hoard; bool on = h.open && game.phase == Phase.Playing;
            if (hoardBar == null)
            {
                hoardBar = El(under, "strip"); hoardBar.style.width = 250; hoardBar.style.marginTop = 4; hoardBar.style.paddingBottom = 6; hoardName = Txt(hoardBar, "", "small bone-t"); hoardName.style.unityTextAlign = TextAnchor.MiddleCenter;
                var t = El(hoardBar); t.style.height = 9; t.style.backgroundColor = new Color(.05f, .04f, .04f, 1); hoardFill = El(t); hoardFill.style.position = Position.Absolute; hoardFill.style.left = hoardFill.style.top = hoardFill.style.bottom = 0;
                hoardFade = El(null, "fill"); hud.Insert(0, hoardFade); hoardFade.style.backgroundColor = new Color(.09f, .05f, .01f, 1); for (int i = 0; i < 2; i++) { var k = hoardKey[i] = Txt(layer, "", "small strip bone-t"); k.style.position = Position.Absolute; k.style.width = 170; k.style.marginLeft = -85; k.style.unityTextAlign = TextAnchor.MiddleCenter; }
            }
            hoardBar.style.display = on ? DisplayStyle.Flex : DisplayStyle.None; hoardDark = Mathf.MoveTowards(hoardDark, 0, dt * 3.2f); hoardFade.style.display = hoardDark > 0 ? DisplayStyle.Flex : DisplayStyle.None; hoardFade.style.opacity = hoardDark * hoardDark;
            if (on)
            {
                bool foes = h.team >= 0 && game.Side(h.team) == 1; int left = Mathf.CeilToInt(Mathf.Max(0, HoardTune.Loot - h.time)); string who = h.team < 0 ? "" : Versus ? $"Gracz {game.Side(h.team) + 1} łupi skarbiec" : foes ? "Wróg łupi skarbiec" : "Łupicie skarbiec";
                Set(hoardName, h.held ? "Grabież stoi: dwie drużyny w skarbcu" : h.team < 0 ? $"Skarbiec otwarty jeszcze {Mathf.CeilToInt(game.smithIn)} s" : $"{who}: jeszcze {left} s"); hoardName.style.color = h.held ? Color.Lerp(Bone, Side[1], .5f + .5f * Mathf.Sin(Time.time * 9)) : h.team < 0 ? GoldInk : foes ? Side[1] : Bone;
                hoardFill.parent.style.display = h.team < 0 ? DisplayStyle.None : DisplayStyle.Flex; hoardFill.style.width = Length.Percent(Mathf.Clamp01(h.time / HoardTune.Loot) * 100); hoardFill.style.backgroundColor = h.held ? new Color(.55f, .50f, .44f) : h.team < 0 ? GoldInk : Versus ? Side[game.Side(h.team)] : foes ? Side[1] : GoldInk;
            }
            for (int n = 0; n < 2; n++)
            {   // in front of the door: which key
                int i = n == 0 ? game.me : game.second; var l = hoardKey[n]; bool here = on && i >= 0 && game.players[i].used && game.players[i].alive && game.players[i].grounded && World.AtDoor(game.map, game.players[i].pos); if (here) { var p = game.players[i]; Set(l, (Controls.Touch || game.second >= 0 || Controls.Padded ? "Gałka w dół: " : "S: ") + (p.InHoard ? "wyjdź" : "wejdź do skarbca")); here = Place(l, new Vector3(p.pos.x, p.pos.y - .35f, 0)); }
                l.style.display = here ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        void HoardEvent(in GameEvent e)
        {
            if (game.phase == Phase.Ended || under == null) return; int side = e.b >= 0 && e.b < 2 ? game.Side(e.b) : -1;
            switch (e.type)
            {
                case Ev.HoardIn: case Ev.HoardOut: if (game.Local(e.a)) hoardDark = 1; break;
                case Ev.HoardLoot: Herald(Versus ? $"Gracz {side + 1} łupi skarbiec!" : side == 0 ? "Twoja drużyna łupi skarbiec!" : "Przeciwnicy łupią skarbiec!", "lamp"); break;
                case Ev.HoardShut: if (e.kind == 0) Herald("Kowal wrócił, skarbiec zamknięty", "lamp"); break;
                case Ev.HoardLooted:
                    string who = e.a >= 0 && e.a < game.names.Length ? game.names[e.a] : "", gun = e.a >= 0 ? Heroes.All[game.players[e.a].hero].weapons[Weapons.Versions - 1].name : "";
                    if (game.Local(e.a) && !Versus) Shout("Skarbiec złupiony!", $"{gun} do pierwszej śmierci. Drużyna uleczona, umiejętności gotowe", 2.6f);
                    else if (side == 0 || Versus) Shout("Skarbiec złupiony!", $"{who} ma złotą broń. {(Versus ? "Zdrowie pełne" : "Drużyna uleczona")}, umiejętności gotowe", 2.4f);
                    else { Shout("Wróg złupił skarbiec!", $"{who} ma złotą broń, dopóki nie zginie", 2.4f); Sfx.I.Play("smithlost", .8f); } break;
            }
        }
    }
}
