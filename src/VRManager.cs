using System;
using System.Collections.Generic;
using System.Linq;
using Cinemachine;
using InControl;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR;

namespace WobbleVR
{
    public class VRManager : MonoBehaviour
    {
        public static VRManager I;

        /// <summary>Mod działa (gogle albo symulacja testowa).</summary>
        public static bool Active;
        public static bool RealVR;
        public static bool SuppressTeleport;
        public int TabletMode { get => tabletMode; set { tabletMode = value; if (value == 1) PlaceFloatingScreen(); } }

        // --- rig ---
        public Camera Cam;
        public Transform Rig, Offs, HandL, HandR;
        static float heightOffset;
        bool calibrated;
        float nextDiag;
        public float Scale = 3f;
        bool giant;
        LineRenderer laser;
        Transform laserDot;

        // --- UI / tablet ---
        public Camera UICam, OverlayCam;
        RenderTexture uiRT;
        Canvas tablet;
        RectTransform tabletRect;
        RawImage tabletImg;
        int tabletMode; // 0 = przy ręce, 1 = ekran przed Tobą, 2 = ukryty
        Vector3 floatPos;
        Quaternion floatRot;
        readonly HashSet<Canvas> converted = new HashSet<Canvas>();
        float nextScan;

        // --- wskaźnik ---
        public Vector2 PointerScreen;
        public bool PointerOnTablet, PointerOnKeyboard;
        public VRKeyboard Keyboard;
        public bool SuppressGameClick;
        public Vector3 RayOrigin, RayDir;
        bool latched, dragging;
        Vector2 pressPx;
        Vector3 lastHit;
        // przyciski na canvasach w świecie (kokon: Hatch/Mutate, wskaźniki ogródka, budowanie...)
        public bool PointerOnWorldUI;
        internal readonly List<Canvas> worldCanvases = new List<Canvas>();
        float nextWorldScan;
        bool pressWorldUI;
        Vector3 pressWorld;

        // --- trzymanie / rzut ---
        public float HoldDist = 1f;
        readonly Queue<KeyValuePair<float, Vector3>> velHist = new Queue<KeyValuePair<float, Vector3>>();
        public Vector3 HandVelocity;
        bool turnArmed = true;

        VRMouseProvider mouse;
        public bool HandPetting;
        int handPetFrame;
        public bool HandPetPress => HandPetting && Time.frameCount > handPetFrame + 2;
        Collider petCollider;
        Collider[] petDogColliders;
        bool petWasMode;
        PlayModeController pmc;
        VRPadDevice pad;
        GameObject pendingRoom;
        int setupFrame;
        bool placed;

        void Awake()
        {
            I = this;
            mouse = new VRMouseProvider();
            SceneManager.sceneLoaded += (s, m) =>
            {
                Plugin.L.LogInfo("Scene loaded: " + s.name);
                Cam = null;
            };
            Application.onBeforeRender += OnBeforeRender;
        }

        // ------------------------------------------------------------------ aktywacja
        void CheckActive()
        {
            RealVR = XRSettings.enabled && XRDevice.isPresent;
            bool want = RealVR || Plugin.SimEnv;
            if (want != Active)
            {
                Active = want;
                VRInput.Simulated = !RealVR;
                Plugin.L.LogInfo($"Active={Active} realVR={RealVR} device={XRSettings.loadedDeviceName}");
                if (Active)
                {
                    if (RealVR)
                    {
                        XRDevice.SetTrackingSpaceType(TrackingSpaceType.RoomScale);
                        QualitySettings.vSyncCount = 0;
                        Application.targetFrameRate = -1;
                        ApplyVRPerformance();
                    }
                    if (pad == null)
                    {
                        pad = new VRPadDevice();
                        InputManager.AttachDevice(pad);
                    }
                }
            }
        }

        void Update() => Tick();

        /// <summary>Ustawienia gry ("Dogs": MSAA 8x, 4 światła per-pixel, 4 kaskady cieni) są za ciężkie dla VR multi-pass + NVENC.</summary>
        void ApplyVRPerformance()
        {
            // jedna wolna klatka nie może wywołać lawiny kroków fizyki (domyślnie do 25 kroków po 24 iteracje)
            Time.maximumDeltaTime = 0.05f;
            float hz = XRDevice.refreshRate;
            if (hz >= 60f && hz <= 80f) Time.fixedDeltaTime = 1f / hz; // fizyka zgodna z odświeżaniem gogli = brak drgań psów
            if (!Plugin.VRQuality.Value) { Plugin.L.LogInfo($"Perf: refresh={hz} fixedDt={Time.fixedDeltaTime:F4} (quality untouched)"); return; }
            QualitySettings.antiAliasing = 4;
            QualitySettings.pixelLightCount = 1;
            QualitySettings.shadowCascades = 2;
            QualitySettings.shadowResolution = ShadowResolution.Medium;
            QualitySettings.shadowDistance = 120f;
            QualitySettings.softParticles = false;
            QualitySettings.realtimeReflectionProbes = false;
            Plugin.L.LogInfo($"Perf: refresh={hz} fixedDt={Time.fixedDeltaTime:F4} MSAA=4 lights=1 cascades=2");
        }

        int tickFrame = -1;

