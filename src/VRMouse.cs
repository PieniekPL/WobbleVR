using InControl;
using UnityEngine;

namespace WobbleVR
{
    /// <summary>Mysz gry sterowana laserem: pozycja = piksel pod laserem (tablet albo rzut punktu w świecie),
    /// LPM = spust, PPM = B, kółko = gałka na tablecie.</summary>
    public class VRMouseProvider : IMouseProvider
    {
        readonly bool[] last = new bool[16], now = new bool[16];
        public Vector2 Position;
        Vector2 lastPos;
        float scroll;

        public void Setup() { }
        public void Reset() { System.Array.Clear(last, 0, 16); System.Array.Clear(now, 0, 16); }

        public void Update()
        {
            VRInput.Poll();
            System.Array.Copy(now, last, 16);
            var p = VRInput.Pointer;
            var mgr = VRManager.I;
            if (mgr != null) mgr.Tick();
            bool blocked = mgr != null && mgr.SuppressGameClick;
            now[(int)Mouse.LeftButton] = (p.TriggerBtn && !blocked) || (mgr != null && mgr.HandPetPress);
            now[(int)Mouse.RightButton] = p.Secondary;
            now[(int)Mouse.MiddleButton] = false;
            lastPos = Position;
            if (mgr != null) Position = mgr.PointerScreen;
            scroll = 0f;
            if (mgr != null && mgr.PointerOnTablet && Mathf.Abs(p.Stick.y) > 0.5f)
                scroll = Mathf.Sign(p.Stick.y) * 0.25f;
        }

        public Vector2 GetPosition() => Position;
        public float GetDeltaX() => Position.x - lastPos.x;
        public float GetDeltaY() => Position.y - lastPos.y;
        public float GetDeltaScroll() => scroll;
        public bool GetButtonIsPressed(Mouse c) => now[(int)c];
        public bool GetButtonWasPressed(Mouse c) => now[(int)c] && !last[(int)c];
        public bool GetButtonWasReleased(Mouse c) => !now[(int)c] && last[(int)c];
        public bool HasMousePresent() => true;
    }

    /// <summary>Wirtualny pad InControl: menu = Start/Options (pauza), B = Action2 (zamknij okno).</summary>
    public class VRPadDevice : InputDevice
    {
        public VRPadDevice() : base("WobbleVR Controllers")
        {
            AddControl(InputControlType.Start, "Start");
            AddControl(InputControlType.Options, "Options");
            AddControl(InputControlType.Action2, "B");
        }

        public override void Update(ulong updateTick, float deltaTime)
        {
            VRInput.Poll();
            bool menu = VRInput.Left.Menu || VRInput.Right.Menu;
            UpdateWithState(InputControlType.Start, menu, updateTick, deltaTime);
            UpdateWithState(InputControlType.Options, menu, updateTick, deltaTime);
            UpdateWithState(InputControlType.Action2, VRInput.Pointer.Secondary && VRManager.I != null && VRManager.I.PointerOnTablet,
                updateTick, deltaTime);
        }
    }
}
