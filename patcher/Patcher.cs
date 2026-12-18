using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BepInEx.Logging;
using Mono.Cecil;

namespace WobbleVR
{
    /// <summary>
    /// Preloader BepInEx: działa zanim Unity przeczyta ustawienia VR. Po aktualizacji / "sprawdź spójność" w Steam
    /// gra wraca do oryginalnego globalgamemanagers (bez VR) — tu dopisujemy OpenVR i przywracamy openvr_api.dll.
    /// </summary>
    public static class Patcher
    {
        public static IEnumerable<string> TargetDLLs { get; } = new string[0];
        public static void Patch(AssemblyDefinition _) { }

        static readonly ManualLogSource Log = Logger.CreateLogSource("WobbleVR.Patcher");

        public static void Initialize()
        {
            try
            {
                string data = FindDataDir();
                if (data == null) { Log.LogError("Nie znaleziono folderu *_Data gry"); return; }
                EnsureOpenVRDll(data);
                PatchGlobalGameManagers(Path.Combine(data, "globalgamemanagers"), Log);
            }
            catch (Exception e) { Log.LogError("Patcher: " + e); }
        }

        static string FindDataDir()
        {
            string exe = BepInEx.Paths.ExecutablePath;
            string dir = Path.GetDirectoryName(exe);
            string d = Path.Combine(dir, Path.GetFileNameWithoutExtension(exe) + "_Data");
            if (Directory.Exists(d)) return d;
            foreach (var x in Directory.GetDirectories(dir, "*_Data")) return x;
            return null;
        }

        static void EnsureOpenVRDll(string data)
        {
            string dst = Path.Combine(Path.Combine(data, "Plugins"), "x86_64");
            string target = Path.Combine(dst, "openvr_api.dll");
            string src = Path.Combine(Path.GetDirectoryName(typeof(Patcher).Assembly.Location), "openvr_api.dll");
            if (!File.Exists(src)) { if (!File.Exists(target)) Log.LogWarning("Brak openvr_api.dll obok patchera"); return; }
            if (File.Exists(target) && new FileInfo(target).Length == new FileInfo(src).Length) return;
            Directory.CreateDirectory(dst);
            File.Copy(src, target, true);
            Log.LogInfo("Skopiowano openvr_api.dll do " + dst);
        }

        // ------------------------------------------------------------------ globalgamemanagers
        const int BuildSettingsClassID = 141;

