using System.Runtime.InteropServices;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>The part of the screen without notch, round corners and home bar, in pixels from the bottom left. Unity does not know it in a browser, so there the page tells it (index.html, edges).</summary>
    public static class Edges
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern float WyrwaEdge(int side);
        public static Rect Safe => Rect.MinMaxRect(WyrwaEdge(0), WyrwaEdge(3), Screen.width - WyrwaEdge(2), Screen.height - WyrwaEdge(1));
#else
        public static Rect Safe => Screen.safeArea;
#endif
    }
}