        /// <summary>Cała logika klatki — raz na klatkę; woła ją też VRMouseProvider (InControl aktualizuje się przed nami),
        /// dzięki czemu gra widzi pozycję wskaźnika i stan tabletu z tej samej klatki co spust.</summary>
        public void Tick()
        {
            if (tickFrame == Time.frameCount) return;
            tickFrame = Time.frameCount;
            CheckActive();
            if (!Active) return;
            if (RealVR && Application.targetFrameRate != -1) Application.targetFrameRate = -1;
            VRInput.Poll();
            InputManager.MouseProvider = mouse;

            if (Cam == null || Camera.main != Cam || Rig == null)
            {
                if (Camera.main == null) return;
                Setup(Camera.main);
            }

            // gra wyłącza kamerę główną z gogli na ekranie tytułowym — bez tego VR nie dostaje żadnej klatki
            if (Cam.stereoTargetEye != StereoTargetEyeMask.Both) Cam.stereoTargetEye = StereoTargetEyeMask.Both;
            if (Cam.targetTexture != null) Cam.targetTexture = null;
            if (Cam.orthographic) Cam.orthographic = false; // tryb budowania/mapy włącza widok ortogonalny
            if (tablet != null && (Cam.cullingMask & (1 << tablet.gameObject.layer)) == 0)
                Cam.cullingMask |= 1 << tablet.gameObject.layer;
            UpdateHands();
            UpdateLocomotion();
            UpdateTablet();
            UpdateHandPet();
            UpdatePointer();
            if (HandPetting) PetPointer();
            UpdateVelocity();
            HandleButtons();

            if (Time.unscaledTime > nextScan)
            {
                nextScan = Time.unscaledTime + 3f;
                ScanScene();
            }
            if (pendingRoom != null && Time.frameCount > setupFrame + 2)
            {
                TeleportToRoom(pendingRoom);
                pendingRoom = null;
            }
            if (!placed && Time.frameCount > setupFrame + 30)
            {
                placed = true;
                var pf = Cam.GetComponent<PenFocus>();
                GameObject room = null;
                try { room = pf != null ? pf.GetLastFocusedRoom() : null; } catch { }
                if (room != null) TeleportToRoom(room, true);
            }
        }

        void LateUpdate()
        {
            if (!Active || Rig == null) return;
            if (!RealVR && Cam != null)
            {
                // symulacja: głowa z VRInput (gogle same ustawiają kamerę)
                Cam.transform.localPosition = VRInput.HeadPos;
                Cam.transform.localRotation = VRInput.HeadRot;
            }
            DrawLaser();
        }

        void OnBeforeRender()
        {
            if (!Active || Rig == null || !RealVR || Cam == null) return;
            // świeży odczyt głowy i rąk tuż przed renderem
            ApplyHeadPose();
            PlaceHandsFromDevices();
            UpdateTablet();
            DrawLaser();
        }

        /// <summary>Ręce liczone względem głowy z tego samego API (ten sam układ śledzenia), potem przyłożone do kamery.
        /// Dzięki temu ręce są tam, gdzie widzisz, nawet gdy kamera i kontrolery mają inny punkt zero.</summary>
        void PlaceHandsFromDevices()
        {
            var hd = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            Vector3 hp; Quaternion hr;
            bool head = hd.isValid && hd.TryGetFeatureValue(CommonUsages.devicePosition, out hp) & hd.TryGetFeatureValue(CommonUsages.deviceRotation, out hr);
            if (!hd.isValid) { hp = Vector3.zero; hr = Quaternion.identity; }
            else { hd.TryGetFeatureValue(CommonUsages.devicePosition, out hp); hd.TryGetFeatureValue(CommonUsages.deviceRotation, out hr); }
            var camT = Cam.transform;
            var corr = camT.localRotation * Quaternion.Inverse(hr);
            Place(XRNode.LeftHand, HandL, head, hp, corr, camT.localPosition);
            Place(XRNode.RightHand, HandR, head, hp, corr, camT.localPosition);
        }

        static void Place(XRNode node, Transform t, bool head, Vector3 hp, Quaternion corr, Vector3 camLocal)
        {
            var d = InputDevices.GetDeviceAtXRNode(node);
            Vector3 p; Quaternion q;
            if (!d.isValid || !d.TryGetFeatureValue(CommonUsages.devicePosition, out p) || !d.TryGetFeatureValue(CommonUsages.deviceRotation, out q)) return;
            if (head)
            {
                t.localPosition = camLocal + corr * (p - hp);
                t.localRotation = corr * q;
            }
            else { t.localPosition = p; t.localRotation = q; }
        }

        /// <summary>Kamerę ustawiamy sami z pozy gogli (automatyczne śledzenie Unity jest wyłączone): gra (PenFocus)
        /// przesuwała transform kamery, a w legacy XR takie przesunięcie zostawało na stałe jako offset głowy
        /// — przez to po wczytaniu domu/tutorialu lądowało się kilkaset metrów nad areną.</summary>
        void ApplyHeadPose()
        {
            var d = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            Vector3 p = Vector3.zero; Quaternion q = Quaternion.identity;
            bool ok = d.isValid &&
                      (d.TryGetFeatureValue(CommonUsages.centerEyePosition, out p) || d.TryGetFeatureValue(CommonUsages.devicePosition, out p)) &
                      (d.TryGetFeatureValue(CommonUsages.centerEyeRotation, out q) || d.TryGetFeatureValue(CommonUsages.deviceRotation, out q));
            if (!ok)
            {
#pragma warning disable 618
                p = InputTracking.GetLocalPosition(XRNode.CenterEye);
                q = InputTracking.GetLocalRotation(XRNode.CenterEye);
#pragma warning restore 618
            }
            Cam.transform.localPosition = p;
            Cam.transform.localRotation = q;
            if (Cam.orthographic) Cam.orthographic = false;
        }

        void CalibrateHeight()
        {
            if (!RealVR || calibrated || Time.frameCount < setupFrame + 45) return;
            float y = Cam.transform.localPosition.y;
            if (Mathf.Abs(y) < 0.0001f && Cam.transform.localPosition.sqrMagnitude < 0.0001f) return; // jeszcze brak śledzenia
            calibrated = true;
            float want = Plugin.PlayerHeight.Value;
            heightOffset = y < 1.0f ? want - y : 0f;
            Offs.localPosition = new Vector3(0, heightOffset, 0);
            Plugin.L.LogInfo($"Height: tracked head y={y:F2} m -> offset {heightOffset:F2} m");
        }

