using UnityEngine;
using UnityEngine.InputSystem;

namespace Wyrwa
{
    /// <summary>Keyboard and mouse, gamepad, or on-screen touch sticks, all turned into the same PlayerInput.</summary>
    public static class Controls
    {
        public static bool Touch;                        // show on-screen sticks (always on phones, optional on Windows)
        public static Vector2 stickMove, stickAim; public static bool tJump, tDrill, tFoam, tSkill3;         // tDrill, tFoam: skills 1 and 2
        static float aim; static bool pad; static Vector2 lastMouse;
        /// <summary>The one player holds a gamepad.</summary>
        public static bool Padded => pad;
        /// <summary>He aims with the mouse: no gamepad in use, no sticks on the screen.</summary>
        public static bool ByMouse => !Touch && !pad && Mouse.current != null;

        /// <summary>One gamepad. Without the right stick the hero aims where he runs.</summary>
        static Btn Pad(Gamepad g, ref float mx, ref float aim, bool steer)
        {
            Btn b = 0; var l = g.leftStick.ReadValue(); var r = g.rightStick.ReadValue(); if (Mathf.Abs(l.x) > .2f) mx = l.x; if (l.y < -.6f) b |= Btn.Down; if (r.magnitude > .35f) aim = Mathf.Atan2(r.y, r.x); else if (steer) { if (l.magnitude > .35f) aim = Mathf.Atan2(l.y, l.x); } else if (Mathf.Abs(l.x) > .3f) aim = l.x > 0 ? 0 : Mathf.PI;
            if (g.buttonSouth.isPressed) b |= Btn.Jump; if (g.rightTrigger.isPressed || g.rightShoulder.isPressed) b |= Btn.Fire; if (g.buttonWest.isPressed || g.leftTrigger.isPressed) b |= Btn.Drill; if (g.buttonEast.isPressed || g.leftShoulder.isPressed) b |= Btn.Foam; if (g.buttonNorth.isPressed) b |= Btn.Skill3; return b;
        }
        /// <summary>For two people at one screen: only this gamepad, nothing else. A pad that is switched off does nothing.</summary>
        public static PlayerInput ReadPad(Gamepad g, ref float aim, bool steer = false)
        {
            var o = new PlayerInput(); float mx = 0; if (g != null && g.added) o.buttons = Pad(g, ref mx, ref aim, steer); o.move = (sbyte)(Mathf.Clamp(mx, -1, 1) * 100); o.aim = aim; return o;
        }

        /// <summary>A hero whose aim steers him (Spindle as a drill) can be steered with the running stick as well.</summary>
        public static bool Steered(in PlayerState p) => p.used && p.alive && (Heroes.Rules(p.hero)?.Steers(p) ?? false);

        public static PlayerInput Read(Camera cam, Vector2 hero, int facing, bool uiBlocksMouse, bool steer = false)
        {
            var o = new PlayerInput(); var k = Keyboard.current; var m = Mouse.current; var g = Gamepad.current; float mx = 0; Btn b = 0;
            if (k != null)
            {
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) mx -= 1; if (k.dKey.isPressed || k.rightArrowKey.isPressed) mx += 1;
                if (k.spaceKey.isPressed || k.wKey.isPressed || k.upArrowKey.isPressed) b |= Btn.Jump; if (k.sKey.isPressed || k.downArrowKey.isPressed) b |= Btn.Down;
                if (k.leftShiftKey.isPressed) b |= Btn.Drill; if (k.eKey.isPressed) b |= Btn.Foam; if (k.qKey.isPressed) b |= Btn.Skill3; if (mx != 0) pad = false;
            }
            if (g != null)
            {
                if (Mathf.Abs(g.leftStick.ReadValue().x) > .2f || g.rightStick.ReadValue().magnitude > .35f) pad = true; float a = aim; b |= Pad(g, ref mx, ref a, steer); if (pad) aim = a;
            }
            if (Touch)
            {
                if (Mathf.Abs(stickMove.x) > .18f) mx = Mathf.Clamp(stickMove.x * 1.3f, -1, 1); if (stickMove.y < -.75f) b |= Btn.Down;
                if (stickAim.magnitude > .25f) { aim = Mathf.Atan2(stickAim.y, stickAim.x); if (stickAim.magnitude > .6f) b |= Btn.Fire; } else if (steer) { if (stickMove.magnitude > .3f) aim = Mathf.Atan2(stickMove.y, stickMove.x); } else if (Mathf.Abs(stickMove.x) > .3f) aim = stickMove.x > 0 ? 0 : Mathf.PI;
                if (tJump) b |= Btn.Jump; if (tDrill) b |= Btn.Drill; if (tFoam) b |= Btn.Foam; if (tSkill3) b |= Btn.Skill3;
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
