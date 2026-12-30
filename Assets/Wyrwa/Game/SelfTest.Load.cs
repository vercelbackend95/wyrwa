using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Wyrwa
{
    public sealed partial class SelfTest
    {
        /// <summary>The most work a match can make: eight people in one picture, all of them Aqua or one of each, with the smith and without. Nobody dies. Then her water at a hole and at a wall.
        /// Writes frame times without the limit of frames, and what the water alone costs (WaterField.cost, and .work on the other core).</summary>
        IEnumerator LoadRun()
        {
            yield return new WaitForSeconds(2); var idle = new PlayerInput(); Drive = s => idle; yield return Click("Graj z botami"); yield return new WaitForSeconds(.6f); yield return Click("Graj od razu"); yield return new WaitForSeconds(4);
            var w = (Current as HostSession).world; const int All = Teams.All; for (int i = 0; i < All; i++) w.ReplaceIdle(i); QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            int aqua = Array.FindIndex(Heroes.All, d => d.art == "aqua"); float hx = w.map.anvil.x, hy = w.map.hall != null ? w.map.hall[1] : 5;
            void Put(int i, float x, float up, int hero) { ref var p = ref w.players[i]; p.used = true; p.alive = true; p.respawn = 0; p.hero = (byte)hero; p.hp = Tune.MaxHp; p.pos = new V2(x, up); p.vel = default; p.cd1 = p.cd2 = p.cd3 = 0; p.shield = 0; }
            IEnumerator Measure(string what, float x, float up, float zoom, Func<int, int> hero, bool boss)
            {
                for (int i = 0; i < All; i++) Put(i, x - 10.5f + i * 3, up, hero(i)); MatchView.Look = new Vector3(x, up + 3, zoom); if (boss) w.SmithNow(); yield return new WaitForSeconds(boss ? 2.4f : 1);
                var ms = new List<float>(); float water = 0, most = 0, other = 0, top = 0, end = Time.realtimeSinceStartup + 7; int n = 0; var field = FindAnyObjectByType<WaterField>();
                while (Time.realtimeSinceStartup < end)
                {
                    for (int i = 0; i < All; i++) { if (!w.players[i].alive) Put(i, x - 10.5f + i * 3, up, hero(i)); w.players[i].hp = Tune.MaxHp; float t = Time.time + i * .37f; bool left = w.players[i].team == 1; w.inputs[i] = new PlayerInput { aim = left ? Mathf.PI - .1f : .1f, move = (sbyte)(Mathf.Sin(t * 1.7f) * 90), buttons = t % 3 < .1f ? Btn.Skill1 : t % 5 > 4.9f ? Btn.Skill2 : t % 7 > 6.9f ? Btn.Skill3 : Btn.Fire }; } idle = w.inputs[(Current as HostSession).me];
                    if (boss) w.players[SmithTune.Seat].hp = w.players[SmithTune.Seat].fullHp;
                    yield return null; ms.Add(Time.unscaledDeltaTime * 1000); if (!field) field = FindAnyObjectByType<WaterField>(); if (field) { water += field.cost; most = Mathf.Max(most, field.cost); other += field.work; top = Mathf.Max(top, field.work); n++; }
                }
                float sum = 0; foreach (float m in ms) sum += m; ms.Sort(); Debug.Log($"SELFTEST load {what}: fps {1000 * ms.Count / sum:0}, frame {sum / ms.Count:0.0} ms, 99 of 100 under {ms[(int)(ms.Count * .99f)]:0.0} ms, worst {ms[ms.Count - 1]:0.0} ms, over 16.7 ms {ms.FindAll(m => m > 16.7f).Count} of {ms.Count}; water {(n > 0 ? water / n : 0):0.00} ms, most {most:0.0} ms; on the other core {(n > 0 ? other / n : 0):0.00} ms, most {top:0.0} ms");
                yield return Shot(what); for (int i = 0; i < All; i++) w.inputs[i] = default; idle = default; yield return new WaitForSeconds(1.5f);
            }
            // Her water at a hole and at a wall
            for (int i = 1; i < All; i++) { w.players[i].alive = false; w.players[i].respawn = 1e6f; } int me = (Current as HostSession).me;
            foreach (var (tag, x, up) in new[] { ("hole", 51f, 34f), ("wall", w.map.hall != null ? w.map.hall[2] - 4.5f : 60, hy + .2f) })
            {
                Put(me, x, up, aqua); idle = new PlayerInput { aim = .05f }; yield return new WaitForSeconds(.8f); if (tag == "hole") for (int k = 0; k < 3; k++) w.Explode(new V2(x + 6, w.players[me].pos.y - k * 1.2f), 2.6f, 0, 0, 0, Cause.Rocket); yield return new WaitForSeconds(2.5f); MatchView.Look = new Vector3(x + (tag == "hole" ? 4 : 1), w.players[me].pos.y + 1.5f, 17);
                idle.buttons = Btn.Skill1; yield return new WaitForSeconds(.08f); idle.buttons = 0; for (int k = 0; k < 4; k++) { yield return new WaitForSeconds(k == 0 ? .45f : .5f); yield return Shot($"x_{tag}wave{k}"); }
                yield return new WaitForSeconds(1.5f); idle.aim = tag == "hole" ? -.35f : .05f; idle.buttons = Btn.Fire; yield return new WaitForSeconds(1.2f); yield return Shot($"x_{tag}jet"); idle.buttons = 0; yield return new WaitForSeconds(.5f); yield return Shot($"x_{tag}pool");
            }
            yield return Measure("mixed", 55, 35, 30, i => i % 6, false); yield return Measure("aqua4", 55, 35, 30, i => i % 2 == 0 ? aqua : i % 6, false); yield return Measure("aqua8", 55, 35, 30, i => aqua, false);
            if (w.map.hall != null) { yield return Measure("bossmixed", hx, hy + .2f, 30, i => i % 6, true); yield return Measure("bossaqua8", hx, hy + .2f, 30, i => aqua, true); }
            Quit("load");
        }
    }
}
