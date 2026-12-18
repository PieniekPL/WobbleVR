using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace WobbleVR
{
    /// <summary>Promień z kontrolera zamiast promienia z kamery przez kursor (łapanie, głaskanie, klikanie pokoi...).</summary>
    [HarmonyPatch(typeof(Camera), nameof(Camera.ScreenPointToRay), typeof(Vector3))]
    static class Patch_ScreenPointToRay
    {
        static bool Prefix(Camera __instance, Vector3 pos, ref Ray __result)
        {
            var m = VRManager.I;
            if (!VRManager.Active || m == null || __instance != m.Cam) return true;
            if (((Vector2)pos - m.PointerScreen).sqrMagnitude > 60f * 60f) return true;
            __result = m.GameRay();
            return false;
        }
    }

    /// <summary>Gra blokuje łapanie, gdy pod kursorem jest UI — w VR UI jest tylko na tablecie.</summary>
    [HarmonyPatch(typeof(RaycastUtil), nameof(RaycastUtil.GlobalGUICheck))]
    static class Patch_GlobalGUICheck
    {
        static bool Prefix(ref bool __result)
        {
            var m = VRManager.I;
            if (!VRManager.Active || m == null || m.PointerOnTablet || m.PointerOnWorldUI) return true;
            __result = false;
            return false;
        }
    }

    /// <summary>Zdarzenia UI tylko gdy laser jest na tablecie.</summary>
    [HarmonyPatch(typeof(CursorController), "UpdateCursorEvents")]
    static class Patch_UpdateCursorEvents
    {
        static bool Prefix()
        {
            var m = VRManager.I;
            return !VRManager.Active || m == null || m.PointerOnTablet || m.PointerOnWorldUI;
        }
    }

    /// <summary>Laser na przycisku w świecie (kokon Hatch/Mutate itp.) → pytamy tylko canvasy w świecie;
    /// laser na tablecie → tylko canvasy ekranowe (ten sam piksel mógłby trafić w coś z drugiej warstwy).</summary>
    [HarmonyPatch(typeof(UnityEngine.UI.GraphicRaycaster), nameof(UnityEngine.UI.GraphicRaycaster.Raycast),
        typeof(UnityEngine.EventSystems.PointerEventData), typeof(List<UnityEngine.EventSystems.RaycastResult>))]
    static class Patch_GraphicRaycast
    {
        static bool Prefix(UnityEngine.UI.GraphicRaycaster __instance)
        {
            var m = VRManager.I;
            if (!VRManager.Active || m == null) return true;
            var c = __instance.GetComponent<Canvas>();
            if (c == null) return true;
            bool world = c.renderMode == RenderMode.WorldSpace;
            if (m.PointerOnWorldUI) return world;
            if (m.PointerOnTablet) return !world;
            return true;
        }
    }

    [HarmonyPatch(typeof(CursorController), nameof(CursorController.CheckCursorSwap))]
    static class Patch_CheckCursorSwap
    {
        static bool Prefix() => !VRManager.Active;
    }

    [HarmonyPatch(typeof(CursorController), nameof(CursorController.SetSystemMouseInactive))]
    static class Patch_SetSystemMouseInactive
    {
        static bool Prefix() => !VRManager.Active;
    }

    /// <summary>Trzymany obiekt podąża za laserem/ręką zamiast za ruchem myszy.</summary>
    [HarmonyPatch(typeof(ObjectGrabber), "DragObjectSmart")]
    static class Patch_DragObjectSmart
    {
        static bool Prefix(ObjectGrabber __instance)
        {
            var m = VRManager.I;
            if (!VRManager.Active || m == null) return true;
            __instance.MoveGrabbedObject(m.RayOrigin + m.RayDir * m.HoldDist);
            return false;
        }
    }

    [HarmonyPatch(typeof(ObjectGrabber), "DragInventoryObject")]
    static class Patch_DragInventoryObject
    {
        static void Postfix(ObjectGrabber __instance)
        {
            var m = VRManager.I;
            if (!VRManager.Active || m == null) return;
            if (m.HoldDist < 0.3f * m.Scale) m.HoldDist = 1.0f * m.Scale;
        }
    }

    [HarmonyPatch(typeof(ObjectGrabber), "PickupObject")]
    static class Patch_PickupObject
    {
        static void Postfix(ObjectGrabber __instance, Vector3 hitPos, bool isDog)
        {
            var m = VRManager.I;
            if (!VRManager.Active || m == null) return;
            m.HoldDist = Mathf.Max(0.08f * m.Scale, Vector3.Distance(m.RayOrigin, hitPos));
            VRInput.Haptic(VRInput.Pointer, 0.5f, 0.06f);
            Plugin.L.LogInfo($"Pickup {(isDog ? "dog" : "object")} dist={m.HoldDist:F2}");
        }
    }

    /// <summary>Rzut: po puszczeniu spustu obiekt dostaje prędkość ręki.</summary>
    [HarmonyPatch(typeof(ObjectGrabber), nameof(ObjectGrabber.DropObject))]
    static class Patch_DropObject
    {
        static void Prefix(ObjectGrabber __instance, out Transform __state)
        {
            __state = null;
            if (!VRManager.Active || !__instance.carryingObject) return;
            var b = __instance.GetConnectedBody();
            if (b != null) __state = b.transform.root;
        }

        static void Postfix(Transform __state)
        {
            var m = VRManager.I;
            if (__state == null || m == null) return;
            var v = m.HandVelocity * Plugin.ThrowMultiplier.Value;
            float threshold = 1.2f * m.Scale;
            Plugin.L.LogInfo($"Drop {__state.name} handVel={m.HandVelocity.magnitude / m.Scale:F2} m/s");
            if (v.magnitude < threshold) return;
            foreach (var rb in __state.GetComponentsInChildren<Rigidbody>())
                if (!rb.isKinematic) rb.velocity = v;
            try { __state.GetComponent<InteractableBase>()?.OnObjectThrownByPlayer(); } catch { }
            Plugin.L.LogInfo($"Throw {__state.name} v={v.magnitude:F1}");
        }
    }

    /// <summary>Skok kamery gry (wybór pokoju/nory) = teleport rigu.</summary>
    [HarmonyPatch(typeof(PenFocus), nameof(PenFocus.SetLastFocusedRoom), typeof(GameObject), typeof(bool), typeof(bool), typeof(Vector3?))]
    static class Patch_SetLastFocusedRoom
    {
        static void Postfix(GameObject room)
        {
            if (VRManager.Active && VRManager.I != null && !VRManager.SuppressTeleport) VRManager.I.RequestRoomTeleport(room);
        }
    }

    /// <summary>Wszystkie zmiany skupienia na pokoju (też wyjście z budowania/mapy, przejścia scen).</summary>
    [HarmonyPatch(typeof(PenFocus), "SetRoomFocus")]
    static class Patch_SetRoomFocus
    {
        static void Postfix(GameObject room)
        {
            if (VRManager.Active && VRManager.I != null && !VRManager.SuppressTeleport && room != null) VRManager.I.RequestRoomTeleport(room);
        }
    }

    /// <summary>Gra płynnie przesuwa kamerę do pokoju — w VR głową steruje tylko śledzenie (rig teleportujemy sami).</summary>
    [HarmonyPatch(typeof(PenFocus), "MoveTowardsTarget")]
    static class Patch_MoveTowardsTarget
    {
        static bool Prefix(PenFocus __instance)
        {
            if (!VRManager.Active) return true;
            __instance.atTarget = true;
            return false;
        }
    }

    [HarmonyPatch(typeof(PenFocus), "OnTargetReached")]
    static class Patch_OnTargetReached
    {
        static bool Prefix(PenFocus __instance)
        {
            if (!VRManager.Active) return true;
            __instance.atTarget = true;
            return false;
        }
    }

    /// <summary>"Oddalony" = kamera dalej niż 43 j. od pokoju; w skali x7 to zawsze prawda i blokowało łapanie,
    /// przedmioty z ekwipunku i przyciski trybów.</summary>
    [HarmonyPatch(typeof(PenFocus), nameof(PenFocus.IsZoomedOut))]
    static class Patch_IsZoomedOut
    {
        static void Postfix(PenFocus __instance, ref bool __result)
        {
            if (!VRManager.Active || !__result) return;
            bool cm = false;
            try { cm = __instance.constructionRef != null && __instance.constructionRef.IsInConstructionMode(); } catch { }
            if (!cm && !__instance.m_MapMode) __result = false;
        }
    }

    [HarmonyPatch(typeof(PenFocus), nameof(PenFocus.OnEnterConstructionMode))]
    static class Patch_EnterConstruction
    {
        static void Postfix() { if (VRManager.Active) VRManager.I?.OnConstructionMode(true); }
    }

    [HarmonyPatch(typeof(PenFocus), nameof(PenFocus.OnExitConstructionMode))]
    static class Patch_ExitConstruction
    {
        static void Postfix() { if (VRManager.Active) VRManager.I?.OnConstructionMode(false); }
    }

    /// <summary>Nowe okienka od razu na tablet (wcześniej do 0.5 s niewidoczne i nieklikalne).</summary>
    [HarmonyPatch(typeof(UnityEngine.UI.CanvasScaler), "OnEnable")]
    static class Patch_CanvasScalerOn
    {
        static void Postfix(UnityEngine.UI.CanvasScaler __instance)
        {
            if (VRManager.Active && VRManager.I != null) VRManager.I.ConvertCanvas(__instance.GetComponent<Canvas>());
        }
    }

    [HarmonyPatch(typeof(PenFocus), "SnapCamera")]
    static class Patch_SnapCamera
    {
        static void Postfix(Vector3 positionDelta) => VRManager.I?.SnapBy(positionDelta);
    }

    [HarmonyPatch(typeof(CopyMainCamSettings), "Update")]
    static class Patch_CopyMainCam
    {
        static bool Prefix() => !VRManager.Active;
    }

    [HarmonyPatch(typeof(TitleCamera), "LerpCamera")]
    static class Patch_TitleCamera
    {
        static bool Prefix() => !VRManager.Active;
    }

    /// <summary>Wskaźniki nad psami: rzut na tablet (kamera UI renderuje do tekstury).</summary>
    [HarmonyPatch(typeof(ScreenSpaceBillboard), nameof(ScreenSpaceBillboard.UpdateBillboard))]
    static class Patch_Billboard
    {
        static bool Prefix(ScreenSpaceBillboard __instance)
        {
            var m = VRManager.I;
            if (!VRManager.Active || m == null || m.Cam == null) return true;
            var b = __instance;
            if (b.mainTransform == null || (b.followTransform == null && !b.followPos.HasValue)) return false;
            var world = b.followTransform != null ? b.followTransform.position : b.followPos.Value;
            var vp = m.Cam.WorldToViewportPoint(world + b.worldspaceOffset);
            var px = new Vector3(vp.x * Screen.width, vp.y * Screen.height, 0) + b.screenSpaceOffset;
            var canvas = b.mainTransform.GetComponentInParent<Canvas>();
            if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceCamera && canvas.worldCamera != null)
                b.mainTransform.position = canvas.worldCamera.ScreenToWorldPoint(new Vector3(px.x, px.y, canvas.planeDistance));
            else
                b.mainTransform.position = px;
            float dist = Vector3.Distance(m.Cam.transform.position, world) / m.Scale * 3f;
            bool vis = vp.z > 0 && dist <= b.maxCameraDistance;
            if (b.mainTransform.gameObject.activeSelf != vis) b.mainTransform.gameObject.SetActive(vis);
            return false;
        }
    }
}

