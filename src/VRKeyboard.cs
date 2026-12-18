using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WobbleVR
{
    /// <summary>Klawiatura w VR: pojawia się, gdy w grze aktywne jest pole tekstowe (imię, nazwa psa...).</summary>
    public class VRKeyboard : MonoBehaviour
    {
        static readonly string[] Rows = { "1234567890", "qwertyuiop", "asdfghjkl'", "zxcvbnm,.-" };
        const float Cell = 100f, Gap = 8f;
        const int Cols = 10;
        public bool Visible => canvas != null && canvas.gameObject.activeSelf;

        Canvas canvas;
        RectTransform rect;
        readonly List<KeyValuePair<Rect, string>> keys = new List<KeyValuePair<Rect, string>>();
        readonly Dictionary<string, Image> images = new Dictionary<string, Image>();
        readonly List<Text> letterTexts = new List<Text>();
        bool shift;
        TMP_InputField target;
        InputField targetLegacy;
        string hovered;
        float hideAfter;

        public void Build(int layer)
        {
            var go = new GameObject("WVR_Keyboard");
            go.layer = layer;
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 30001;
            rect = go.GetComponent<RectTransform>();
            float w = Cols * (Cell + Gap) + Gap, h = 5 * (Cell + Gap) + Gap;
            rect.sizeDelta = new Vector2(w, h);
            var font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            Add(go.transform, layer, new Rect(0, 0, w, h), null, new Color(0.08f, 0.08f, 0.12f, 0.85f), font);
            for (int r = 0; r < Rows.Length; r++)
                for (int c = 0; c < Rows[r].Length; c++)
                    Add(go.transform, layer, KeyRect(r, c, 1), Rows[r][c].ToString(), null, font);
            Add(go.transform, layer, KeyRect(4, 0, 2), "SHIFT", null, font);
            Add(go.transform, layer, KeyRect(4, 2, 4), " ", null, font);
            Add(go.transform, layer, KeyRect(4, 6, 2), "BACK", null, font);
            Add(go.transform, layer, KeyRect(4, 8, 2), "OK", null, font);
            go.SetActive(false);
        }

        static Rect KeyRect(int row, int col, int span)
        {
            float w = Cols * (Cell + Gap) + Gap, h = 5 * (Cell + Gap) + Gap;
            float x = Gap + col * (Cell + Gap) - w / 2;
            float y = h / 2 - Gap - (row + 1) * (Cell + Gap) + Gap;
            return new Rect(x, y, span * Cell + (span - 1) * Gap, Cell);
        }

        void Add(Transform parent, int layer, Rect r, string key, Color? bg, Font font)
        {
            var img = new GameObject(key ?? "bg").AddComponent<Image>();
            img.gameObject.layer = layer;
            img.transform.SetParent(parent, false);
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0, 0);
            if (key == null) { rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = Vector2.zero; }
            else rt.anchoredPosition = new Vector2(r.x, r.y);
            rt.sizeDelta = new Vector2(r.width, r.height);
            img.color = bg ?? new Color(0.3f, 0.45f, 0.9f, 1f);
            if (key == null) return;
            keys.Add(new KeyValuePair<Rect, string>(r, key));
            images[key] = img;
            var t = new GameObject("t").AddComponent<Text>();
            t.gameObject.layer = layer;
            t.transform.SetParent(img.transform, false);
            t.font = font;
            t.fontSize = key.Length > 1 ? 34 : 52;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = Color.white;
            t.raycastTarget = false;
            t.text = key == " " ? "space" : key;
            var trt = t.rectTransform;
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = trt.offsetMax = Vector2.zero;
            if (key.Length == 1 && char.IsLetter(key[0])) letterTexts.Add(t);
        }

        /// <summary>Wywoływane co klatkę: szuka pola tekstowego w grze i pokazuje/ukrywa klawiaturę.</summary>
        public void Tick(Transform head, float scale)
        {
            if (canvas == null) return;
            var es = EventSystem.current;
            var sel = es != null ? es.currentSelectedGameObject : null;
            if (sel != null)
            {
                var f = sel.GetComponent<TMP_InputField>();
                var lf = sel.GetComponent<InputField>();
                if (f != null && f.interactable) { target = f; targetLegacy = null; hideAfter = 0; }
                else if (lf != null && lf.interactable) { targetLegacy = lf; target = null; hideAfter = 0; }
            }
            bool alive = (target != null && target.isActiveAndEnabled) || (targetLegacy != null && targetLegacy.isActiveAndEnabled);
            if (!alive) { target = null; targetLegacy = null; }
            bool show = alive && (hideAfter == 0 || Time.unscaledTime < hideAfter);
            if (show && !Visible)
            {
                // przed Tobą, nieco poniżej oczu
                var fwd = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
                if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                var pos = head.position + fwd * 0.55f * scale + Vector3.down * 0.35f * scale;
                transform.position = pos;
                canvas.transform.position = pos;
                canvas.transform.rotation = Quaternion.LookRotation(pos - head.position, Vector3.up);
                canvas.transform.localScale = Vector3.one * (0.6f * scale / rect.sizeDelta.x);
                Plugin.L.LogInfo("Keyboard shown for " + (target != null ? target.name : targetLegacy?.name));
            }
            if (Visible != show) canvas.gameObject.SetActive(show);
            foreach (var kv in images)
                kv.Value.color = kv.Key == hovered ? new Color(0.55f, 0.75f, 1f, 1f)
                    : kv.Key == "SHIFT" && shift ? new Color(0.9f, 0.6f, 0.2f, 1f) : new Color(0.3f, 0.45f, 0.9f, 1f);
            hovered = null;
        }

        public bool Hit(Vector3 o, Vector3 d, out float dist, out string key)
        {
            key = null; dist = 0;
            if (!Visible) return false;
            var t = canvas.transform;
            var plane = new Plane(-t.forward, t.position);
            if (!plane.Raycast(new Ray(o, d), out dist) || dist <= 0) return false;
            var local = (Vector2)t.InverseTransformPoint(o + d * dist);
            var size = rect.sizeDelta;
            if (Mathf.Abs(local.x) > size.x / 2 || Mathf.Abs(local.y) > size.y / 2) return false;
            foreach (var kv in keys)
                if (kv.Key.Contains(local)) { key = kv.Value; break; }
            hovered = key;
            return true;
        }

        public void Press(string key)
        {
            if (key == null) return;
            VRInput.Haptic(VRInput.Pointer, 0.2f, 0.02f);
            string text = target != null ? target.text : targetLegacy != null ? targetLegacy.text : null;
            if (text == null) return;
            switch (key)
            {
                case "SHIFT":
                    shift = !shift;
                    foreach (var t in letterTexts) t.text = shift ? t.text.ToUpper() : t.text.ToLower();
                    return;
                case "BACK":
                    if (text.Length > 0) SetText(text.Substring(0, text.Length - 1));
                    return;
                case "OK":
                    if (target != null) { target.onEndEdit?.Invoke(target.text); target.onSubmit?.Invoke(target.text); }
                    if (targetLegacy != null) targetLegacy.onEndEdit?.Invoke(targetLegacy.text);
                    EventSystem.current?.SetSelectedGameObject(null);
                    hideAfter = Time.unscaledTime; // ukryj
                    return;
            }
            string c = shift ? key.ToUpper() : key;
            int limit = target != null ? target.characterLimit : targetLegacy.characterLimit;
            if (limit > 0 && text.Length >= limit) return;
            SetText(text + c);
            if (shift) Press("SHIFT"); // jednorazowy shift
        }

        void SetText(string s)
        {
            if (target != null) { target.text = s; target.caretPosition = s.Length; }
            if (targetLegacy != null) { targetLegacy.text = s; targetLegacy.caretPosition = s.Length; }
        }
    }
}
