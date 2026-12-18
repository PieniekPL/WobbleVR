using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace WobbleVR
{
    [BepInPlugin("pl.wobblevr", "WobbleVR", "0.1.0")]
    public class Plugin : BaseUnityPlugin
    {
        public static Plugin I;
        public static ManualLogSource L;

        public static ConfigEntry<float> WorldScale, GiantScale, AimPitch, ThrowMultiplier, MoveSpeed, SnapTurn,
            TabletWidth, FloatScreenWidth, RenderScale, PlayerHeight;
        public static ConfigEntry<bool> LeftHanded, SmoothTurn, DisablePostFx, ConvertOverlayCanvases, VRQuality;

        /// <summary>Test hooks (env WVR_SIM=1): emulate VR rig in a flat window.</summary>
        public static bool SimEnv;

        void Awake()
        {
            I = this;
            L = Logger;
            WorldScale = Config.Bind("World", "WorldScale", 7f,
                "Ile jednostek gry na metr. Większe = Ty większy (psy mniejsze).");
            GiantScale = Config.Bind("World", "GiantScale", 14f,
                "Skala w trybie olbrzyma (lewy X) — widok z góry na całe pokoje.");
            PlayerHeight = Config.Bind("World", "PlayerHeight", 1.7f,
                "Twój wzrost oczu (m) — używany, gdy gogle podają punkt zero przy głowie zamiast przy podłodze.");
            AimPitch = Config.Bind("Controls", "AimPitch", 0f,
                "Pochylenie lasera względem kontrolera w stopniach (ujemne = w górę).");
            ThrowMultiplier = Config.Bind("Controls", "ThrowMultiplier", 1.4f, "Siła rzutu psem/przedmiotem.");
            MoveSpeed = Config.Bind("Controls", "MoveSpeed", 2.0f, "Prędkość chodzenia gałką (m/s, w skali świata).");
            SnapTurn = Config.Bind("Controls", "SnapTurnDegrees", 45f, "Kąt skokowego obrotu prawą gałką.");
            SmoothTurn = Config.Bind("Controls", "SmoothTurn", false, "Płynny obrót zamiast skokowego.");
            LeftHanded = Config.Bind("Controls", "LeftHanded", false, "Laser w lewej ręce, tablet w prawej.");
            TabletWidth = Config.Bind("UI", "TabletWidth", 0.42f, "Szerokość tabletu na ręce (m).");
            FloatScreenWidth = Config.Bind("UI", "FloatingScreenWidth", 2.2f, "Szerokość ekranu przed Tobą (m).");
            RenderScale = Config.Bind("Graphics", "RenderScale", 1.0f, "Rozdzielczość obrazu w goglach (0.7 = szybciej, 1.3 = ostrzej).");
            DisablePostFx = Config.Bind("Graphics", "DisablePostFx", true, "Wyłącz głębię ostrości i rozmycie ruchu (w VR męczą).");
            VRQuality = Config.Bind("Graphics", "VRQuality", true,
                "Lżejsze ustawienia grafiki w VR (MSAA 4x, 1 światło per-pixel, 2 kaskady cieni) — płynniej.");
            ConvertOverlayCanvases = Config.Bind("UI", "ConvertOverlayCanvases", true,
                "Przenieś nakładki ekranowe na tablet.");

            SimEnv = Environment.GetEnvironmentVariable("WVR_SIM") == "1";

            try
            {
                new Harmony("pl.wobblevr").PatchAll(typeof(Plugin).Assembly);
            }
            catch (Exception e)
            {
                L.LogError("Harmony: " + e);
            }

            var go = new GameObject("WobbleVR_Manager");
            DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;
            go.AddComponent<VRManager>();
            if (Environment.GetEnvironmentVariable("WVR_TEST") != null)
                go.AddComponent<TestDriver>();
            L.LogInfo("WobbleVR loaded, sim=" + SimEnv + " mode=" + Environment.GetEnvironmentVariable("WOBBLEVR_MODE"));
        }
    }
}