        // ------------------------------------------------------------------ setup sceny
        void Setup(Camera cam)
        {
            Cam = cam;
            setupFrame = Time.frameCount;
            placed = false;
            converted.Clear();
            fixedCams.Clear();
            if (RealVR) XRSettings.eyeTextureResolutionScale = Plugin.RenderScale.Value;
            Scale = giant ? Plugin.GiantScale.Value : Plugin.WorldScale.Value;
            Plugin.L.LogInfo($"Setup camera '{cam.name}' in scene {SceneManager.GetActiveScene().name}");

            var start = cam.transform.position;
            var yaw = Quaternion.Euler(0, cam.transform.eulerAngles.y, 0);
            Rig = new GameObject("WobbleVR_Rig").transform;
            Rig.position = FloorBelow(start, out _) ;
            Rig.rotation = yaw;
            Rig.localScale = Vector3.one * Scale;
            bool persistent = cam.gameObject.scene.buildIndex == -1;
            if (persistent) DontDestroyOnLoad(Rig.gameObject);
            Plugin.L.LogInfo("Camera scene: " + cam.gameObject.scene.name + " persistent=" + persistent);
            Offs = new GameObject("WVR_TrackingOffset").transform;
            Offs.SetParent(Rig, false);
            Offs.localPosition = new Vector3(0, RealVR ? heightOffset : 0, 0);
            calibrated = false;
            cam.transform.SetParent(Offs, false);
            cam.transform.localPosition = new Vector3(0, 1.6f, 0);
            cam.transform.localRotation = Quaternion.identity;
            if (RealVR) XRDevice.DisableAutoXRCameraTracking(cam, true);
            cam.stereoTargetEye = StereoTargetEyeMask.Both;
            cam.nearClipPlane = 0.03f * Scale;
            if (cam.farClipPlane < 400f) cam.farClipPlane = 400f;

            var brain = cam.GetComponent<CinemachineBrain>();
            if (brain != null) brain.enabled = false;
            foreach (var tc in FindObjectsOfType<TitleCamera>()) tc.enabled = false;
            DisablePostFx();

            if (!RealVR && VRInput.HeadPos == Vector3.zero)
            {
                VRInput.HeadPos = new Vector3(0, 1.6f, 0);
                VRInput.Right.Pos = new Vector3(0.2f, 1.25f, 0.35f);
                VRInput.Left.Pos = new Vector3(-0.2f, 1.2f, 0.3f);
                VRInput.Right.Rot = VRInput.Left.Rot = Quaternion.identity;
            }

            HandL = MakeHand("WVR_HandL", new Color(0.4f, 0.7f, 1f));
            HandR = MakeHand("WVR_HandR", new Color(1f, 0.6f, 0.4f));
            MakeLaser();
            SetupUI();
            Keyboard = new GameObject("WVR_KeyboardCtl").AddComponent<VRKeyboard>();
            Keyboard.Build(WorldLayer());
            tabletMode = SceneManager.GetActiveScene().name.Contains("title") ? 1 : 0;
            if (tabletMode == 1) PlaceFloatingScreen();
            FixCameras();
            nextScan = 0f; // nakładki nowej sceny od razu na tablet
            DumpScene();
        }

        int WorldLayer()
        {
            int mask = Cam.cullingMask;
            for (int i = 0; i < 32; i++)
                if (i != 5 && (mask & (1 << i)) != 0) return i;
            return 0;
        }

        Transform MakeHand(string name, Color c)
        {
            var h = new GameObject(name).transform;
            h.SetParent(Offs, false);
            var vis = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(vis.GetComponent<Collider>());
            vis.name = "vis";
            vis.layer = WorldLayer();
            vis.transform.SetParent(h, false);
            vis.transform.localScale = new Vector3(0.035f, 0.035f, 0.09f);
            vis.transform.localPosition = new Vector3(0, 0, 0.02f);
            var mr = vis.GetComponent<MeshRenderer>();
            mr.material.color = c;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return h;
        }

        void MakeLaser()
        {
            var go = new GameObject("WVR_Laser");
            go.layer = WorldLayer();
            laser = go.AddComponent<LineRenderer>();
            laser.material = new Material(Shader.Find("Sprites/Default"));
            laser.startColor = new Color(1f, 1f, 1f, 0.7f);
            laser.endColor = new Color(1f, 1f, 1f, 0.15f);
            laser.positionCount = 2;
            laser.useWorldSpace = true;
            laser.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            laser.material.renderQueue = 4000;
            laser.sortingOrder = 32000;
            laser.numCapVertices = 2;
            var dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(dot.GetComponent<Collider>());
            dot.layer = WorldLayer();
            var dr = dot.GetComponent<MeshRenderer>();
            dr.sharedMaterial = laser.material;
            dr.sortingOrder = 32001;
            dr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            laserDot = dot.transform;
        }

        void DisablePostFx()
        {
            if (!Plugin.DisablePostFx.Value || Cam == null) return;
            foreach (var mb in Cam.GetComponents<MonoBehaviour>())
            {
                var n = mb.GetType().Name;
                if (n.Contains("DepthOfField") || n.Contains("PostProcessLayer") || n.Contains("MotionBlur"))
                    if (mb.enabled) mb.enabled = false;
            }
        }

