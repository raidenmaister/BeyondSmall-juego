// TEMPORAL: capturas para la presentacion de sprints. Se puede borrar sin riesgo.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
static class ZZ_CapturasPresentacion
{
    static readonly string CmdFile = Path.GetFullPath("Temp/capturas_cmd.txt");
    static readonly string LogFile = Path.GetFullPath("Temp/capturas_log.txt");
    static Queue<string> cola = new Queue<string>();
    static int espera = 0;
    static double siguiente = 0;

    static ZZ_CapturasPresentacion() { EditorApplication.update += Tick; }

    static void Log(string s) { File.AppendAllText(LogFile, DateTime.Now.ToString("HH:mm:ss ") + s + "\n"); }

    static void Tick()
    {
        try
        {
            if (cola.Count == 0 && File.Exists(CmdFile))
            {
                foreach (var l in File.ReadAllLines(CmdFile)) if (l.Trim().Length > 0) cola.Enqueue(l.Trim());
                File.Delete(CmdFile);
                Log("cola " + cola.Count);
            }
            if (cola.Count == 0) return;
            if (EditorApplication.timeSinceStartup < siguiente) return;
            if (espera > 0) { espera--; return; }
            var c = cola.Dequeue();
            Ejecutar(c);
        }
        catch (Exception e) { Log("ERR " + e); }
    }

    static GameObject Buscar(string nombre)
    {
        // nombre puede ser ruta "A/B/C" o nombre simple
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var sc = SceneManager.GetSceneAt(i);
            if (!sc.isLoaded) continue;
            foreach (var r in sc.GetRootGameObjects())
            {
                foreach (var t in r.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == nombre || RutaDe(t).EndsWith(nombre)) return t.gameObject;
                }
            }
        }
        return null;
    }
    static string RutaDe(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }

    static void Ejecutar(string c)
    {
        var sp = c.IndexOf(' ');
        var cmd = sp < 0 ? c : c.Substring(0, sp);
        var arg = sp < 0 ? "" : c.Substring(sp + 1);
        Log("> " + c);
        switch (cmd)
        {
            case "sel":
            {
                var go = Buscar(arg);
                if (go == null) { Log("  no encontrado"); break; }
                Selection.activeGameObject = go; EditorGUIUtility.PingObject(go);
                break;
            }
            case "selasset":
            {
                var o = AssetDatabase.LoadMainAssetAtPath(arg);
                Selection.activeObject = o; EditorGUIUtility.PingObject(o);
                Log(o ? "  ok" : "  asset no encontrado");
                break;
            }
            case "expand":
            {
                var go = Buscar(arg);
                if (go) { var hw = Type.GetType("UnityEditor.SceneHierarchyWindow,UnityEditor"); var w = EditorWindow.GetWindow(hw, false, null, false);
                    var m = hw.GetMethod("SetExpandedRecursive", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                    if (m != null) m.Invoke(w, new object[] { go.GetEntityId(), true }); }
                break;
            }
            case "frame":
            {
                var sv = SceneView.lastActiveSceneView; if (sv) { sv.FrameSelected(); sv.Repaint(); }
                break;
            }
            case "view": // view pivotx pivoty pivotz rotx roty size
            {
                var a = arg.Split(' ').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                var sv = SceneView.lastActiveSceneView;
                sv.LookAtDirect(new Vector3(a[0], a[1], a[2]), Quaternion.Euler(a[3], a[4], 0), a[5]); sv.Repaint();
                break;
            }
            case "orbit": // rotx roty size  (sobre la seleccion)
            {
                var a = arg.Split(' ').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                var sv = SceneView.lastActiveSceneView; var go = Selection.activeGameObject;
                var b = Limites(go);
                sv.LookAtDirect(b.center, Quaternion.Euler(a[0], a[1], 0), a[2] > 0 ? a[2] : b.extents.magnitude * 1.1f); sv.Repaint();
                break;
            }
            case "wait": espera = int.Parse(arg); break;
            case "sleep": siguiente = EditorApplication.timeSinceStartup + double.Parse(arg, System.Globalization.CultureInfo.InvariantCulture); break;
            case "repaint": InternalEditorUtility.RepaintAllViews(); break;
            case "focus":
            {
                var t = Type.GetType("UnityEditor." + arg + ",UnityEditor");
                if (t != null) EditorWindow.GetWindow(t, false, null, true).Focus();
                break;
            }
            case "menu": Log("  menu=" + EditorApplication.ExecuteMenuItem(arg)); break;
            case "info":
            {
                var mw = EditorGUIUtility.GetMainWindowPosition();
                Log("  main=" + mw + " play=" + EditorApplication.isPlaying + " scene=" + SceneManager.GetActiveScene().path + " dirty=" + SceneManager.GetActiveScene().isDirty);
                foreach (var w in Resources.FindObjectsOfTypeAll<EditorWindow>()) Log("  win " + w.GetType().Name + " " + w.position + " docked=" + w.docked);
                break;
            }
            case "grab": Grab(arg); break;
            case "grabwin": // grabwin Tipo archivo
            {
                var parts = arg.Split(new[] { ' ' }, 2);
                var w = Resources.FindObjectsOfTypeAll<EditorWindow>().FirstOrDefault(x => x.GetType().Name == parts[0]);
                if (w == null) { Log("  ventana no encontrada"); break; }
                GrabRect(w.position, parts[1]);
                break;
            }
            case "listchildren":
            {
                var go = Buscar(arg);
                if (go) foreach (Transform ch in go.transform) Log("  - " + ch.name + (ch.gameObject.activeSelf ? "" : " (off)") + " comps=" + string.Join(",", ch.GetComponents<Component>().Select(k => k ? k.GetType().Name : "null")));
                else Log("  no encontrado");
                break;
            }
            case "roots":
            {
                foreach (var r in SceneManager.GetActiveScene().GetRootGameObjects()) Log("  * " + r.name + (r.activeSelf ? "" : " (off)") + " pos=" + r.transform.position);
                break;
            }
            case "bounds":
            {
                var go = Buscar(arg); if (go) Log("  b=" + Limites(go)); break;
            }
            default: Log("  ?"); break;
        }
    }

    static Bounds Limites(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
    }

    static void Grab(string archivo) { GrabRect(EditorGUIUtility.GetMainWindowPosition(), archivo); }

    static void GrabRect(Rect r, string archivo)
    {
        float ppp = EditorGUIUtility.pixelsPerPoint;
        int w = Mathf.RoundToInt(r.width * ppp), h = Mathf.RoundToInt(r.height * ppp);
        var px = InternalEditorUtility.ReadScreenPixel(new Vector2(r.x * ppp, r.y * ppp), w, h);
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.SetPixels(px); tex.Apply();
        // ReadScreenPixel viene de abajo hacia arriba
        File.WriteAllBytes(archivo, tex.EncodeToPNG());
        float sum = 0; for (int i = 0; i < px.Length; i += 997) sum += px[i].r + px[i].g + px[i].b;
        Log("  grab " + w + "x" + h + " brillo=" + sum + " -> " + archivo);
        UnityEngine.Object.DestroyImmediate(tex);
    }
}
#endif
