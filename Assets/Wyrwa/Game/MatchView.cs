using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Wyrwa
{
    /// <summary>The 3D stage: ground, backdrop, heroes, camera, and reactions to game events.</summary>
    public sealed partial class MatchView : MonoBehaviour
    {
        public Camera cam; public Effects fx; public readonly HeroBody[] heroes = new HeroBody[Tune.MaxPlayers]; public System.Action<GameEvent> onEvent; public bool demo;
        Session s; MapLook look0; readonly HeroStage[] stages = HeroStage.All(); TerrainView ground; Transform props, live;
        Vector2 focus; float zoom = 36; int spectate = -1; readonly DuoCamera pair = new DuoCamera();
        const float Fov = 30;
        /// <summary>Test cameras: x, y and distance. Null in normal play.</summary>
        public static Vector3? Look;

        public static MatchView Create(Session s, Camera cam, bool demo)
        {
            var g = new GameObject("Match"); var v = g.AddComponent<MatchView>(); v.s = s; v.cam = cam; v.demo = demo; v.Build(); return v;
        }
        void Build()
        {
            ground = new GameObject("Ground").AddComponent<TerrainView>(); ground.transform.SetParent(transform, false); ground.Init(s.terrain, s.map, look0 = MapLook.Of(s.map.arena));
            props = new GameObject("Props").transform; props.SetParent(transform, false); live = new GameObject("Live").transform; live.SetParent(transform, false); fx = new GameObject("Effects").AddComponent<Effects>(); fx.transform.SetParent(transform, false); fx.Init(s); foreach (var h in stages) h.Enter(this, s, fx);
            LightInit(); Decorate(); UnderInit(); Castles(); Treasury(); Cover(); Phone.Lighten(props); focus = new Vector2(Terrain.Width / 2, 36);
        }
        // ---------- per frame ----------

        public void Tick(float dt)
        {
            var sfx = Sfx.I; sfx.ear = focus;
            foreach (var e in s.fx) { React(e, sfx); onEvent?.Invoke(e); }
            s.fx.Clear(); ground.Refresh(); if (ground.rebuilt > 0) LightTerrain();
            for (int i = 0; i < heroes.Length; i++)
            {
                if (!s.players[i].used) continue; if (heroes[i] && heroes[i].hero != s.players[i].hero) { Destroy(heroes[i].gameObject); heroes[i] = null; } if (!heroes[i]) heroes[i] = HeroBody.Create(s.players[i].hero, s.Side(s.players[i].team), live);
                heroes[i].Pose(s.players[i], FrostRules.Frozen(s.players[i]) ? 0 : dt, s.phase == Phase.Ended && s.winner == s.players[i].team); if (heroes[i].stepped) { sfx.At("step", P(i), .35f); fx.Dust(P(i), .55f, Pale(P(i)), 1); }
            }
            foreach (var h in stages) h.Tick(dt); Things(dt); Flags(dt); Cam(dt); RingShown(); LightTick(dt); WorldTick(dt); UnderTick(dt);
        }
        // For the stages of the heroes
        /// <summary>Parent for moving things.</summary>
        public Transform Live => live; public Vector2 Focus => focus; public bool Two => s.second >= 0;
        /// <summary>1 near the middle of the picture, 0 far away. Multiply shaking with it.</summary>
        public float Close(Vector2 at) => Mathf.Clamp01(1.2f - Vector2.Distance(at, focus) / 26);
        /// <summary>Tells the reactions that follow (blood, torn ground) that an explosion came from here.</summary>
        public void Blast(Vector2 at, float r) { blastAt = at; blastR = r; blastT = Time.time; }
        Vector2 P(int i) => new Vector2(s.players[i].pos.x, s.players[i].pos.y);
        static Vector2 U(V2 v) => new Vector2(v.x, v.y);


        void Cam(float dt)
        {
            if (Look is Vector3 k) { focus = new Vector2(k.x, k.y); zoom = k.z; cam.transform.SetPositionAndRotation(new Vector3(k.x, k.y + 1.6f, -k.z), Quaternion.Euler(Mathf.Atan2(1.6f, k.z) * Mathf.Rad2Deg, 0, 0)); return; }
            if (!demo && s.duo != null && s.phase != Phase.HeroSelect) { pair.Step(s.players, s.duo, cam.aspect, dt); focus = U(pair.at); zoom = pair.half / Mathf.Tan(Fov * .5f * Mathf.Deg2Rad); Place(); return; }      // two people, one picture
            Vector2 want = focus; float z = 33; float lag = 7;
            if (demo) { float a = Time.time * .05f; want = new Vector2(56 + Mathf.Sin(a) * 26, 38 + Mathf.Sin(a * 1.7f) * 7); z = 46; lag = 1; }
            else if (s.phase == Phase.HeroSelect) { float a = 1 - Mathf.Clamp01(s.timer / Tune.HeroSelectTime); want = new Vector2(56 + Mathf.Sin(a * 6.28f) * 24, Mathf.Lerp(50, 14, a)); z = 52; lag = 2; }
            else
            {
                var p = s.players[s.me]; if (p.alive) { spectate = -1; want = U(p.pos) + new Vector2(Mathf.Cos(p.aim) * 3.4f + p.vel.x * .16f, 1.3f + Mathf.Sin(p.aim) * 2.4f + Mathf.Clamp(p.vel.y * .07f, -1.6f, 1)); }
                else if (spectate >= 0 && s.players[spectate].alive) { want = P(spectate) + Vector2.up; lag = 3; }
                if (RingCam()) return; if (ringed) { focus = want; zoom = z; }      // back on the map: at once
            }
            // On a touch screen the picture goes on past the end of the map, or he would stand there under the buttons
            zoom = Mathf.Lerp(zoom, z, 1 - Mathf.Exp(-dt * 3)); float hh = zoom * Mathf.Tan(Fov * .5f * Mathf.Deg2Rad), hw = hh * cam.aspect, thumbs = Controls.Touch && !demo && s.phase != Phase.HeroSelect ? hw * .5f : 0;
            want.x = hw * 2 > Terrain.Width - 2 ? Terrain.Width / 2 : Mathf.Clamp(want.x, hw + .4f - thumbs * .3f, Terrain.Width - hw - .4f + thumbs); want.y = Mathf.Clamp(want.y, hh + .3f, 68 - hh * .5f); focus = Vector2.Lerp(focus, want, 1 - Mathf.Exp(-dt * lag)); Place();
        }
        void Place()
        {
            float q = fx.trauma * fx.trauma, n = Time.unscaledTime * 26; var shake = new Vector3(Mathf.PerlinNoise(n, 1) - .5f, Mathf.PerlinNoise(2, n) - .5f, 0) * (q * 1.9f);
            cam.transform.position = new Vector3(focus.x, focus.y + 1.6f, -zoom) + shake; cam.transform.rotation = Quaternion.Euler(Mathf.Atan2(1.6f, zoom) * Mathf.Rad2Deg, 0, (Mathf.PerlinNoise(n, 5) - .5f) * q * 3);
        }
    }
}
