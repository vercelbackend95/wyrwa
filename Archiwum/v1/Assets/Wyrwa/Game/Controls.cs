using UnityEngine;
using UnityEngine.InputSystem;

namespace Wyrwa
{
    /// <summary>Keyboard and mouse, gamepad, or on-screen touch sticks, all turned into the same PlayerInput.</summary>
    public static class Controls
    {
        public static bool Touch;                        // show on-screen sticks (always on phones, optional on Windows)
        public static Vector2 stickMove, stickAim; public static bool tJump, tDrill, tFoam;
        static float aim; static bool pad; static Vector2 lastMouse;

        public static PlayerInput Read(Camera cam, Vector2 hero, int facing, bool uiBlocksMouse)
        {
            var o = new PlayerInput(); var k = Keyboard.current; var m = Mouse.current; var g = Gamepad.current; float mx = 0; Btn b = 0;
            if (k != null)
            {
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) mx -= 1; if (k.dKey.isPressed || k.rightArrowKey.isPressed) mx += 1;
                if (k.spaceKey.isPressed || k.wKey.isPressed || k.upArrowKey.isPressed) b |= Btn.Jump; if (k.sKey.isPressed || k.downArrowKey.isPressed) b |= Btn.Down;
                if (k.leftShiftKey.isPressed) b |= Btn.Drill; if (k.eKey.isPressed || k.qKey.isPressed) b |= Btn.Foam; if (mx != 0) pad = false;
            }
            if (g != null)
            {
                var l = g.leftStick.ReadValue(); var r = g.rightStick.ReadValue(); if (Mathf.Abs(l.x) > .2f) { mx = l.x; pad = true; } if (l.y < -.6f) b |= Btn.Down; if (r.magnitude > .35f) { aim = Mathf.Atan2(r.y, r.x); pad = true; } else if (pad && Mathf.Abs(l.x) > .3f) aim = l.x > 0 ? 0 : Mathf.PI;
                if (g.buttonSouth.isPressed) b |= Btn.Jump; if (g.rightTrigger.isPressed || g.rightShoulder.isPressed) b |= Btn.Fire; if (g.buttonWest.isPressed || g.leftTrigger.isPressed) b |= Btn.Drill; if (g.buttonEast.isPressed || g.leftShoulder.isPressed) b |= Btn.Foam;
            }
            if (Touch)
            {
                if (Mathf.Abs(stickMove.x) > .18f) mx = Mathf.Clamp(stickMove.x * 1.3f, -1, 1); if (stickMove.y < -.75f) b |= Btn.Down;
                if (stickAim.magnitude > .25f) { aim = Mathf.Atan2(stickAim.y, stickAim.x); if (stickAim.magnitude > .6f) b |= Btn.Fire; } else if (Mathf.Abs(stickMove.x) > .3f) aim = stickMove.x > 0 ? 0 : Mathf.PI;
                if (tJump) b |= Btn.Jump; if (tDrill) b |= Btn.Drill; if (tFoam) b |= Btn.Foam;
            }
            else if (m != null && cam)
            {
                var p = m.position.ReadValue(); if ((p - lastMouse).sqrMagnitude > 4) { pad = false; lastMouse = p; }
                if (!pad) { var ray = cam.ScreenPointToRay(p); float t = -ray.origin.z / ray.direction.z; var w = ray.GetPoint(t); var d = new Vector2(w.x - hero.x, w.y - hero.y - 1f); if (d.sqrMagnitude > .01f) aim = Mathf.Atan2(d.y, d.x); }
                if (!uiBlocksMouse) { if (m.leftButton.isPressed) b |= Btn.Fire; if (m.rightButton.isPressed) b |= Btn.Drill; }
            }
            o.move = (sbyte)(Mathf.Clamp(mx, -1, 1) * 100); o.aim = aim; o.buttons = b; return o;
        }
    }
}