        // ------------------------------------------------------------------ UI na tablecie
        void SetupUI()
        {
            UICam = null;
            try
            {
                UICam = ObjectRegistration.GetRegistrationScript()?.GetGlobalComponent<Camera>(GlobalObject.UI_CAMERA, true);
            }
            catch { }
            int w = Mathf.Max(640, Screen.width), h = Mathf.Max(360, Screen.height);
            if (uiRT == null || uiRT.width != w || uiRT.height != h)
            {
                if (uiRT != null) uiRT.Release();
                uiRT = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { name = "WVR_UI", useMipMap = true, autoGenerateMips = true };
                uiRT.Create();
            }
            if (UICam != null)
            {
                UICam.targetTexture = uiRT;
                UICam.stereoTargetEye = StereoTargetEyeMask.None;
                UICam.clearFlags = CameraClearFlags.SolidColor;
                UICam.backgroundColor = new Color(0, 0, 0, 0);
                Plugin.L.LogInfo($"Game UI camera: {UICam.name} size={UICam.orthographicSize} pos={UICam.transform.position} mask={UICam.cullingMask:X}");
            }
            // własna kamera dla nakładek ekranowych przeniesionych na tablet (rysuje na wierzch tej samej tekstury)
            var cgo = new GameObject("WVR_UICam");
            cgo.transform.position = new Vector3(0, -5000, 0);
            OverlayCam = cgo.AddComponent<Camera>();
            OverlayCam.orthographic = true;
            OverlayCam.orthographicSize = 5;
            OverlayCam.nearClipPlane = 0.1f;
            OverlayCam.farClipPlane = 200f;
            OverlayCam.cullingMask = 1 << 5;
            OverlayCam.depth = 50;
            OverlayCam.useOcclusionCulling = false;
            OverlayCam.allowHDR = false;
            OverlayCam.allowMSAA = false;
            OverlayCam.targetTexture = uiRT;
            OverlayCam.stereoTargetEye = StereoTargetEyeMask.None;
            OverlayCam.clearFlags = UICam != null ? CameraClearFlags.Depth : CameraClearFlags.SolidColor;
            OverlayCam.backgroundColor = new Color(0, 0, 0, 0);
            if (UICam == null) UICam = OverlayCam;


            var go = new GameObject("WVR_Tablet");
            go.layer = WorldLayer();
            tablet = go.AddComponent<Canvas>();
            tablet.renderMode = RenderMode.WorldSpace;
            tablet.sortingOrder = 30000;
            tabletRect = go.GetComponent<RectTransform>();
            tabletRect.sizeDelta = new Vector2(w, h);
            var bg = new GameObject("bg").AddComponent<Image>();
            bg.gameObject.layer = go.layer;
            bg.transform.SetParent(go.transform, false);
            bg.color = new Color(0.05f, 0.05f, 0.08f, 0.55f);
            Stretch(bg.rectTransform);
            bg.raycastTarget = false;
            tabletImg = new GameObject("ui").AddComponent<RawImage>();
            tabletImg.gameObject.layer = go.layer;
            tabletImg.transform.SetParent(go.transform, false);
            tabletImg.texture = uiRT;
            tabletImg.raycastTarget = false;
            Stretch(tabletImg.rectTransform);
        }

        static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        void PlaceFloatingScreen()
        {
            var head = Cam.transform;
            var fwd = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            if (fwd.sqrMagnitude < 0.01f) fwd = Rig.forward;
            floatPos = Rig.InverseTransformPoint(head.position + fwd * 1.4f * Scale);
            floatRot = Quaternion.Inverse(Rig.rotation) * Quaternion.LookRotation(fwd, Vector3.up);
        }

        void UpdateTablet()
        {
            if (tablet == null) return;
            bool show = tabletMode != 2;
            if (tablet.gameObject.activeSelf != show) tablet.gameObject.SetActive(show);
            if (UICam != null && UICam.enabled != show) UICam.enabled = show;
            if (OverlayCam != null && OverlayCam.enabled != show) OverlayCam.enabled = show;
            if (!show) return;
            var t = tablet.transform;
            float pxW = tabletRect.sizeDelta.x;
            if (tabletMode == 0)
            {
                var hand = Plugin.LeftHanded.Value ? HandR : HandL;
                var head = Cam.transform.position;
                var pos = hand.position + Rig.up * 0.13f * Scale + hand.forward * 0.04f * Scale;
                t.position = pos;
                t.rotation = Quaternion.LookRotation(pos - head, Rig.up);
                t.localScale = Vector3.one * (Plugin.TabletWidth.Value * Scale / pxW);
            }
            else
            {
                t.position = Rig.TransformPoint(floatPos);
                t.rotation = Rig.rotation * floatRot;
                t.localScale = Vector3.one * (Plugin.FloatScreenWidth.Value * Scale / pxW);
            }
        }

        bool RayTablet(Vector3 o, Vector3 d, out Vector2 px, out float dist)
        {
            px = default; dist = 0;
            if (tablet == null || !tablet.gameObject.activeSelf) return false;
            var t = tablet.transform;
            var plane = new Plane(-t.forward, t.position);
            if (!plane.Raycast(new Ray(o, d), out dist) || dist <= 0) return false;
            var local = t.InverseTransformPoint(o + d * dist);
            var size = tabletRect.sizeDelta;
            px = new Vector2(local.x + size.x * 0.5f, local.y + size.y * 0.5f);
            // RT ma rozmiar ekranu gry
            if (uiRT != null) px = new Vector2(px.x * Screen.width / size.x, px.y * Screen.height / size.y);
            return local.x >= -size.x * 0.5f && local.x <= size.x * 0.5f && local.y >= -size.y * 0.5f && local.y <= size.y * 0.5f;
        }

        // ------------------------------------------------------------------ ręce, ruch, wskaźnik
        void UpdateHands()
        {
            if (RealVR)
            {
                ApplyHeadPose();
                CalibrateHeight();
                PlaceHandsFromDevices();
                if (Time.unscaledTime > nextDiag)
                {
                    nextDiag = Time.unscaledTime + 10f;
                    Plugin.L.LogInfo($"Diag: camLocal={Cam.transform.localPosition} headDev={VRInput.HeadPos} rig={Rig.position} fps={1f / Mathf.Max(Time.unscaledDeltaTime, 1e-4f):F0} L={VRInput.Left.Pos}/{HandL.localPosition} R={VRInput.Right.Pos}/{HandR.localPosition} offs={heightOffset:F2}");
                }
                return;
            }
            HandL.localPosition = VRInput.Left.Pos; HandL.localRotation = VRInput.Left.Rot;
            HandR.localPosition = VRInput.Right.Pos; HandR.localRotation = VRInput.Right.Rot;
        }

        Transform PointerHand => Plugin.LeftHanded.Value ? HandL : HandR;

