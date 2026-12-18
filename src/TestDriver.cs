using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WobbleVR
{
    /// <summary>Automatyczny test w trybie symulacji (env WVR_TEST=1, WVR_SIM=1):
    /// nowa gra → dom → złap psa → rzuć → tablet → zrzuty ekranu → wyjście.</summary>
    public class TestDriver : MonoBehaviour
    {
        string shots;
        bool started;

        void Awake()
        {
            shots = Path.Combine(BepInEx.Paths.BepInExRootPath, "shots");
            Directory.CreateDirectory(shots);
            foreach (var f in Directory.GetFiles(shots)) File.Delete(f);
        }

        void Update()
        {
            if (started) return;
            if (SceneManager.GetActiveScene().name.Contains("title") && Time.realtimeSinceStartup > 30f)
            {
                started = true;
                StartCoroutine(Run());
            }
        }

        void Log(string s) => Plugin.L.LogInfo("[TEST] " + s);

        void Shot(string name)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(shots, name + ".png"));
            Log("shot " + name);
        }

        IEnumerator Run()
        {
            var m = VRManager.I;
            Shot("01_title");
            yield return new WaitForSecondsRealtime(1f);
            // celuj w środek tabletu (ekran przed Tobą)
            yield return AimAtTablet(0.5f, 0.5f);
            Log($"title pointerOnTablet={m.PointerOnTablet} px={m.PointerScreen}");
            Shot("02_title_aim");
            m.DebugDumpUI(Path.Combine(shots, "ui_title.png"));

            // "dowolny klawisz" = A
            VRInput.Right.Primary = true; yield return null; yield return null; VRInput.Right.Primary = false;
            yield return new WaitForSecondsRealtime(3f);
            Shot("02b_after_anykey");
            m.DebugDumpUI(Path.Combine(shots, "ui_title2.png"));

            yield return ClickTablet(616f / 1280f, 1f - 355f / 720f);
            yield return new WaitForSecondsRealtime(3f);
            m.DebugDumpUI(Path.Combine(shots, "ui_filesel.png"));
            yield return ClickTablet(175f / 1280f, 1f - 290f / 720f);
            yield return new WaitForSecondsRealtime(2.5f);
            Log("keyboard visible=" + m.Keyboard.Visible);
            m.DebugDumpUI(Path.Combine(shots, "ui_new.png"));
            if (m.Keyboard.Visible)
            {
                // celuj laserem w klawiaturę i naciśnij spust
                var kb = GameObject.Find("WVR_Keyboard");
                LookAt(kb.transform.position);
                PointAt(kb.transform.position, 0.3f);
                yield return null; yield return null;
                Log("on keyboard=" + m.PointerOnKeyboard);
                VRInput.Right.TriggerBtn = true; yield return null; yield return null; VRInput.Right.TriggerBtn = false;
                m.Keyboard.Press("v"); m.Keyboard.Press("r");
                yield return null;
                var f = UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject?.GetComponent<TMPro.TMP_InputField>();
                Log("field text='" + (f != null ? f.text : "?") + "'");
                Shot("02c_keyboard");
                m.DebugDumpUI(Path.Combine(shots, "ui_new2.png"));
            }
            Log("scene after clicks: " + SceneManager.GetActiveScene().name);

            var reg = ObjectRegistration.GetRegistrationScript();
            string file = SaveLoadManager.CreateNewFileSkipTutorial("VRTEST");
            Log("created save " + file);
            reg.saveLoadManager.SetActiveFile(file);
            reg.GetGlobalComponent<SceneTransition>(GlobalObject.SCENE_TRANSITION).TransitionToScene(SaveLoadManager.homeSceneName);
            float t0 = Time.realtimeSinceStartup;
            while (!SceneManager.GetActiveScene().name.Contains("home") && Time.realtimeSinceStartup - t0 < 60) yield return null;
            yield return new WaitForSecondsRealtime(15f);
            Log($"home: rig={m.Rig?.position} scale={m.Scale} cam={m.Cam?.transform.position}");
            Shot("03_home");
            m.DebugDumpUI(Path.Combine(shots, "ui_home.png"));

            // rozejrzyj się
            for (int i = 0; i < 4; i++)
            {
                VRInput.HeadRot = Quaternion.Euler(15, i * 90, 0);
                yield return new WaitForSecondsRealtime(0.5f);
                Shot("04_look" + i);
            }
            VRInput.HeadRot = Quaternion.identity;

            var dogs = GameObject.FindGameObjectsWithTag("dog");
            Log("dogs: " + dogs.Length);
            var dog = dogs.OrderBy(d => Vector3.Distance(d.transform.position, m.Cam.transform.position)).FirstOrDefault();
            if (dog == null)
            {
                Log("no dog found; objects with rigidbody near:");
                foreach (var rb in FindObjectsOfType<Rigidbody>().Take(30)) Log("  " + VRManager.Path(rb.transform) + " tag=" + rb.transform.root.tag);
            }
            else
            {
                var lc = dog.GetComponent<LegController>();
                var body = lc != null && lc.bodyFront != null ? lc.bodyFront.transform : dog.transform;
                // podejdź do psa
                var head = m.Cam.transform.position;
                var toDog = Vector3.ProjectOnPlane(body.position - head, Vector3.up);
                m.Rig.position += toDog - toDog.normalized * 1.0f * m.Scale;
                yield return null;
                LookAt(body.position);
                yield return null;
                PointAt(body.position, 0.45f);
                yield return new WaitForSecondsRealtime(0.5f);
                Shot("05_aim_dog");
                Log($"dog at {body.position}, hand {m.HandR.position}, pointerScreen={m.PointerScreen} onTablet={m.PointerOnTablet}");
                VRInput.Right.TriggerBtn = true;
                yield return new WaitForSecondsRealtime(0.3f);
                var g = VRManager.Grabber;
                Log($"after press: carrying={g?.carryingObject} dog={g?.carryingDog}");
                // podnieś
                var startPos = VRInput.Right.Pos;
                for (float t = 0; t < 1f; t += Time.unscaledDeltaTime)
                {
                    VRInput.Right.Pos = startPos + new Vector3(0, 0.35f * t, 0);
                    yield return null;
                }
                Log($"lifted: carrying={g?.carryingObject} dogY={body.position.y:F2} hold={m.HoldDist:F2}");
                Shot("06_holding");
                // zamach do przodu i puść
                var p0 = VRInput.Right.Pos;
                for (float t = 0; t < 0.15f; t += Time.unscaledDeltaTime)
                {
                    VRInput.Right.Pos = p0 + new Vector3(0, 0.1f, 0.6f) * (t / 0.15f);
                    yield return null;
                }
                VRInput.Right.TriggerBtn = false;
                yield return null;
                var rb = body.GetComponent<Rigidbody>();
                Log($"released: vel={(rb ? rb.velocity.magnitude : -1):F1} carrying={g?.carryingObject}");
                for (int i = 0; i < 6; i++)
                {
                    yield return new WaitForSecondsRealtime(0.25f);
                    Log($"  t={i * 0.25f:F2} dog pos={body.position}");
                    if (i == 1) Shot("07_thrown");
                }
            }

            // głaskanie dłonią
            if (dog != null)
            {
                var lc2 = dog.GetComponent<LegController>();
                var body2 = lc2 != null && lc2.bodyFront != null ? lc2.bodyFront.transform : dog.transform;
                var head2 = m.Cam.transform.position;
                var to2 = Vector3.ProjectOnPlane(body2.position - head2, Vector3.up);
                m.Rig.position += to2 - to2.normalized * 0.5f * m.Scale;
                yield return null;
                LookAt(body2.position);
                var col = body2.GetComponentInChildren<Collider>();
                var top = col != null ? col.ClosestPoint(body2.position + Vector3.up * 5f) : body2.position;
                VRInput.Right.Pos = m.Rig.InverseTransformPoint(top + Vector3.up * 0.02f * m.Scale);
                VRInput.Right.Rot = Quaternion.Inverse(m.Rig.rotation) * Quaternion.LookRotation(Vector3.down, m.Rig.forward);
                yield return null; yield return null;
                VRInput.Right.GripBtn = true; yield return null; yield return null;
                var pet = ObjectRegistration.GetRegistrationScript().GetGlobalComponent<DogPettingController>(GlobalObject.DOG_PETTING_CONTROLLER, true);
                Log($"pet start: handPetting={m.HandPetting} mode={pet?.InPettingMode()}");
                yield return null; yield return null; yield return null; yield return null;
                Log($"pet +4f: mode={pet?.InPettingMode()} petMode={pet?.currentMode} target={(pet?.currentPettableDog != null ? pet.currentPettableDog.name : "null")}");
                var basePos = VRInput.Right.Pos;
                for (float t = 0; t < 2.5f; t += Time.unscaledDeltaTime)
                {
                    VRInput.Right.Pos = basePos + new Vector3(Mathf.Sin(t * 9f) * 0.06f, 0, 0);
                    yield return null;
                }
                Log($"petting: handPetting={m.HandPetting} target={(pet?.currentPettableDog != null ? pet.currentPettableDog.name : "null")} petTime={pet?.currentPetTime:F2}");
                Shot("07a_petting");
                VRInput.Right.GripBtn = false;
                yield return null; yield return null;
                Log($"pet end: handPetting={m.HandPetting} mode={pet?.InPettingMode()}");
            }

            yield return WorldButtonTest();

            // klik laserem w pauzę na HUD (tablet przed Tobą)
            m.TabletMode = 1;
            yield return new WaitForSecondsRealtime(0.3f);
            yield return AimAtTablet(1035f / 1280f, 28f / 720f);
            Log($"aim pause: onTablet={m.PointerOnTablet} px={m.PointerScreen} paused={PauseController.IsPaused()}");
            VRInput.Right.TriggerBtn = true;
            yield return new WaitForSecondsRealtime(0.15f);
            VRInput.Right.TriggerBtn = false;
            yield return new WaitForSecondsRealtime(1f);
            Log($"after click pause: paused={PauseController.IsPaused()} pausedMode={PauseController.IsInPausedMode()}");
            Shot("07b_pause_click");
            m.DebugDumpUI(Path.Combine(shots, "ui_pause.png"));
            VRInput.Right.TriggerBtn = true;
            yield return new WaitForSecondsRealtime(0.15f);
            VRInput.Right.TriggerBtn = false;
            yield return new WaitForSecondsRealtime(1f);
            Log($"after 2nd click: paused={PauseController.IsPaused()} pausedMode={PauseController.IsInPausedMode()}");
            // menu (pauza) przyciskiem Menu
            VRInput.Left.Menu = true; yield return null; yield return null; VRInput.Left.Menu = false;
            yield return new WaitForSecondsRealtime(1f);
            Log($"after menu btn: paused={PauseController.IsPaused()}");
            m.DebugDumpUI(Path.Combine(shots, "ui_menu.png"));
            VRInput.Left.Menu = true; yield return null; yield return null; VRInput.Left.Menu = false;
            yield return new WaitForSecondsRealtime(1f);
            Log($"after menu btn 2: paused={PauseController.IsPaused()}");

            // tablet przy ręce
            m.TabletMode = 0;
            VRInput.Left.Pos = new Vector3(-0.15f, 1.25f, 0.35f);
            VRInput.Left.Rot = Quaternion.identity;
            yield return null;
            yield return AimAtTablet(0.3f, 0.8f);
            Log($"hand tablet: onTablet={m.PointerOnTablet} px={m.PointerScreen}");
            Shot("08_tablet");
            m.DebugDumpUI(Path.Combine(shots, "ui_home2.png"));
            m.TabletMode = 1;
            yield return AimAtTablet(0.5f, 0.5f);
            Shot("09_float");
            yield return new WaitForSecondsRealtime(1f);
            m.SetGiant(true);
            yield return new WaitForSecondsRealtime(0.5f);
            VRInput.HeadRot = Quaternion.Euler(40, 0, 0);
            yield return new WaitForSecondsRealtime(0.5f);
            Shot("10_giant");
            // sprzątanie: zapisy testowe usuwane w trakcie sesji (wtedy Steam Cloud też je usuwa)
            var del = new System.Collections.Generic.List<string> { file };
            var extra = System.Environment.GetEnvironmentVariable("WVR_DELETE_SAVES");
            if (!string.IsNullOrEmpty(extra)) del.AddRange(extra.Split(','));
            foreach (var f in del)
            {
                try { reg.saveLoadManager.DeleteSaveFile(f); Log("deleted save " + f); }
                catch (System.Exception e) { Log("delete failed " + f + ": " + e.Message); }
            }
            Log("done");
            yield return new WaitForSecondsRealtime(2f);
            Application.Quit();
        }

        /// <summary>Przycisk na canvasie w świecie (jak Hatch/Mutate nad kokonem): laser z dłoni, klik spustem.</summary>
        IEnumerator WorldButtonTest()
        {
            var m = VRManager.I;
            int prevTab = m.TabletMode;
            m.TabletMode = 2;
            var head = m.Cam.transform;
            var fwd = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            var pos = head.position + fwd * 0.9f * m.Scale + Vector3.down * 0.15f * m.Scale;
            var go = new GameObject("WVR_TestWorldCanvas");
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            go.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(200, 100);
            rt.position = pos;
            rt.rotation = Quaternion.LookRotation(pos - head.position);
            rt.localScale = Vector3.one * 0.0015f * m.Scale;
            var bgo = new GameObject("Btn");
            bgo.transform.SetParent(go.transform, false);
            var img = bgo.AddComponent<UnityEngine.UI.Image>();
            img.rectTransform.sizeDelta = new Vector2(120, 60);
            int clicks = 0;
            bgo.AddComponent<CoreButtonUnityGUI>().onClick.AddListener(() => clicks++);
            yield return new WaitForSecondsRealtime(0.7f);
            LookAt(pos);
            PointAt(pos, 0.4f);
            yield return null; yield return null;
            Log($"world canvases={m.worldCanvases.Count} hasTest={m.worldCanvases.Contains(c)} camMask={m.Cam.cullingMask:X} layer={go.layer} graphics={UnityEngine.UI.GraphicRegistry.GetGraphicsForCanvas(c).Count} rayO={m.RayOrigin} dir={m.RayDir} toBtn={(pos - m.RayOrigin).normalized}");
            Log($"world button aim: onWorldUI={m.PointerOnWorldUI} onTablet={m.PointerOnTablet} px={m.PointerScreen}");
            VRInput.Right.TriggerBtn = true;
            yield return new WaitForSecondsRealtime(0.12f);
            VRInput.Right.TriggerBtn = false;
            yield return null; yield return null;
            Log($"world button clicks={clicks} carrying={VRManager.Grabber?.carryingObject}");
            Shot("07b_worldbutton");
            Destroy(go);
            m.TabletMode = prevTab;
        }

        IEnumerator ClickTablet(float u, float v)
        {
            yield return AimAtTablet(u, v);
            Log($"click tablet {u:F2},{v:F2} onTablet={VRManager.I.PointerOnTablet} px={VRManager.I.PointerScreen}");
            VRInput.Right.TriggerBtn = true;
            yield return new WaitForSecondsRealtime(0.12f);
            VRInput.Right.TriggerBtn = false;
            yield return null;
        }

        void LookAt(Vector3 world)
        {
            var m = VRManager.I;
            var headW = m.Rig.TransformPoint(VRInput.HeadPos);
            VRInput.HeadRot = Quaternion.Inverse(m.Rig.rotation) * Quaternion.LookRotation(world - headW, Vector3.up);
        }

        void PointAt(Vector3 world, float handDist)
        {
            var m = VRManager.I;
            var headW = m.Rig.TransformPoint(VRInput.HeadPos);
            var dir = (world - headW).normalized;
            var handW = headW + dir * handDist * m.Scale + Vector3.down * 0.15f * m.Scale;
            VRInput.Right.Pos = m.Rig.InverseTransformPoint(handW);
            VRInput.Right.Rot = Quaternion.Inverse(m.Rig.rotation) * Quaternion.LookRotation(world - handW, Vector3.up);
        }

        IEnumerator AimAtTablet(float u, float v)
        {
            var m = VRManager.I;
            yield return null;
            var tab = GameObject.Find("WVR_Tablet");
            if (tab == null) { Log("no tablet"); yield break; }
            var rt = tab.GetComponent<RectTransform>();
            var local = new Vector3((u - 0.5f) * rt.sizeDelta.x, (v - 0.5f) * rt.sizeDelta.y, 0);
            var world = tab.transform.TransformPoint(local);
            LookAt(world);
            PointAt(world, 0.4f);
            yield return null;
            yield return null;
        }
    }
}