namespace WobbleVR
{
    /// <summary>Ekran tytułowy czeka na "dowolny klawisz" z klawiatury — w VR: A/B/X/Y.</summary>
    [HarmonyLib.HarmonyPatch(typeof(TitleScreen), "HandleInput")]
    static class Patch_TitleAnyKey
    {
        static void Postfix(TitleScreen __instance)
        {
            if (!VRManager.Active || !__instance.gameObject.activeSelf) return;
            var l = VRInput.Left; var r = VRInput.Right;
            if (!(l.PrimaryDown || l.SecondaryDown || r.PrimaryDown || r.SecondaryDown)) return;
            ObjectRegistration.GetRegistrationScript().GetGlobalComponent<GUIManagerTitleScreen>(GlobalObject.GUI).ShowFileSelectGUI();
            __instance.gameObject.SetActive(false);
            Plugin.L.LogInfo("Title: any key (VR)");
        }
    }
}

namespace WobbleVR
{
    /// <summary>Tryb pasywny chowa kursor (i blokuje łapanie) po bezczynności myszy — w VR zawsze aktywny.</summary>
    [HarmonyLib.HarmonyPatch(typeof(CursorController), nameof(CursorController.IsPassiveModeCursorEnabled))]
    static class Patch_PassiveCursor
    {
        static bool Prefix(ref bool __result)
        {
            if (!VRManager.Active) return true;
            __result = true;
            return false;
        }
    }

    [HarmonyLib.HarmonyPatch(typeof(CursorController), "CheckCursorHide")]
    static class Patch_CheckCursorHide
    {
        static bool Prefix() => !VRManager.Active;
    }
}
