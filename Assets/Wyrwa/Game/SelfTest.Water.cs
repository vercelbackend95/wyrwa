using System;
using System.Collections;
using UnityEngine;

namespace Wyrwa
{
    public sealed partial class SelfTest
    {
        /// <summary>Aqua's water on level ground of every material, and a wave that runs straight into a wall. The places are found on the map, not written down here.
        /// Then the match ends, a new one starts and is left for the menu, each time with water still running.</summary>
        IEnumerator WaterRun()
        {
            var idle = new PlayerInput(); Drive = s => idle; int aqua = Array.FindIndex(Heroes.All, d => d.art == "aqua"); yield return new WaitForSeconds(2); yield return Click("Graj z botami"); yield return new WaitForSeconds(.6f); yield return Click("Graj od razu"); yield return new WaitForSeconds(4);
            World w = null; int me = 0; void Alone() { w = (Current as HostSession).world; me = (Current as HostSession).me; for (int i = 0; i < Teams.All; i++) { w.ReplaceIdle(i); w.inputs[i] = default; if (i != me) { w.players[i].alive = false; w.players[i].respawn = 1e6f; } } if (w.hasSmith) w.smithIn = 1e6f; }
            void Put(float x, float up) { ref var p = ref w.players[me]; p.used = true; p.alive = true; p.respawn = 0; p.hero = (byte)aqua; p.hp = Tune.MaxHp; p.pos = new V2(x, up); p.vel = default; p.cd1 = p.cd2 = p.cd3 = 0; p.shield = 0; }
            IEnumerator Do(Btn b, float aim, float time) { idle = new PlayerInput { aim = aim, buttons = b }; yield return new WaitForSeconds(time); idle.buttons = 0; }
            Alone(); var t = w.terrain; Vector2 last = default;
            // Height of the ground when it is level and open for so many metres from x to the right, or -1
            float Level(float x, float y, float wide)
            {
                if (t.Solid(x, y) || !t.Solid(x, y - .25f)) return -1; for (float u = 0; u <= wide; u += .25f) { if (t.Solid(x + u, y + .12f) || !t.Solid(x + u, y - .45f)) return -1; for (float v = .5f; v < 3.6f; v += .5f) if (t.Solid(x + u, y + v)) return -1; }
                foreach (var q in w.map.pads) if (q.x > x - 1.5f && q.x < x + wide + 1.5f && Mathf.Abs(q.y - y) < 2) return -1; return y;
            }
            bool Find(Mat m, float wide, bool wall, out Vector2 at)
            {
                at = default; for (float y = 60; y > 2; y -= .25f) for (float x = 3; x < 108 - wide; x += .5f)
                {
                    if (Level(x, y, wide) < 0 || !wall && t.MatAt(x + wide * .5f, y - .4f) != m) continue; bool all = true; for (float v = .5f; v < 3 && wall; v += .25f) all &= t.Solid(x + wide + .9f, y + v); if (all) { at = new Vector2(x, y); return true; }
                }
                return false;
            }
            foreach (var (tag, m) in new[] { ("dirt", Mat.Dirt), ("rock", Mat.Rock), ("brick", Mat.Brick), ("metal", Mat.Metal) })
            {
                Vector2 at = default; bool found = false; foreach (float wide in new[] { 9f, 7.5f, 6f, 5f }) if (found = Find(m, wide, false, out at)) { Debug.Log($"SELFTEST water {tag}: level for {wide} m at {at}"); break; } if (!found) { Debug.Log($"SELFTEST water {tag}: no level place on this map"); continue; } last = at;
                Put(at.x + .6f, at.y + .1f); idle = default; MatchView.Look = new Vector3(at.x + 3.5f, at.y + 1.6f, 13); yield return new WaitForSeconds(1.2f); yield return Do(Btn.Fire, -.28f, 1.4f); yield return Shot("x_" + tag + "jet"); yield return new WaitForSeconds(.5f); yield return Shot("x_" + tag + "pool0"); yield return new WaitForSeconds(.8f); yield return Shot("x_" + tag + "pool1");
                Put(at.x + .6f, at.y + .1f); yield return Do(Btn.Skill1, .05f, .1f); yield return new WaitForSeconds(.4f); yield return Shot("x_" + tag + "wave"); yield return new WaitForSeconds(1.4f); yield return Shot("x_" + tag + "after0"); yield return new WaitForSeconds(.7f); yield return Shot("x_" + tag + "after1");
            }
            Vector2 a = default; bool ok = false; foreach (float wide in new[] { 8f, 6.5f, 5f, 4f }) if (ok = Find(0, wide, true, out a)) { Debug.Log($"SELFTEST water wall: {wide} m of level ground before a wall at {a}"); break; }
            if (ok) { Put(a.x + .4f, a.y + .1f); idle = default; MatchView.Look = new Vector3(a.x + 4, a.y + 2, 14); yield return new WaitForSeconds(1.2f); yield return Do(Btn.Skill1, .05f, .1f); for (int k = 0; k < 7; k++) { yield return new WaitForSeconds(k < 4 ? .25f : .55f); yield return Shot("x_wall" + k); } } else Debug.Log("SELFTEST water wall: none after level ground on this map"); if (ok) last = a;

            // A match ends in the middle of a wave, the next one begins with water, and that one is left for the menu
            MatchView.Look = null; Put(last.x + .4f, last.y + .1f); yield return Do(Btn.Skill1, .05f, .3f); w.score[w.players[me].team] = 1000; yield return new WaitForSeconds(3); yield return Click("Jeszcze raz"); yield return new WaitForSeconds(1); yield return Click("Graj od razu"); yield return new WaitForSeconds(4);
            var old = w; Alone(); if (old == w) Debug.LogError("SELFTEST water: no new match"); Put(last.x + .4f, last.y + .1f); yield return Do(Btn.Skill1, .05f, .1f); yield return new WaitForSeconds(.35f); var f = FindAnyObjectByType<WaterField>(); if (f && f.work > 0) Debug.Log($"SELFTEST ok water runs in the second match ({f.work:0.00} ms)"); else Debug.LogError("SELFTEST FAILED no water in the second match"); yield return Shot("second");
            ui.TogglePause(); yield return new WaitForSeconds(.4f); yield return Click("Zakończ mecz"); yield return new WaitForSeconds(2); yield return Shot("menu"); Quit("water");
        }
    }
}
