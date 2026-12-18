using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace WobbleVR
{
    /// <summary>Stan jednej ręki (kontrolera) w przestrzeni śledzenia (lokalnie względem rigu).</summary>
    public class HandState
    {
        public bool Tracked;
        public Vector3 Pos;
        public Quaternion Rot = Quaternion.identity;
        public float Trigger, Grip;
        public bool TriggerBtn, GripBtn, Primary, Secondary, Menu, StickClick;
        public Vector2 Stick;

        // poprzednia klatka (do "WasPressed")
        public bool pTrigger, pGrip, pPrimary, pSecondary, pMenu, pStickClick;

        public bool TriggerDown => TriggerBtn && !pTrigger;
        public bool TriggerUp => !TriggerBtn && pTrigger;
        public bool GripDown => GripBtn && !pGrip;
        public bool PrimaryDown => Primary && !pPrimary;
        public bool SecondaryDown => Secondary && !pSecondary;
        public bool MenuDown => Menu && !pMenu;
        public bool StickClickDown => StickClick && !pStickClick;

        bool sTrigger, sGrip, sPrimary, sSecondary, sMenu, sStickClick;

        /// <summary>Stan "poprzedni" = stan widziany przy poprzednim odczycie.</summary>
        public void Shift()
        {
            pTrigger = sTrigger; pGrip = sGrip; pPrimary = sPrimary; pSecondary = sSecondary; pMenu = sMenu;
            pStickClick = sStickClick;
        }

        public void Latch()
        {
            sTrigger = TriggerBtn; sGrip = GripBtn; sPrimary = Primary; sSecondary = Secondary; sMenu = Menu;
            sStickClick = StickClick;
        }
    }

    /// <summary>Odczyt kontrolerów (legacy XR InputDevices) raz na klatkę; w trybie symulacji wartości ustawia TestDriver.</summary>
    public static class VRInput
    {
        public static HandState Left = new HandState(), Right = new HandState();
        public static Vector3 HeadPos;
        public static Quaternion HeadRot = Quaternion.identity;
        static int lastFrame = -1;
        static readonly List<InputDevice> tmp = new List<InputDevice>();

        /// <summary>Gdy true, Poll() nie czyta urządzeń (wartości ustawia symulacja).</summary>
        public static bool Simulated;

        public static HandState Pointer => Plugin.LeftHanded.Value ? Left : Right;
        public static HandState Other => Plugin.LeftHanded.Value ? Right : Left;

        public static void Poll()
        {
            if (lastFrame == Time.frameCount) return;
            lastFrame = Time.frameCount;
            Left.Shift();
            Right.Shift();
            if (Simulated) { Left.Latch(); Right.Latch(); return; }
            Read(XRNode.LeftHand, Left);
            Read(XRNode.RightHand, Right);
            Left.Latch(); Right.Latch();
            var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (head.isValid)
            {
                head.TryGetFeatureValue(CommonUsages.devicePosition, out HeadPos);
                head.TryGetFeatureValue(CommonUsages.deviceRotation, out HeadRot);
            }
        }

        static void Read(XRNode node, HandState h)
        {
            var d = InputDevices.GetDeviceAtXRNode(node);
            if (!d.isValid)
            {
                h.Tracked = false;
                h.TriggerBtn = h.GripBtn = h.Primary = h.Secondary = h.Menu = h.StickClick = false;
                h.Stick = Vector2.zero;
                return;
            }
            bool tracked;
            h.Tracked = !d.TryGetFeatureValue(CommonUsages.isTracked, out tracked) || tracked;
            d.TryGetFeatureValue(CommonUsages.devicePosition, out h.Pos);
            d.TryGetFeatureValue(CommonUsages.deviceRotation, out h.Rot);
            d.TryGetFeatureValue(CommonUsages.trigger, out h.Trigger);
            d.TryGetFeatureValue(CommonUsages.grip, out h.Grip);
            bool b;
            // przyciski z histerezą na wartościach analogowych (niektóre runtime'y nie dają *Button)
            h.TriggerBtn = d.TryGetFeatureValue(CommonUsages.triggerButton, out b) && b || h.Trigger > (h.pTrigger ? 0.35f : 0.6f);
            h.GripBtn = d.TryGetFeatureValue(CommonUsages.gripButton, out b) && b || h.Grip > (h.pGrip ? 0.35f : 0.6f);
            h.Primary = d.TryGetFeatureValue(CommonUsages.primaryButton, out b) && b;
            h.Secondary = d.TryGetFeatureValue(CommonUsages.secondaryButton, out b) && b;
            h.Menu = d.TryGetFeatureValue(CommonUsages.menuButton, out b) && b;
            h.StickClick = d.TryGetFeatureValue(CommonUsages.primary2DAxisClick, out b) && b;
            d.TryGetFeatureValue(CommonUsages.primary2DAxis, out h.Stick);
        }

        public static void Haptic(HandState h, float amp, float dur)
        {
            if (Simulated) return;
            var d = InputDevices.GetDeviceAtXRNode(h == Left ? XRNode.LeftHand : XRNode.RightHand);
            if (d.isValid) d.SendHapticImpulse(0, amp, dur);
        }
    }
}
