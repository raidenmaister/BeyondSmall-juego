using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Arreglos del piso (Herramientas > Arreglos > Piso sin huecos):
///  - El suelo del jardin empezaba 0,75 u despues de donde acaba el piso del salon: en la puerta se veia el
///    vacio (una franja con el cielo de abajo) y el jugador podia caerse por ella. Se anaden al suelo exterior
///    los cuadros que faltaban bajo el borde del edificio.
///  - Un umbral de madera en la puerta tapa el escalon entre el piso del salon y la tierra.
/// Se puede repetir sin miedo: no duplica nada.
/// </summary>
public static class ArreglosPiso
{
    const string RutaSuelo = "Assets/Exterior/Generado/SueloExterior.asset";
    const string RutaUmbral = "Assets/Exterior/Generado/UmbralPuerta.asset";
    const float Paso = 4f;

    [MenuItem("Herramientas/Arreglos/Piso sin huecos")]
    public static void Arreglar()
    {
        int n = CerrarSuelo();
        CrearUmbral();
        var esc = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(esc);
        EditorSceneManager.SaveScene(esc);
        AssetDatabase.SaveAssets();
        Debug.Log("[Piso] Cuadros de suelo anadidos: " + n + ". Umbral de la puerta colocado.");
    }

    /// <summary>Anade al suelo exterior los cuadros que faltan bajo el borde del edificio. Devuelve cuantos.</summary>
    public static int CerrarSuelo()
    {
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(RutaSuelo);
        if (m == null) { Debug.LogError("[Piso] No existe " + RutaSuelo); return 0; }
        var v = m.vertices; var tris = new List<int>(m.triangles);
        var indice = new Dictionary<long, int>();
        for (int i = 0; i < v.Length; i++) indice[Clave(v[i].x, v[i].z)] = i;
        var hechos = new HashSet<long>();
        for (int i = 0; i < tris.Count; i += 3) hechos.Add(ClaveTri(tris[i], tris[i + 1], tris[i + 2], v.Length));
        int nuevos = 0;
        for (int i = 0; i < v.Length; i++)
        {
            float x = v[i].x, z = v[i].z;
            int b, d, e;
            if (!indice.TryGetValue(Clave(x + Paso, z), out b) || !indice.TryGetValue(Clave(x, z + Paso), out d) || !indice.TryGetValue(Clave(x + Paso, z + Paso), out e)) continue;
            var ce = new Vector3(x + Paso * 0.5f, 0f, z + Paso * 0.5f);
            // solo la franja del borde del edificio (misma regla que ExteriorBuilder.CrearSuelo)
            if (!ZonaJuego.EnEdificio(ce, 0.5f) || ZonaJuego.EnEdificio(ce, -Paso * 1.5f)) continue;
            if (hechos.Contains(ClaveTri(i, d, b, v.Length))) continue;
            tris.AddRange(new[] { i, d, b, b, d, e });
            nuevos++;
        }
        if (nuevos == 0) return 0;
        m.SetTriangles(tris, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        EditorUtility.SetDirty(m);
        var go = GameObject.Find("EXTERIOR/Suelo");
        if (go != null)
        {
            var mc = go.GetComponent<MeshCollider>();
            if (mc != null) { mc.sharedMesh = null; mc.sharedMesh = m; EditorUtility.SetDirty(mc); }   // rehace la colision
        }
        return nuevos;
    }

    static long Clave(float x, float z) { return ((long)Mathf.RoundToInt(x) + 100000L) * 1000000L + (Mathf.RoundToInt(z) + 100000L); }
    static long ClaveTri(int a, int b, int c, int n)
    {
        int lo = Mathf.Min(a, Mathf.Min(b, c)), hi = Mathf.Max(a, Mathf.Max(b, c)), mid = a + b + c - lo - hi;
        return ((long)lo * n + mid) * n + hi;
    }

    /// <summary>Umbral de madera en la puerta del salon (lado este): rampa del piso del salon a la tierra, con colision.</summary>
    public static void CrearUmbral()
    {
        var padre = GameObject.Find("EXTERIOR");
        if (padre == null) { Debug.LogError("[Piso] No existe EXTERIOR"); return; }
        var viejo = padre.transform.Find("UmbralPuerta");
        if (viejo != null) Object.DestroyImmediate(viejo.gameObject);

        // seccion (x, y): un liston plano a ras del piso y una rampa corta hasta la tierra
        float piso = ZonaJuego.alturaPiso + 0.004f;            // 4 mm por encima del piso: sin parpadeo
        var sec = new[]
        {
            new Vector2(78.85f, -0.45f), new Vector2(78.85f, piso), new Vector2(79.55f, piso),
            new Vector2(80.75f, -0.16f), new Vector2(80.75f, -0.45f),
        };
        float z0 = 57.4f, z1 = 74.3f;
        var vs = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        // caras a lo largo (cada tramo con sus propios vertices: aristas marcadas)
        for (int i = 0; i < sec.Length - 1; i++)
        {
            Vector2 a = sec[i], b = sec[i + 1]; int s = vs.Count; float l = (b - a).magnitude;
            vs.Add(new Vector3(a.x, a.y, z0)); vs.Add(new Vector3(b.x, b.y, z0)); vs.Add(new Vector3(b.x, b.y, z1)); vs.Add(new Vector3(a.x, a.y, z1));
            float u0 = i * 0.37f;
            uv.Add(new Vector2(u0, 0f)); uv.Add(new Vector2(u0 + l * 0.5f, 0f)); uv.Add(new Vector2(u0 + l * 0.5f, (z1 - z0) * 0.25f)); uv.Add(new Vector2(u0, (z1 - z0) * 0.25f));
            t.AddRange(new[] { s, s + 3, s + 2, s, s + 2, s + 1 });
        }
        // tapas de los extremos
        foreach (bool fin in new[] { false, true })
        {
            int s = vs.Count; float z = fin ? z1 : z0;
            foreach (var p in sec) { vs.Add(new Vector3(p.x, p.y, z)); uv.Add(new Vector2(p.x * 0.5f, p.y * 0.5f)); }
            for (int i = 1; i < sec.Length - 1; i++)
                t.AddRange(fin ? new[] { s, s + i + 1, s + i } : new[] { s, s + i, s + i + 1 });
        }
        var m = new Mesh { name = "UmbralPuerta" };
        m.SetVertices(vs); m.SetUVs(0, uv); m.SetTriangles(t, 0);
        m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
        // si la rampa quedo con las normales hacia abajo, se da la vuelta a todo
        if (m.normals[4].y < 0f) { t.Reverse(); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateTangents(); }
        if (AssetDatabase.LoadAssetAtPath<Mesh>(RutaUmbral) != null) AssetDatabase.DeleteAsset(RutaUmbral);
        AssetDatabase.CreateAsset(m, RutaUmbral);

        var go = new GameObject("UmbralPuerta");
        go.transform.SetParent(padre.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = m;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Exterior/Materiales/Solido_old_planks_02.mat");
        mr.shadowCastingMode = ShadowCastingMode.On;
        mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
        go.AddComponent<MeshCollider>().sharedMesh = m;
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
    }
}