        void UpdateLocomotion()
        {
            float dt = Time.unscaledDeltaTime;
            var mv = VRInput.Other.Stick;
            var head = Cam.transform;
            if (mv.sqrMagnitude > 0.02f)
            {
                var f = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
                var r = Vector3.ProjectOnPlane(head.right, Vector3.up).normalized;
                float speed = Plugin.MoveSpeed.Value * Scale * (VRInput.Other.TriggerBtn ? 2.5f : 1f);
                Rig.position += (f * mv.y + r * mv.x) * speed * dt;
            }
            var st = VRInput.Pointer.Stick;
            // obrót
            if (Plugin.SmoothTurn.Value)
            {
                if (Mathf.Abs(st.x) > 0.2f) Rig.RotateAround(head.position, Vector3.up, st.x * 120f * dt);
            }
            else if (turnArmed && Mathf.Abs(st.x) > 0.7f)
            {
                Rig.RotateAround(head.position, Vector3.up, Mathf.Sign(st.x) * Plugin.SnapTurn.Value);
                turnArmed = false;
            }
            else if (Mathf.Abs(st.x) < 0.3f) turnArmed = true;

            // góra/dół (gdy nic nie trzymasz i nie celujesz w tablet)
            var grabber = Grabber;
            bool holding = grabber != null && grabber.carryingObject;
            if (!holding && !PointerOnTablet && Mathf.Abs(st.y) > 0.3f && Mathf.Abs(st.x) < 0.5f)
                Rig.position += Vector3.up * st.y * Plugin.MoveSpeed.Value * Scale * 0.7f * dt;
            if (holding && Mathf.Abs(st.y) > 0.2f)
                HoldDist = Mathf.Clamp(HoldDist * Mathf.Exp(st.y * 1.5f * dt), 0.08f * Scale, 60f * Scale);
            if (holding && VRInput.Pointer.GripBtn)
                HoldDist = Mathf.Lerp(HoldDist, 0.12f * Scale, 1f - Mathf.Exp(-6f * dt));
        }

        static ObjectGrabber cachedGrabber;
        public static ObjectGrabber Grabber
        {
            get
            {
                if (cachedGrabber == null)
                {
                    try { cachedGrabber = ObjectRegistration.GetRegistrationScript()?.GetGlobalComponent<ObjectGrabber>(GlobalObject.OBJECT_GRABBER, true); }
                    catch { }
                }
                return cachedGrabber;
            }
        }

        void UpdatePointer()
        {
            var ph = PointerHand;
            RayOrigin = ph.position;
            RayDir = ph.rotation * Quaternion.Euler(Plugin.AimPitch.Value, 0, 0) * Vector3.forward;
            var p = VRInput.Pointer;
            bool wasLatched = latched;
            if (p.TriggerDown) latched = true;
            if (!p.TriggerBtn) latched = false;
            bool hold = latched || wasLatched; // klatka puszczenia spustu też należy do kliknięcia
            PointerOnWorldUI = false;

            if (Keyboard != null) Keyboard.Tick(Cam.transform, Scale);
            float kdist = 0; string key = null;
            bool onKb = Keyboard != null && Keyboard.Hit(RayOrigin, RayDir, out kdist, out key);
            if (!hold) PointerOnKeyboard = onKb;
            SuppressGameClick = PointerOnKeyboard;
            if (PointerOnKeyboard)
            {
                PointerOnTablet = true;
                PointerScreen = new Vector2(-5000, -5000);
                if (onKb) lastHit = RayOrigin + RayDir * kdist;
                if (p.TriggerDown && onKb) Keyboard.Press(key);
                return;
            }
            bool onTab = RayTablet(RayOrigin, RayDir, out var px, out var tdist);
            if (!hold) PointerOnTablet = onTab;
            if (PointerOnTablet)
            {
                if (onTab)
                {
                    lastHit = RayOrigin + RayDir * tdist;
                    // gra klika dopiero przy puszczeniu i tylko gdy pod kursorem jest ten sam przycisk co przy wciśnięciu;
                    // ręka drga przy naciskaniu spustu, więc trzymamy punkt wciśnięcia, dopóki ruch nie wygląda na przeciąganie
                    if (p.TriggerDown) { pressPx = px; dragging = false; }
                    else if (hold && !dragging)
                    {
                        if ((px - pressPx).magnitude > Screen.height * 0.06f) dragging = true;
                        else px = pressPx;
                    }
                    PointerScreen = px;
                }
                return;
            }
            const int mask = ~((1 << 5) | (1 << 2));
            Vector3 point;
            float maxD = 300f * Scale;
            bool phys = Physics.Raycast(RayOrigin, RayDir, out var hit, maxD, mask, QueryTriggerInteraction.Ignore);
            // laser zaczyna się w dłoni, a gra pyta UI promieniem z głowy przez piksel — trafiając w podłogę za
            // przyciskiem w świecie, promień z głowy go mijał. Zatrzymujemy laser na przycisku i rzutujemy ten punkt.
            RefreshWorldCanvases();
            bool onUI = RayWorldUI(RayOrigin, RayDir, phys ? hit.distance : maxD, out float ud);
            if (onUI) point = RayOrigin + RayDir * ud;
            else if (phys) point = hit.point;
            else point = RayOrigin + RayDir * 20f * Scale;
            if (p.TriggerDown) { pressWorldUI = onUI; pressWorld = point; dragging = false; }
            else if (hold && pressWorldUI && !dragging)
            {
                // drgnięcie ręki przy spuście nie może zjechać z przycisku między wciśnięciem a puszczeniem
                float off = Vector3.Cross(RayDir, pressWorld - RayOrigin).magnitude;
                if (off > Vector3.Distance(RayOrigin, pressWorld) * 0.06f) dragging = true;
                else { point = pressWorld; onUI = true; }
            }
            if (!hold) pressWorldUI = false;
            PointerOnWorldUI = onUI;
            var grabber = Grabber;
            if (grabber != null && grabber.carryingObject) { point = RayOrigin + RayDir * HoldDist; PointerOnWorldUI = false; }
            lastHit = point;
            var sp = Cam.WorldToScreenPoint(point);
            PointerScreen = sp.z > 0 ? new Vector2(sp.x, sp.y) : new Vector2(-5000, -5000);
        }

