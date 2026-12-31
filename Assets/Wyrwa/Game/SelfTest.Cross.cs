using System.Collections;
using UnityEngine;

namespace Wyrwa
{
    public sealed partial class SelfTest
    {
        /// <summary>The crosshair on the sky, on the ground, in the cave, over an opponent, with a shot and with a hit; and that it gives the pointer back.</summary>
        IEnumerator CrossRun()
        {
            void Want(bool ok, string what) { if (!ok) errors++; Debug.Log($"SELFTEST {(ok ? "ok" : "FAIL")} {what}"); }
            Crosshair Cross() => UnityEngine.UIElements.UQueryExtensions.Q<Crosshair>(ui.root); bool On() => Cross() != null && Cross().Shown;
            Want(!On() && Cursor.visible, "menu: normal pointer"); yield return Click("Graj z botami"); yield return new WaitForSeconds(.3f); Want(!On() && Cursor.visible, "choosing a hero: normal pointer");
            var idle = new PlayerInput(); Drive = s => idle; yield return Click("Graj od razu"); yield return new WaitForSeconds(4); var w = (Current as HostSession).world; for (int i = 0; i < 4; i++) w.ReplaceIdle(i); w.Bench(4);
            void Put(int i, float x, float y, int face) { ref var p = ref w.players[i]; p.hero = 0; p.alive = true; p.hp = Tune.MaxHp; p.pos = new V2(x, y); p.vel = default; p.facing = (sbyte)face; p.aim = face > 0 ? 0 : Mathf.PI; p.shield = 0; p.weapon = 0; p.fireCd = 0; w.inputs[i] = new PlayerInput { aim = p.aim }; if (i == 0) idle = w.inputs[i]; }
            int foe = -1; for (int i = 1; i < 4; i++) if (w.players[i].team != w.players[0].team) foe = i; for (int i = 1; i < 4; i++) if (i != foe) Put(i, 14, 40, 1);
            void At(float x, float y) { var v = cam.WorldToViewportPoint(new Vector3(x, y, 0)); Crosshair.Probe = new Vector2(v.x, v.y); }
            foreach (var (tag, x, y) in new[] { ("", 52f, 34f), ("deep", 53f, 5.5f) })
            {
                Put(0, x, y, 1); Put(foe, x + 6, y, -1); yield return new WaitForSeconds(1.2f); float gy = w.players[0].pos.y; var hit = w.players[foe].Center;
                At(x + 3, gy + 4.5f); yield return null; yield return null; Want(On() && !Cursor.visible, "match" + tag + ": crosshair, no pointer"); yield return Shot("cross" + tag + "1"); At(x + 2, gy - 2); yield return null; yield return null; yield return Shot("cross" + tag + "2");
                At(hit.x, hit.y); idle.aim = (hit - w.players[0].Center).Angle; yield return new WaitForSeconds(.1f); yield return Shot("cross" + tag + "3"); float hp = w.players[foe].hp; idle.buttons = Btn.Fire; yield return new WaitForSeconds(.06f); idle.buttons = 0; yield return Shot("cross" + tag + "4");
                float e = Time.time + 1.5f; while (Time.time < e && w.players[foe].hp >= hp) yield return null; Want(w.players[foe].hp < hp, "the shot lands"); yield return null; yield return null; yield return Shot("cross" + tag + "5"); yield return new WaitForSeconds(1);
            }
            Crosshair.Probe = null; ui.TogglePause(); yield return null; yield return null; Want(!On() && Cursor.visible, "pause: normal pointer"); ui.TogglePause(); Crosshair.Probe = new Vector2(.5f, .5f); yield return null; yield return null; Want(On() && !Cursor.visible, "after the pause: crosshair"); app.ToMenu(); yield return null; Want(!On() && Cursor.visible, "back in the menu: normal pointer"); Crosshair.Probe = null; Quit("cross");
        }
    }
}
