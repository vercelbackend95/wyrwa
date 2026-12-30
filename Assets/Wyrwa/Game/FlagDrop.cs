using UnityEngine;

namespace Wyrwa
{
    /// <summary>
    /// The place beside a team's own flag where it hands in the flag of the other team: a square slab with an empty socket, and over it the outline of the flag that is missing there.
    /// The slab has the colour of its owners, the outline the colour and emblem of the flag it waits for. It glows quietly, and calls while somebody is on his way with that flag.
    /// </summary>
    public sealed class FlagDrop : MonoBehaviour
    {
        int side = -1; Renderer ring, ghost; MeshFilter ghostF; Material ringM, ghostM; Vector3 foot; float t, call, open = 1, cheer;

        public static FlagDrop Create(int team, Vector3 at, Material stone, Transform parent)
        {
            var g = new GameObject("Flag drop " + team); g.transform.SetParent(parent, false); var v = g.AddComponent<FlagDrop>(); v.foot = at; v.t = team * 2.3f;
            Art.Make("DropStand", stone, g.transform, at); Art.Make("DropSocket", Art.Toon("flagpole", .02f), g.transform, at);
            v.ring = Art.Make("DropRing", null, g.transform, at, 1, false).GetComponent<Renderer>(); var o = Art.Make("DropFlag1", null, g.transform, at, 1, false); v.ghost = o.GetComponent<Renderer>(); v.ghostF = o.GetComponent<MeshFilter>(); return v;
        }
        /// <summary>A flag was handed in here.</summary>
        public void Cheer() => cheer = 1;

        /// <summary>side: 0 when it belongs to the people at this screen. coming: their team has the other flag. ready: their own flag is at home, so it would count.</summary>
        public void Pose(int s, bool coming, bool ready, float dt)
        {
            if (s != side) { side = s; ghostF.sharedMesh = Art.Mesh("DropFlag" + (1 - s)); ring.sharedMaterial = ringM = Art.Toon("dropring" + s, 0, 1, 0, Art.Team[s]); ghost.sharedMaterial = ghostM = Art.Toon("dropflag" + s, 0, 1, 0, Art.Team[1 - s]); }
            t += dt; float ease = 1 - Mathf.Exp(-dt * 6); call = Mathf.Lerp(call, coming && ready ? 1 : 0, ease); open = Mathf.Lerp(open, ready ? 1 : .3f, ease); cheer = Mathf.MoveTowards(cheer, 0, dt * 1.6f);
            float beat = .5f + .5f * Mathf.Sin(t * 6), flash = cheer * cheer; Tint(ringM, Mathf.Lerp(.8f * open, 1.2f + 1.3f * beat, call) + flash * 2.5f); Tint(ghostM, Mathf.Lerp(.42f * open, .9f + .9f * beat, call) + flash * 2.5f);
            // The outline hangs in the air a little and swells with every beat; the slab stays still
            var g = ghost.transform; g.localPosition = foot + new Vector3(0, call * .06f * beat + flash * .25f, 0); g.localScale = Vector3.one * (1 + call * .05f * beat + flash * .18f);
        }
        static void Tint(Material m, float b) => m.SetColor("_Tint", new Color(b, b, b));
    }
}
