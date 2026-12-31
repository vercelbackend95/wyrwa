using System;
using System.Collections;
using System.Globalization;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>
    /// "-selftest folder -plan views -views name,x,y,distance;name,x,y,distance": pictures of an empty map without interface or players, as backgrounds for the menus. "-arena 1" takes the castles.
    /// Tools/backdrops.sh makes the pictures in Resources/UI from them.
    /// </summary>
    public sealed partial class SelfTest
    {
        IEnumerator ViewsRun()
        {
            yield return new WaitForSeconds(1); app.PlayBots(); yield return null; app.SkipSelect(); yield return new WaitForSeconds(3.5f); var w = (Current as HostSession).world; w.Bench(0); w.crates.Clear(); yield return new WaitForSeconds(4);
            foreach (var v in (Arg("-views") ?? "wide,56,34,118").Split(';'))
            {
                var q = v.Split(','); float F(int i) => float.Parse(q[i], CultureInfo.InvariantCulture);
                MatchView.Look = new Vector3(F(1), F(2), F(3)); yield return new WaitForSeconds(1.2f); yield return Shot("x_" + q[0]);
            }
            MatchView.Look = null; Quit("views");
        }
    }
}