        /// <summary>Dopisuje OpenVR do BuildSettings.enabledVRDevices. Zwraca true, gdy plik został zmieniony.</summary>
        public static bool PatchGlobalGameManagers(string path, ManualLogSource log)
        {
            byte[] f = File.ReadAllBytes(path);
            uint metaSize = BE32(f, 0), fileSize = BE32(f, 4), version = BE32(f, 8), dataOffset = BE32(f, 12);
            if (version < 17 || version > 21 || f[16] != 0 || fileSize != f.Length)
            { log.LogWarning($"globalgamemanagers: nieobsługiwany format (v{version}), pomijam"); return false; }

            int p = 20;
            while (f[p] != 0) p++;
            p++;                         // unityVersion
            p += 4;                      // targetPlatform
            bool typeTree = f[p++] != 0;
            if (typeTree) { log.LogWarning("globalgamemanagers ma drzewa typów — nieobsługiwane, pomijam"); return false; }
            int typeCount = LE32(f, p); p += 4;
            var classIds = new int[typeCount];
            for (int i = 0; i < typeCount; i++)
            {
                int cls = LE32(f, p); p += 4;
                p += 1 + 2;              // isStripped, scriptTypeIndex
                if (cls == 114) p += 16; // scriptID
                p += 16;                 // oldTypeHash
                classIds[i] = cls;
            }
            int objCount = LE32(f, p); p += 4;
            var starts = new int[objCount]; var sizes = new int[objCount]; var startPos = new int[objCount];
            int bs = -1;
            for (int i = 0; i < objCount; i++)
            {
                p = (p + 3) & ~3;
                p += 8;                  // pathID
                startPos[i] = p;
                starts[i] = LE32(f, p); sizes[i] = LE32(f, p + 4);
                int typeIdx = LE32(f, p + 8);
                p += 12;
                if (typeIdx >= 0 && typeIdx < typeCount && classIds[typeIdx] == BuildSettingsClassID) bs = i;
            }
            if (p > 20 + metaSize || bs < 0) { log.LogWarning("globalgamemanagers: nie znaleziono BuildSettings, pomijam"); return false; }

            int o = (int)dataOffset + starts[bs], end = o + sizes[bs];
            int q = o;
            SkipStringArray(f, ref q, end, true);   // scenes
            SkipStringArray(f, ref q, end, false);  // preloadedPlugins
            int vrStart = q;
            var devices = ReadStringArray(f, ref q, end);
            int vrEnd = q;
            if (devices.Contains("OpenVR")) { log.LogInfo("globalgamemanagers: OpenVR już włączony"); return false; }

            var ms = new MemoryStream();
            var want = new List<string> { "None", "OpenVR" };
            foreach (var d in devices) if (!want.Contains(d)) want.Add(d);
            WriteStringArray(ms, want);
            byte[] arr = ms.ToArray();
            int delta = arr.Length - (vrEnd - vrStart);
            int newObjSize = sizes[bs] + delta;
            // obiekty w pliku leżą na granicy 8 bajtów — przesuwamy następne o wielokrotność 8
            int shift = (delta + 7) & ~7;

            var outp = new MemoryStream(f.Length + shift);
            outp.Write(f, 0, vrStart);
            outp.Write(arr, 0, arr.Length);
            outp.Write(f, vrEnd, end - vrEnd);
            outp.Write(new byte[shift - delta], 0, shift - delta);
            outp.Write(f, end, f.Length - end);
            byte[] n = outp.ToArray();

            WriteBE32(n, 4, (uint)n.Length);
            WriteLE32(n, startPos[bs] + 4, newObjSize);
            for (int i = 0; i < objCount; i++)
                if (i != bs && starts[i] > starts[bs]) WriteLE32(n, startPos[i], starts[i] + shift);

            string bak = path + ".wobblevr-orig";
            File.Copy(path, bak, true);
            string tmp = path + ".wobblevr-tmp";
            File.WriteAllBytes(tmp, n);
            File.Copy(tmp, path, true);
            File.Delete(tmp);
            log.LogMessage($"globalgamemanagers: włączono OpenVR (urządzenia VR: {string.Join(", ", want.ToArray())}); kopia: {Path.GetFileName(bak)}");
            return true;
        }

        static void SkipStringArray(byte[] f, ref int p, int end, bool sanity)
        {
            var a = ReadStringArray(f, ref p, end);
            if (sanity && a.Count > 0 && !a[0].EndsWith(".unity")) throw new InvalidDataException("BuildSettings: nieoczekiwany układ (sceny)");
        }

        static List<string> ReadStringArray(byte[] f, ref int p, int end)
        {
            int n = LE32(f, p); p += 4;
            if (n < 0 || n > 10000) throw new InvalidDataException("BuildSettings: zła długość tablicy");
            var r = new List<string>(n);
            for (int i = 0; i < n; i++)
            {
                int len = LE32(f, p); p += 4;
                if (len < 0 || p + len > end) throw new InvalidDataException("BuildSettings: zły napis");
                r.Add(Encoding.UTF8.GetString(f, p, len));
                p = (p + len + 3) & ~3;
            }
            return r;
        }

        static void WriteStringArray(Stream s, List<string> a)
        {
            var w = new BinaryWriter(s);
            w.Write(a.Count);
            foreach (var x in a)
            {
                var b = Encoding.UTF8.GetBytes(x);
                w.Write(b.Length); w.Write(b);
                for (int k = b.Length; (k & 3) != 0; k++) w.Write((byte)0);
            }
            w.Flush();
        }

        static uint BE32(byte[] b, int i) => (uint)(b[i] << 24 | b[i + 1] << 16 | b[i + 2] << 8 | b[i + 3]);
        static int LE32(byte[] b, int i) => b[i] | b[i + 1] << 8 | b[i + 2] << 16 | b[i + 3] << 24;
        static void WriteBE32(byte[] b, int i, uint v) { b[i] = (byte)(v >> 24); b[i + 1] = (byte)(v >> 16); b[i + 2] = (byte)(v >> 8); b[i + 3] = (byte)v; }
        static void WriteLE32(byte[] b, int i, int v) { b[i] = (byte)v; b[i + 1] = (byte)(v >> 8); b[i + 2] = (byte)(v >> 16); b[i + 3] = (byte)(v >> 24); }
    }
}