        void RefreshWorldCanvases()
        {
            if (Time.unscaledTime < nextWorldScan) return;
            nextWorldScan = Time.unscaledTime + 0.5f;
            worldCanvases.Clear();
            foreach (var c in FindObjectsOfType<Canvas>())
            {
                if (c == tablet || c.rootCanvas == null || c.rootCanvas.renderMode != RenderMode.WorldSpace) continue;
                if (Rig != null && c.transform.IsChildOf(Rig)) continue;
                if ((Cam.cullingMask & (1 << c.gameObject.layer)) == 0) continue;
                // GraphicRaycaster liczy promień z eventCamera — musi to być kamera gogli
                if (c.isRootCanvas && c.worldCamera != null && c.worldCamera != Cam) c.worldCamera = Cam;
                worldCanvases.Add(c);
            }
        }

        /// <summary>Najbliższy klikalny element UI na canvasach w świecie trafiony promieniem.</summary>
        bool RayWorldUI(Vector3 o, Vector3 d, float maxDist, out float dist)
        {
            dist = maxDist;
            bool found = false;
            var ray = new Ray(o, d);
            for (int ci = 0; ci < worldCanvases.Count; ci++)
            {
                var c = worldCanvases[ci];
                if (c == null || !c.isActiveAndEnabled) continue;
                var gs = GraphicRegistry.GetGraphicsForCanvas(c);
                for (int i = 0; i < gs.Count; i++)
                {
                    var g = gs[i];
                    if (g == null || !g.raycastTarget || !g.isActiveAndEnabled || g.canvasRenderer.cull) continue;
                    var rt = g.rectTransform;
                    var plane = new Plane(rt.forward, rt.position);
                    if (!plane.Raycast(ray, out float t) || t <= 0f || t >= dist) continue;
                    var lp = rt.InverseTransformPoint(o + d * t);
                    if (!rt.rect.Contains(new Vector2(lp.x, lp.y))) continue;
                    if (!WorldClickable(g.gameObject)) continue;
                    dist = t; found = true;
                }
            }
            return found;
        }

        static bool WorldClickable(GameObject go)
        {
            var s = go.GetComponentInParent<Selectable>();
            if (s != null) return s.IsInteractable();
            return UnityEngine.EventSystems.ExecuteEvents.GetEventHandler<UnityEngine.EventSystems.IPointerClickHandler>(go) != null
                || UnityEngine.EventSystems.ExecuteEvents.GetEventHandler<UnityEngine.EventSystems.IPointerDownHandler>(go) != null;
        }

        // ---------------------------------------------------------------- głaskanie dłonią
        Collider TouchingDog()
        {
            var hand = PointerHand.position;
            Collider best = null; float bd = float.MaxValue;
            foreach (var c in Physics.OverlapSphere(hand, 0.12f * Scale, (int)RaycastUtil.dogGrabberMask, QueryTriggerInteraction.Ignore))
            {
                if (c.attachedRigidbody == null || !c.transform.root.CompareTag("dog")) continue;
                float d = Vector3.Distance(c.ClosestPoint(hand), hand);
                if (d < bd) { bd = d; best = c; }
            }
            return best;
        }

        void UpdateHandPet()
        {
            var p = VRInput.Pointer;
            var g = Grabber;
            bool holding = g != null && g.carryingObject;
            if (!HandPetting)
            {
                if (p.GripDown && !holding && !PointerOnTablet)
                {
                    var c = TouchingDog();
                    if (c == null) return;
                    if (pmc == null) pmc = FindObjectOfType<PlayModeController>();
                    if (pmc == null) return;
                    var pet = ObjectRegistration.GetRegistrationScript()?.GetGlobalComponent<DogPettingController>(GlobalObject.DOG_PETTING_CONTROLLER, true);
                    petWasMode = pet != null && pet.InPettingMode();
                    if (pet != null && pet.minPetMov > 1.5f) pet.minPetMov = 1.5f; // ruch ręki w VR daje mniej pikseli niż mysz
                    if (!petWasMode) pmc.EnterPettingMode();
                    petCollider = c;
                    int gm = RaycastUtil.dogGrabberMask;
                    petDogColliders = c.transform.root.GetComponentsInChildren<Collider>().Where(x => !x.isTrigger && x.attachedRigidbody != null && (gm & (1 << x.gameObject.layer)) != 0).ToArray();
                    HandPetting = true;
                    handPetFrame = Time.frameCount;
                    VRInput.Haptic(p, 0.3f, 0.05f);
                    Plugin.L.LogInfo("Hand petting start: " + c.transform.root.name);
                }
            }
            else if (!p.GripBtn || !RefreshPetCollider())
            {
                HandPetting = false;
                if (!petWasMode && pmc != null) pmc.ExitPettingMode();
                Plugin.L.LogInfo("Hand petting end");
            }
            else if (Time.frameCount % 9 == 0) VRInput.Haptic(p, 0.08f, 0.02f);
        }

        bool RefreshPetCollider()
        {
            var hand = PointerHand.position;
            Collider best = null; float bd = float.MaxValue;
            if (petDogColliders != null)
                foreach (var c in petDogColliders)
                {
                    if (c == null || !c.enabled) continue;
                    float d = Vector3.Distance(c.ClosestPoint(hand), hand);
                    if (d < bd) { bd = d; best = c; }
                }
            if (best == null || bd > 0.6f * Scale) return false;
            petCollider = best;
            return true;
        }

        void PetPointer()
        {
            var hand = PointerHand.position;
            var pt = petCollider.ClosestPoint(hand);
            var dir = pt - hand;
            if (dir.sqrMagnitude < 1e-6f) dir = petCollider.bounds.center - hand;
            RayDir = dir.normalized;
            RayOrigin = pt - RayDir * 0.1f * Scale;
            PointerOnTablet = false;
            lastHit = pt;
            var sp = Cam.WorldToScreenPoint(pt);
            PointerScreen = new Vector2(sp.x, sp.y);
        }

        /// <summary>Promień, który dostaje gra zamiast Camera.main.ScreenPointToRay(mysz).</summary>
        public Ray GameRay()
        {
            if (PointerOnTablet) return new Ray(new Vector3(0, 100000f, 0), Vector3.up);
            return new Ray(RayOrigin - RayDir * 0.25f * Scale, RayDir);
        }

        void DrawLaser()
        {
            if (laser == null) return;
            var grabber = Grabber;
            bool holding = grabber != null && grabber.carryingObject;
            laser.enabled = true;
            laser.startWidth = 0.004f * Scale;
            laser.endWidth = 0.002f * Scale;
            var o = RayOrigin; var end = lastHit;
            if (!HandPetting)
            {
                var ph = PointerHand;
                o = ph.position;
                var dir = ph.rotation * Quaternion.Euler(Plugin.AimPitch.Value, 0, 0) * Vector3.forward;
                if (holding) end = o + dir * HoldDist;
                else if (PointerOnTablet && !PointerOnKeyboard && RayTablet(o, dir, out _, out var td)) end = o + dir * td;
                // nie rysuj kropki dokładnie na płaszczyźnie tabletu
                if (PointerOnTablet && !holding) end -= dir * 0.004f * Scale;
            }
            laser.SetPosition(0, o);
            laser.SetPosition(1, end);
            laserDot.position = end;
            float d = Vector3.Distance(Cam.transform.position, end);
            laserDot.localScale = Vector3.one * Mathf.Clamp(d * 0.012f, 0.008f * Scale, 0.6f * Scale);
            var c = PointerOnTablet || PointerOnWorldUI ? new Color(0.5f, 0.9f, 1f, 0.8f) : holding ? new Color(1f, 0.8f, 0.3f, 0.8f) : new Color(1, 1, 1, 0.7f);
            laser.startColor = c;
        }

        void UpdateVelocity()
        {
            float t = Time.unscaledTime;
            velHist.Enqueue(new KeyValuePair<float, Vector3>(t, PointerHand.position));
            while (velHist.Count > 2 && t - velHist.Peek().Key > 0.08f) velHist.Dequeue();
            var o = velHist.Peek();
            float dt = t - o.Key;
            HandVelocity = dt > 0.005f ? (PointerHand.position - o.Value) / dt : Vector3.zero;
        }

        void HandleButtons()
        {
            var o = VRInput.Other;
            var p = VRInput.Pointer;
            if (o.SecondaryDown)
            {
                tabletMode = (tabletMode + 1) % 3;
                if (tabletMode == 1) PlaceFloatingScreen();
                Plugin.L.LogInfo("Tablet mode " + tabletMode);
            }
            if (o.PrimaryDown) SetGiant(!giant);
            if (o.StickClickDown && RealVR) { InputTracking.Recenter(); calibrated = false; setupFrame = Time.frameCount - 30; }
            if (p.PrimaryDown)
            {
                var pmc = FindObjectOfType<PlayModeController>();
                if (pmc != null) { pmc.SwapCommands(); Plugin.L.LogInfo("Swap pet/grab"); }
            }
        }

        public void SetGiant(bool on)
        {
            if (Rig == null) return;
            float ns = on ? Plugin.GiantScale.Value : Plugin.WorldScale.Value;
            var before = Cam.transform.position;
            Rig.localScale = Vector3.one * ns;
            var after = Cam.transform.position;
            var delta = before - after;
            delta.y = 0;
            Rig.position += delta;
            giant = on;
            Scale = ns;
            Cam.nearClipPlane = 0.03f * Scale;
            Plugin.L.LogInfo("Scale " + Scale);
        }

        // ------------------------------------------------------------------ pokoje
        public void RequestRoomTeleport(GameObject room)
        {
            if (!Active || room == null) return;
            pendingRoom = room;
        }

        /// <summary>Tryb budowania: gra pokazuje układ pokoi z przodu (płaszczyzna XY, kamera patrzy w +Z).
        /// Stajemy przed edytowanym pokojem, w odległości, z której widać go w całości.</summary>
        public void OnConstructionMode(bool on)
        {
            if (!Active || Rig == null || Cam == null) return;
            GameObject room = null;
            try { room = Cam.GetComponent<PenFocus>()?.GetLastFocusedRoom(); } catch { }
            if (!on) { if (room != null) TeleportToRoom(room, true); return; }
            var rb = room != null ? room.GetComponent<RoomBase>() : null;
            if (rb == null) return;
            try
            {
                var bb = rb.GetBBC();
                Vector3 c = bb.GetBoxCenter(), size = bb.GetBoxSize();
                float dist = size.z * 0.5f + Mathf.Max(size.x, size.y) * 0.8f + 1f * Scale;
                var headTarget = new Vector3(c.x, c.y, c.z - dist);
                Rig.rotation = Quaternion.Euler(0, -Cam.transform.localEulerAngles.y, 0);
                Rig.position += headTarget - Cam.transform.position;
                Plugin.L.LogInfo($"Construction view: room {room.name} center={c} size={size} head={headTarget}");
            }
            catch (Exception e) { Plugin.L.LogWarning("Construction view: " + e.Message); }
        }

        public void SnapBy(Vector3 delta)
        {
            if (Active && Rig != null) Rig.position += delta;
        }

        void TeleportToRoom(GameObject room, bool force = false)
        {
            if (Rig == null || room == null) return;
            Vector3 center = room.transform.position;
            var rb = room.GetComponent<RoomBase>();
            if (!force && rb != null)
            {
                try
                {
                    var bb = rb.GetBBC();
                    if (new Bounds(bb.GetBoxCenter(), bb.GetBoxSize()).Contains(Cam.transform.position))
                    {
                        Plugin.L.LogInfo("Teleport skipped, already in " + room.name);
                        return;
                    }
                }
                catch { }
            }
            try { if (rb != null && rb.GetCenterFocusTransform() != null) center = rb.GetCenterFocusTransform().position; } catch { }
            var floor = FloorBelow(center + Vector3.up * 2f, out bool found);
            var offs = Cam.transform.position - Rig.position;
            offs.y = 0;
            // stań trochę z tyłu, żeby środek pokoju był przed Tobą
            var back = -Vector3.ProjectOnPlane(Cam.transform.forward, Vector3.up).normalized * 0.3f * Scale;
            Rig.position = floor - offs + back;
            Plugin.L.LogInfo($"Teleport to room {room.name} center={center} floor={floor} found={found}");
        }

        Vector3 FloorBelow(Vector3 p, out bool found)
        {
            const int mask = ~((1 << 5) | (1 << 2));
            found = Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var hit, 60f, mask, QueryTriggerInteraction.Ignore);
            return found ? hit.point : new Vector3(p.x, p.y - 5f, p.z);
        }

        // ------------------------------------------------------------------ skan sceny
        readonly HashSet<Camera> fixedCams = new HashSet<Camera>();

        void FixCameras()
        {
            foreach (var c in Camera.allCameras)
            {
                if (c == Cam || c == UICam || c == OverlayCam || c.targetTexture != null || fixedCams.Contains(c)) continue;
                fixedCams.Add(c);
                if (c.transform.IsChildOf(Cam.transform))
                {
                    // kamera-nakładka podpięta pod główną (podpisy nad psami): ma jechać z głową, nie dostawać pozy drugi raz
                    if (RealVR) XRDevice.DisableAutoXRCameraTracking(c, true);
                    c.transform.localPosition = Vector3.zero;
                    c.transform.localRotation = Quaternion.identity;
                    c.nearClipPlane = Cam.nearClipPlane;
                    Plugin.L.LogInfo("Camera follows head: " + Path(c.transform));
                }
                else
                {
                    c.stereoTargetEye = StereoTargetEyeMask.None;
                    if (RealVR) c.enabled = false; // i tak widać je tylko na monitorze — w VR szkoda klatki
                    Plugin.L.LogInfo("Camera desktop-only (off): " + Path(c.transform));
                }
            }
        }

        void ScanScene()
        {
            DisablePostFx();
            if (Cam != null) FixCameras();
            if (UICam == null) return;
            if (UICam.targetTexture != uiRT) UICam.targetTexture = uiRT;
            if (!Plugin.ConvertOverlayCanvases.Value) return;
            if (OverlayCam != null && OverlayCam.targetTexture != uiRT) OverlayCam.targetTexture = uiRT;
            foreach (var c in FindObjectsOfType<Canvas>()) ConvertCanvas(c);
        }

        /// <summary>Przenosi nakładkę ekranową na tablet (wołane też od razu, gdy canvas się włącza).</summary>
        public void ConvertCanvas(Canvas c)
        {
            if (!Active || c == null || OverlayCam == null || !Plugin.ConvertOverlayCanvases.Value) return;
            const float plane = 10f;
            {
                if (c == tablet || !c.isRootCanvas || converted.Contains(c)) return;
                if (c.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    c.renderMode = RenderMode.ScreenSpaceCamera;
                    c.worldCamera = OverlayCam;
                    foreach (var tr in c.GetComponentsInChildren<Transform>(true)) OverlayCam.cullingMask |= 1 << tr.gameObject.layer;
                    c.planeDistance = plane;
                    c.sortingOrder += 100;
                    converted.Add(c);
                    Plugin.L.LogInfo($"Canvas overlay->camera: {Path(c.transform)} order={c.sortingOrder}");
                }
                else if (c.renderMode == RenderMode.ScreenSpaceCamera && (c.worldCamera == null || c.worldCamera == Cam))
                {
                    c.worldCamera = OverlayCam;
                    foreach (var tr in c.GetComponentsInChildren<Transform>(true)) OverlayCam.cullingMask |= 1 << tr.gameObject.layer;
                    converted.Add(c);
                    Plugin.L.LogInfo($"Canvas camera->UI cam: {Path(c.transform)}");
                }
            }
        }

        public void DebugDumpUI(string path)
        {
            if (uiRT == null) return;
            var prev = RenderTexture.active;
            RenderTexture.active = uiRT;
            var tex = new Texture2D(uiRT.width, uiRT.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, uiRT.width, uiRT.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
            foreach (var c in FindObjectsOfType<Canvas>().Where(x => x.isRootCanvas))
                Plugin.L.LogInfo($"  canvas {Path(c.transform)} mode={c.renderMode} cam={(c.worldCamera ? c.worldCamera.name : "-")} order={c.sortingOrder} plane={c.planeDistance} active={c.gameObject.activeInHierarchy} enabled={c.enabled} scale={c.transform.lossyScale} pos={c.transform.position}");
            if (OverlayCam != null) Plugin.L.LogInfo($"  overlaycam mask={OverlayCam.cullingMask:X}");
            if (UICam != null) Plugin.L.LogInfo($"  uicam enabled={UICam.enabled} active={UICam.gameObject.activeInHierarchy} rt={UICam.targetTexture?.name} pos={UICam.transform.position} near={UICam.nearClipPlane} far={UICam.farClipPlane} size={UICam.orthographicSize} mask={UICam.cullingMask:X}");
        }

        public bool IsConverted(Canvas c) => c != null && converted.Contains(c.rootCanvas);

        public static string Path(Transform t)
        {
            var s = t.name;
            while (t.parent != null) { t = t.parent; s = t.name + "/" + s; }
            return s;
        }

        void DumpScene()
        {
            try
            {
                foreach (var c in Camera.allCameras)
                    Plugin.L.LogInfo($"  cam {Path(c.transform)} depth={c.depth} ortho={c.orthographic} mask={c.cullingMask:X} clear={c.clearFlags} rt={(c.targetTexture ? c.targetTexture.name : "-")} eye={c.stereoTargetEye}");
                foreach (var c in FindObjectsOfType<Canvas>().Where(x => x.isRootCanvas))
                    Plugin.L.LogInfo($"  canvas {Path(c.transform)} mode={c.renderMode} cam={(c.worldCamera ? c.worldCamera.name : "-")} order={c.sortingOrder} plane={c.planeDistance}");
            }
            catch (Exception e) { Plugin.L.LogError(e); }
        }
    }
}
