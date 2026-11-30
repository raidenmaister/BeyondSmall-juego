using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Herramientas > Final > Construir salon restaurado: genera el salon de hace 50 años que se ve al final del
/// juego, cuando el jugador vuelve a su tamaño y a su epoca. Todo cuelga de SALON_RESTAURADO/Contenido, que
/// esta apagado mientras se juega; SalonRestaurado.Aplicar() lo enciende durante el destello blanco y esconde la ruina.
/// Borra y recrea SALON_RESTAURADO y Assets/Final/Generado. Mallas de codigo (cajas, tornos, esferas) pintadas con
/// una paleta; los pupitres y la maceta son los modelos CC0 de Poly Haven que ya usa la ruina.
/// Escala: el jugador mide 2 u y al crecer x14 ~1.6 m, asi que 1 m real ~ 17.5 unidades.
/// </summary>
public static class SalonFinalBuilder
{
    const string Raiz = "Assets/Final/";
    const string Gen = Raiz + "Generado/";
    const string NombreRaiz = "SALON_RESTAURADO";

    // caras interiores del salon (mundo), las mismas medidas que usa DecayBuilder
    const float PIzq = -73.2f, PDer = 74.2f, PFondo = -96.8f, PFrente = 85.2f, YTecho = 53.6f;
    const float Y0 = ZonaJuego.alturaPiso;

    // submallas: cada pieza usa estos materiales en este orden
    const int P = 0, W = 1, G = 2, M = 3;

    // paleta de colores planos (indice = casilla de una textura de 8x8)
    const int Blanco = 0, Negro = 1, GrisClaro = 2, GrisOscuro = 3, MaderaClara = 4, MaderaOscura = 5, Pizarra = 6, Crema = 7,
        LiqVerde = 20, LiqAzul = 21, LiqRosa = 22, LiqAmbar = 23, Oceano = 24, Tierra = 25, Laton = 26, Manzana = 27,
        Pelo = 28, Papel = 29, Corcho = 30, Celeste = 31, Rosa = 32, Viruta = 33, Naranja = 34, Amarillo = 35;
    const int PrimerLibro = 8, Libros = 12;
    static readonly Color[] paleta =
    {
        new Color(0.95f, 0.95f, 0.93f), new Color(0.06f, 0.06f, 0.07f), new Color(0.75f, 0.76f, 0.78f), new Color(0.3f, 0.31f, 0.33f),
        new Color(0.72f, 0.55f, 0.36f), new Color(0.42f, 0.27f, 0.16f), new Color(0.16f, 0.18f, 0.2f), new Color(0.93f, 0.88f, 0.75f),
        // 8..19 lomos de libros
        new Color(0.7f, 0.16f, 0.14f), new Color(0.45f, 0.1f, 0.15f), new Color(0.85f, 0.45f, 0.12f), new Color(0.9f, 0.75f, 0.2f),
        new Color(0.2f, 0.5f, 0.25f), new Color(0.12f, 0.3f, 0.2f), new Color(0.15f, 0.35f, 0.7f), new Color(0.1f, 0.15f, 0.4f),
        new Color(0.4f, 0.65f, 0.85f), new Color(0.4f, 0.2f, 0.55f), new Color(0.4f, 0.25f, 0.15f), new Color(0.8f, 0.72f, 0.55f),
        // 20..23 liquidos
        new Color(0.2f, 0.85f, 0.4f), new Color(0.2f, 0.5f, 0.95f), new Color(0.95f, 0.3f, 0.55f), new Color(0.95f, 0.65f, 0.15f),
        // 24..31
        new Color(0.2f, 0.45f, 0.75f), new Color(0.35f, 0.6f, 0.3f), new Color(0.75f, 0.6f, 0.25f), new Color(0.8f, 0.1f, 0.1f),
        new Color(0.85f, 0.65f, 0.4f), new Color(0.97f, 0.96f, 0.9f), new Color(0.7f, 0.5f, 0.3f), new Color(0.45f, 0.75f, 0.95f),
        // 32..35
        new Color(0.95f, 0.6f, 0.65f), new Color(0.88f, 0.8f, 0.6f), new Color(0.95f, 0.5f, 0.1f), new Color(0.98f, 0.85f, 0.2f),
    };
    static Vector2 C(int i) { return new Vector2((i % 8 + 0.5f) / 8f, (i / 8 + 0.5f) / 8f); }

    static System.Random azar;
    static Transform contenido;
    static Material mPaleta, mMadera, mVidrio, mMetal, mLuz, mTecho, mTabla, mPared, mParedDetalle, mPiso, mVidrioSalon, mMetalSalon;

    static float R() { return (float)azar.NextDouble(); }
    static float R(float a, float b) { return a + (b - a) * R(); }

    [MenuItem("Herramientas/Final/Construir salon restaurado")]
    public static void Construir()
    {
        azar = new System.Random(1976);
        if (AssetDatabase.IsValidFolder(Gen.TrimEnd('/'))) AssetDatabase.DeleteAsset(Gen.TrimEnd('/'));
        AssetDatabase.CreateFolder(Raiz.TrimEnd('/'), "Generado");

        var vieja = GameObject.Find(NombreRaiz);
        if (vieja != null) Object.DestroyImmediate(vieja);
        var raiz = new GameObject(NombreRaiz);
        var salon = raiz.AddComponent<SalonRestaurado>();
        contenido = new GameObject("Contenido").transform;
        contenido.SetParent(raiz.transform, false);

        CrearMateriales();
        Techo();
        Zocalos();
        Libreros();
        Pupitres();
        MesaDeCiencias();
        Telescopio();
        TablaPeriodica();
        Reloj();
        JaulaDeBolita();
        Papelera();
        Pizarron();

        salon.contenido = contenido.gameObject;
        salon.pared = mPared; salon.paredDetalle = mParedDetalle; salon.piso = mPiso;
        salon.vidrio = mVidrioSalon; salon.metal = mMetalSalon;
        // el pasto del jardin: texturas CC0 de Poly Haven que ya estaban en el proyecto
        salon.pasto = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Decay/Textures/grass_ground/diff.jpg");
        salon.pastoNormal = TexturaNormal("Assets/Decay/Textures/grass_ground/nor.jpg");
        salon.pastoB = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Decay/Textures/leafy_grass/diff.jpg");
        salon.pastoBNormal = TexturaNormal("Assets/Decay/Textures/leafy_grass/nor.jpg");
        contenido.gameObject.SetActive(false);      // solo aparece al final

        AssetDatabase.SaveAssets();
        var esc = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(esc);
        EditorSceneManager.SaveScene(esc);
        Debug.Log("[Final] Salon restaurado construido: " + contenido.GetComponentsInChildren<Renderer>(true).Length + " piezas.");
    }

    // ================================================================== materiales
    static Material Lit(string nombre, Color c, float liso, float metalico = 0f, Texture tex = null, float repetir = 1f)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = nombre };
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", liso);
        m.SetFloat("_Metallic", metalico);
        if (tex != null) { m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", Vector2.one * repetir); }
        AssetDatabase.CreateAsset(m, Gen + nombre + ".mat");
        return m;
    }

    static Material Cristal(string nombre, Color c)
    {
        var m = Lit(nombre, c, 0.95f);
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", 5f); m.SetFloat("_DstBlend", 10f); m.SetFloat("_SrcBlendAlpha", 1f); m.SetFloat("_DstBlendAlpha", 10f);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetShaderPassEnabled("ShadowCaster", false);
        m.renderQueue = 3000;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Texture2D TexturaNormal(string ruta)
    {
        var imp = AssetImporter.GetAtPath(ruta) as TextureImporter;
        if (imp != null && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
    }

    static Texture2D GuardarTextura(string nombre, Texture2D t, bool pixelada)
    {
        string ruta = Gen + nombre + ".png";
        File.WriteAllBytes(ruta, t.EncodeToPNG());
        Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(ruta);
        var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.mipmapEnabled = !pixelada;
        imp.filterMode = pixelada ? FilterMode.Point : FilterMode.Bilinear;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
    }

    static void CrearMateriales()
    {
        // paleta: 8x8 casillas de 8 px
        var tp = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        var px = new Color[64 * 64];
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                int i = (y / 8) * 8 + x / 8;
                px[y * 64 + x] = i < paleta.Length ? paleta[i] : Color.magenta;
            }
        tp.SetPixels(px); tp.Apply();
        mPaleta = Lit("Final_Paleta", Color.white, 0.25f, 0f, GuardarTextura("Final_Paleta", tp, true));

        var madera = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ClassRoom/Class_room_prefab/New Folder/_Wood_Cherry_Original_2.jpg");
        mMadera = Lit("Final_Madera", new Color(0.92f, 0.8f, 0.68f), 0.35f, 0f, madera);
        mVidrio = Cristal("Final_VidrioLab", new Color(0.82f, 0.93f, 0.97f, 0.22f));
        mMetal = Lit("Final_Cromo", new Color(0.78f, 0.8f, 0.82f), 0.75f, 0.85f);
        mLuz = Lit("Final_Lampara", Color.white, 0.2f);
        mLuz.EnableKeyword("_EMISSION");
        mLuz.SetColor("_EmissionColor", new Color(1f, 0.97f, 0.9f) * 2.2f);
        mLuz.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        mTecho = Lit("Final_Techo", new Color(0.96f, 0.96f, 0.94f), 0.05f);

        // lo que recupera el modelo del salon (class): pintura, piso encerado, vidrios limpios y marcos pintados
        mPared = Lit("Final_Pared", new Color(0.93f, 0.89f, 0.78f), 0.08f);
        mParedDetalle = Lit("Final_ParedDetalle", new Color(0.96f, 0.95f, 0.92f), 0.1f);
        var duela = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ClassRoom/Class_room_prefab/New Folder/Wood_Floor 1.jpg");
        mPiso = Lit("Final_Piso", new Color(0.95f, 0.86f, 0.74f), 0.55f, 0f, duela, 3f);
        mVidrioSalon = Cristal("Final_Vidrio", new Color(0.8f, 0.9f, 0.96f, 0.1f));
        // sin brillos especulares: las lamparas se reflejaban en las ventanas como dos soles falsos
        mVidrioSalon.SetFloat("_SpecularHighlights", 0f);
        mVidrioSalon.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        EditorUtility.SetDirty(mVidrioSalon);
        mMetalSalon = Lit("Final_Marcos", new Color(0.9f, 0.9f, 0.88f), 0.45f, 0.1f);

        mTabla = Lit("Final_TablaPeriodica", Color.white, 0.1f, 0f, GuardarTextura("Final_TablaPeriodica", TexturaTabla(), false));
        foreach (var m in new[] { mPaleta, mMadera, mMetal, mLuz, mTecho, mPared, mParedDetalle, mPiso, mMetalSalon, mTabla }) EditorUtility.SetDirty(m);
    }

    // tabla periodica: casillas de colores por familia (sin letras: se lee de lejos)
    static Texture2D TexturaTabla()
    {
        const int W2 = 768, H2 = 512;
        var t = new Texture2D(W2, H2, TextureFormat.RGBA32, false);
        var px = new Color[W2 * H2];
        var fondo = new Color(0.97f, 0.96f, 0.92f);
        for (int i = 0; i < px.Length; i++) px[i] = fondo;
        void Rect(int x0, int y0, int w, int h, Color c)
        {
            for (int y = Mathf.Max(0, y0); y < Mathf.Min(H2, y0 + h); y++)
                for (int x = Mathf.Max(0, x0); x < Mathf.Min(W2, x0 + w); x++) px[y * W2 + x] = c;
        }
        // titulo (una franja oscura con "letras" de bloque)
        Rect(40, H2 - 70, W2 - 80, 40, new Color(0.14f, 0.2f, 0.36f));
        for (int k = 0; k < 15; k++) if (k != 5 && k != 6) Rect(250 + k * 18, H2 - 60, 12, 20, fondo);
        var alcalino = new Color(0.95f, 0.45f, 0.35f); var alcTerreo = new Color(0.98f, 0.7f, 0.35f);
        var transicion = new Color(0.98f, 0.86f, 0.4f); var metal = new Color(0.6f, 0.8f, 0.55f);
        var noMetal = new Color(0.45f, 0.75f, 0.9f); var noble = new Color(0.7f, 0.55f, 0.9f);
        var tierraRara = new Color(0.95f, 0.6f, 0.75f); var actinido = new Color(0.85f, 0.5f, 0.6f);
        const int cw = 38, ch = 40, x00 = 42, yTop = H2 - 100;
        for (int fila = 0; fila < 7; fila++)
            for (int col = 0; col < 18; col++)
            {
                bool hay = fila == 0 ? (col == 0 || col == 17) : fila < 3 ? (col < 2 || col > 11) : true;
                if (!hay) continue;
                Color c = col == 0 ? alcalino : col == 1 ? alcTerreo : col < 12 ? transicion : col == 17 ? noble
                    : (col - 12 + fila >= 6 ? metal : noMetal);
                if (fila == 0 && col == 0) c = noMetal;
                int x = x00 + col * cw, y = yTop - (fila + 1) * ch;
                Rect(x, y, cw - 3, ch - 3, c);
                Rect(x + 5, y + ch - 14, 10, 6, c * 0.55f);          // numero
                Rect(x + 8, y + 8, 18, 12, c * 0.45f);               // simbolo
            }
        for (int fila = 0; fila < 2; fila++)
            for (int col = 0; col < 14; col++)
            {
                Color c = fila == 0 ? tierraRara : actinido;
                int x = x00 + (col + 3) * cw, y = yTop - (fila + 8) * ch - 14;
                Rect(x, y, cw - 3, ch - 3, c);
                Rect(x + 8, y + 8, 18, 12, c * 0.45f);
            }
        for (int i = 0; i < px.Length; i++) px[i].a = 1f;
        t.SetPixels(px); t.Apply();
        return t;
    }

    // ================================================================== malla por codigo
    class Malla
    {
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<List<int>> t = new List<List<int>>();
        public Matrix4x4 m = Matrix4x4.identity;    // donde cae lo que se añada
        public float tex;                           // > 0: uv plano con esta escala (materiales con textura); 0: color de la paleta

        public void En(Vector3 pos, Quaternion rot) { m = Matrix4x4.TRS(pos, rot, Vector3.one); }
        public void En(Vector3 pos, Quaternion rot, Vector3 esc) { m = Matrix4x4.TRS(pos, rot, esc); }
        public void Mundo() { m = Matrix4x4.identity; }

        List<int> Sub(int s) { while (t.Count <= s) t.Add(new List<int>()); return t[s]; }

        int V(Vector3 p, Vector3 nor, Vector2 u)
        {
            v.Add(m.MultiplyPoint3x4(p)); n.Add(m.MultiplyVector(nor).normalized); uv.Add(u);
            return v.Count - 1;
        }

        // cuadrilatero a-b-c-d (en orden alrededor): se orienta solo para mirar hacia 'fuera' (ya en mundo)
        void Quad(int s, int a, int b, int c, int d, Vector3 fuera)
        {
            Vector3 nor = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            if (nor.sqrMagnitude < 1e-12f) nor = Vector3.Cross(v[c] - v[a], v[d] - v[a]);
            var l = Sub(s);
            if (Vector3.Dot(nor, fuera) >= 0f) { l.Add(a); l.Add(b); l.Add(c); l.Add(a); l.Add(c); l.Add(d); }
            else { l.Add(a); l.Add(c); l.Add(b); l.Add(a); l.Add(d); l.Add(c); }
        }

        Vector2 Uv(Vector3 p, int eje, Vector2 col)
        {
            if (tex <= 0f) return col;
            return (eje == 0 ? new Vector2(p.z, p.y) : eje == 1 ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y)) * tex;
        }

        public void Caja(int s, Vector3 c, Vector3 tam, Vector2 col)
        {
            Vector3 h = tam * 0.5f;
            for (int eje = 0; eje < 3; eje++)
                for (int sg = -1; sg <= 1; sg += 2)
                {
                    Vector3 nor = Vector3.zero; nor[eje] = sg;
                    int e1 = (eje + 1) % 3, e2 = (eje + 2) % 3;
                    Vector3 u1 = Vector3.zero, u2 = Vector3.zero; u1[e1] = h[e1]; u2[e2] = h[e2];
                    Vector3 o = c + nor * h[eje];
                    Vector3 p0 = o - u1 - u2, p1 = o + u1 - u2, p2 = o + u1 + u2, p3 = o - u1 + u2;
                    int a = V(p0, nor, Uv(p0, eje, col)), b = V(p1, nor, Uv(p1, eje, col)), cc = V(p2, nor, Uv(p2, eje, col)), d = V(p3, nor, Uv(p3, eje, col));
                    Quad(s, a, b, cc, d, m.MultiplyVector(nor));
                }
        }

        public void CajaRot(int s, Vector3 c, Vector3 tam, Quaternion rot, Vector2 col)
        {
            var antes = m;
            m = m * Matrix4x4.TRS(c, rot, Vector3.one);
            Caja(s, Vector3.zero, tam, col);
            m = antes;
        }

        /// <summary>Torno: perfil de puntos (radio, altura) de abajo arriba por fuera, girado alrededor de Y.</summary>
        public void Torno(int s, Vector3 o, Vector2[] p, Vector2 col, int lados = 16, bool suave = false, System.Func<Vector3, Vector2> pinta = null)
        {
            int ns = p.Length - 1;
            var sn = new Vector2[ns];
            for (int i = 0; i < ns; i++) { Vector2 d = p[i + 1] - p[i]; sn[i] = new Vector2(d.y, -d.x).normalized; }
            for (int i = 0; i < ns; i++)
            {
                if ((p[i + 1] - p[i]).sqrMagnitude < 1e-10f) continue;
                Vector2 na = suave && i > 0 ? (sn[i - 1] + sn[i]).normalized : sn[i];
                Vector2 nb = suave && i < ns - 1 ? (sn[i] + sn[i + 1]).normalized : sn[i];
                int baseA = v.Count;
                for (int j = 0; j <= lados; j++)
                {
                    float ang = j * Mathf.PI * 2f / lados; float cs = Mathf.Cos(ang), se = Mathf.Sin(ang);
                    Vector3 pa = new Vector3(cs * p[i].x, p[i].y, se * p[i].x), pb = new Vector3(cs * p[i + 1].x, p[i + 1].y, se * p[i + 1].x);
                    V(o + pa, new Vector3(cs * na.x, na.y, se * na.x), pinta != null ? pinta(pa) : col);
                    V(o + pb, new Vector3(cs * nb.x, nb.y, se * nb.x), pinta != null ? pinta(pb) : col);
                }
                for (int j = 0; j < lados; j++)
                {
                    int a = baseA + j * 2;
                    float am = (j + 0.5f) * Mathf.PI * 2f / lados;
                    Vector3 fuera = m.MultiplyVector(new Vector3(Mathf.Cos(am) * sn[i].x, sn[i].y, Mathf.Sin(am) * sn[i].x));
                    Quad(s, a, a + 1, a + 3, a + 2, fuera);
                }
            }
        }

        public void Cilindro(int s, Vector3 pie, float radio, float alto, Vector2 col, int lados = 14, bool tapas = true)
        {
            Torno(s, pie, tapas ? new[] { new Vector2(0f, 0f), new Vector2(radio, 0f), new Vector2(radio, alto), new Vector2(0f, alto) }
                                : new[] { new Vector2(radio, 0f), new Vector2(radio, alto) }, col, lados);
        }

        /// <summary>Cilindro entre dos puntos (patas, varillas, tubos).</summary>
        public void Tubo(int s, Vector3 a, Vector3 b, float radio, Vector2 col, int lados = 8)
        {
            var antes = m;
            m = m * Matrix4x4.TRS(a, Quaternion.FromToRotation(Vector3.up, (b - a).normalized), Vector3.one);
            Cilindro(s, Vector3.zero, radio, (b - a).magnitude, col, lados);
            m = antes;
        }

        public void Esfera(int s, Vector3 c, float radio, Vector2 col, int lados = 14, int anillos = 8, System.Func<Vector3, Vector2> pinta = null)
        {
            var p = new Vector2[anillos + 1];
            for (int i = 0; i <= anillos; i++)
            {
                float a = Mathf.Lerp(-90f, 90f, i / (float)anillos) * Mathf.Deg2Rad;
                p[i] = new Vector2(Mathf.Cos(a) * radio, Mathf.Sin(a) * radio);
            }
            p[0].x = 0f; p[anillos].x = 0f;
            Torno(s, c, p, col, lados, true, pinta);
        }

        /// <summary>Un cuadro plano con la textura entera (uv 0..1), visto de frente: 'der' es la derecha del que mira.</summary>
        public void Panel(int s, Vector3 c, Vector3 der, Vector3 arr, float ancho, float alto)
        {
            Vector3 nor = Vector3.Cross(arr, der).normalized;
            Vector3 x = der.normalized * ancho * 0.5f, y = arr.normalized * alto * 0.5f;
            int a = V(c - x - y, nor, new Vector2(0, 0)), b = V(c + x - y, nor, new Vector2(1, 0)), cc = V(c + x + y, nor, new Vector2(1, 1)), d = V(c - x + y, nor, new Vector2(0, 1));
            Quad(s, a, b, cc, d, m.MultiplyVector(nor));
        }

        public Mesh Crear(string nombre, int subs)
        {
            var me = new Mesh { name = nombre };
            if (v.Count > 65000) me.indexFormat = IndexFormat.UInt32;
            me.SetVertices(v); me.SetNormals(n); me.SetUVs(0, uv);
            me.subMeshCount = subs;
            for (int i = 0; i < subs; i++) me.SetTriangles(i < t.Count ? t[i] : new List<int>(), i);
            me.RecalculateBounds(); me.RecalculateTangents();
            return me;
        }
    }

    static Transform Grupo(string n) { var g = new GameObject(n).transform; g.SetParent(contenido, false); return g; }

    static GameObject Pieza(string nombre, Malla ml, Transform padre, params Material[] mats)
    {
        var me = ml.Crear(nombre, mats.Length);
        AssetDatabase.CreateAsset(me, Gen + nombre + ".asset");
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.AddComponent<MeshFilter>().sharedMesh = me;
        go.AddComponent<MeshRenderer>().sharedMaterials = mats;
        return go;
    }

    static GameObject PiezaLab(string nombre, Malla ml, Transform padre) { return Pieza(nombre, ml, padre, mPaleta, mMadera, mVidrio, mMetal); }

    // un modelo de Poly Haven (los mismos de la ruina) escalado a una altura y apoyado en 'pos'
    static GameObject Modelo(string id, Vector3 pos, float altura, float yaw, Transform padre)
    {
        string archivo = Directory.GetFiles("Assets/Decay/Models/" + id, "*.gltf").FirstOrDefault();
        var prefab = archivo == null ? null : AssetDatabase.LoadAssetAtPath<GameObject>(archivo.Replace('\\', '/'));
        if (prefab == null) { Debug.LogWarning("[Final] Falta el modelo " + id); return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.transform.SetParent(padre, false);
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, yaw, 0f));
        go.transform.localScale = Vector3.one;
        var b = Limites(go);
        go.transform.localScale = Vector3.one * (altura / Mathf.Max(0.0001f, b.size.y));
        b = Limites(go);
        go.transform.position = new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
        foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        return go;
    }

    static Bounds Limites(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    // ================================================================== techo y lamparas
    static void Techo()
    {
        var g = Grupo("Techo");
        var ml = new Malla();
        // la losa va donde estaba el techo original del modelo (class/Cube), entero
        ml.Caja(0, new Vector3(0.8f, YTecho + 0.5f, -5.6f), new Vector3(159.2f, 1f, 184.6f), C(Blanco));
        Pieza("Final_Techo", ml, g, mTecho).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.TwoSided;

        var lam = new Malla();
        foreach (float x in new[] { -37f, 38f })
            foreach (float z in new[] { -68f, -6f, 56f })
            {
                lam.Caja(0, new Vector3(x, YTecho - 0.45f, z), new Vector3(31f, 0.9f, 8.4f), C(GrisClaro));
                lam.Caja(1, new Vector3(x, YTecho - 0.98f, z), new Vector3(29.4f, 0.16f, 6.8f), C(Blanco));
            }
        Pieza("Final_Lamparas", lam, g, mPaleta, mLuz).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

        // luz de las lamparas: dos rellenos calidos sin sombra (el resto lo ponen el sol por las ventanas y el ambiente)
        foreach (var p in new[] { new Vector3(-22f, 45f, -58f), new Vector3(24f, 45f, 46f) })
        {
            var go = new GameObject("LuzLampara");
            go.transform.SetParent(g, false);
            go.transform.position = p;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.range = 150f; l.intensity = 900f; l.color = new Color(1f, 0.96f, 0.88f); l.shadows = LightShadows.None;
        }
    }

    // ================================================================== zocalos
    static void Zocalos()
    {
        var ml = new Malla { tex = 0.07f };
        float y = Y0 + 1.2f;
        ml.Caja(W, new Vector3(0.5f, y, PFondo + 0.3f), new Vector3(147f, 2.4f, 0.6f), C(0));
        ml.Caja(W, new Vector3(PIzq + 0.3f, y, -5.8f), new Vector3(0.6f, 2.4f, 181.4f), C(0));
        ml.Caja(W, new Vector3(-8f, y, PFrente - 0.3f), new Vector3(130f, 2.4f, 0.6f), C(0));
        PiezaLab("Final_Zocalos", ml, Grupo("Zocalos"));
    }

    // ================================================================== libreros del fondo
    static void Libreros()
    {
        var g = Grupo("Libreros");
        const float ancho = 30f, alto = 36f, fondo = 6.6f;
        float[] centros = { -42f, -10.5f, 21f, 52.5f };
        var ml = new Malla();
        for (int k = 0; k < centros.Length; k++)
        {
            // local: x a lo ancho, z hacia el salon; pegado a la pared del fondo
            Vector3 o = new Vector3(centros[k], Y0, PFondo + 0.15f);
            ml.En(o, Quaternion.identity);
            ml.tex = 0.07f;
            ml.Caja(W, new Vector3(-ancho / 2 + 0.45f, alto / 2, fondo / 2), new Vector3(0.9f, alto, fondo), C(0));
            ml.Caja(W, new Vector3(ancho / 2 - 0.45f, alto / 2, fondo / 2), new Vector3(0.9f, alto, fondo), C(0));
            ml.Caja(W, new Vector3(0f, alto - 0.45f, fondo / 2), new Vector3(ancho - 1.8f, 0.9f, fondo), C(0));
            ml.Caja(W, new Vector3(0f, alto / 2, 0.2f), new Vector3(ancho - 1.8f, alto, 0.4f), C(0));
            ml.Caja(W, new Vector3(0f, 1.1f, fondo / 2 - 0.3f), new Vector3(ancho - 1.8f, 2.2f, fondo - 0.6f), C(0));   // rodapie
            const int niveles = 5;
            float paso = (alto - 2.2f - 0.9f) / niveles;
            for (int nv = 0; nv < niveles; nv++)
            {
                float yEst = 2.2f + nv * paso;      // cara de arriba del estante
                ml.tex = 0.07f;
                if (nv > 0) ml.Caja(W, new Vector3(0f, yEst - 0.3f, fondo / 2), new Vector3(ancho - 1.8f, 0.6f, fondo - 0.2f), C(0));
                ml.tex = 0f;
                float libre = paso - 0.9f;
                float x = -ancho / 2 + 1.1f, fin = ancho / 2 - 1.1f;
                while (x < fin - 0.6f)
                {
                    float r = R();
                    if (r < 0.05f) { x += R(1.2f, 3.5f); continue; }                                  // hueco
                    if (r < 0.11f && fin - x > 5.2f)
                    {   // pila de libros acostados
                        int cuantos = azar.Next(2, 6); float yy = yEst;
                        for (int q = 0; q < cuantos && yy + 0.8f < yEst + libre; q++)
                        {
                            float gr = R(0.55f, 0.95f), la = R(4f, 4.8f), an = R(3.2f, 3.9f);
                            ml.CajaRot(P, new Vector3(x + 2.4f + R(-0.15f, 0.15f), yy + gr / 2, fondo - 0.9f - an / 2), new Vector3(la, gr, an),
                                Quaternion.Euler(0f, R(-7f, 7f), 0f), C(PrimerLibro + azar.Next(Libros)));
                            yy += gr;
                        }
                        x += 5.2f; continue;
                    }
                    float grosor = R(0.55f, 1.35f), altoL = Mathf.Min(R(4.1f, 5.9f), libre - 0.2f), fondoL = R(3.5f, 4.6f);
                    if (x + grosor > fin) break;
                    float frente = fondo - 0.7f - R(0f, 0.45f);
                    ml.Caja(P, new Vector3(x + grosor / 2, yEst + altoL / 2, frente - fondoL / 2), new Vector3(grosor, altoL, fondoL), C(PrimerLibro + azar.Next(Libros)));
                    // las hojas (canto de arriba, un pelo mas chico)
                    ml.Caja(P, new Vector3(x + grosor / 2, yEst + altoL - 0.04f, frente - fondoL / 2 - 0.1f), new Vector3(grosor * 0.72f, 0.1f, fondoL - 0.25f), C(Papel));
                    x += grosor + 0.03f;
                }
            }
            // algo encima de cada librero
            ml.tex = 0f;
            if (k == 0)
            {   // cajas de archivo
                for (int q = 0; q < 3; q++) ml.Caja(P, new Vector3(-8f + q * 7.5f, alto + 2.4f, 3.4f), new Vector3(6.4f, 4.8f, 5f), C(q == 1 ? Celeste : Corcho));
            }
            else if (k == 1)
            {   // trofeo
                ml.Cilindro(P, new Vector3(5f, alto, 3.3f), 1.5f, 0.5f, C(MaderaOscura));
                ml.Torno(P, new Vector3(5f, alto + 0.5f, 3.3f), new[] { new Vector2(0.5f, 0f), new Vector2(0.3f, 1.2f), new Vector2(1.5f, 3f), new Vector2(1.7f, 4.4f), new Vector2(1.5f, 4.4f), new Vector2(0f, 3.2f) }, C(Laton), 14);
                for (int q = 0; q < 4; q++) ml.Caja(P, new Vector3(-9f + q * 0.9f, alto + 2.7f, 3.4f), new Vector3(0.8f, 5.4f, 4f), C(PrimerLibro + azar.Next(Libros)));
            }
            else if (k == 2) Globo(ml, new Vector3(-4f, alto, 3.4f), 3.1f);
            else
                for (int q = 0; q < 2; q++) ml.Caja(P, new Vector3(-6f + q * 8f, alto + 2f, 3.4f), new Vector3(7f, 4f, 5f), C(q == 0 ? Crema : Naranja));
        }
        ml.Mundo();
        PiezaLab("Final_Libreros", ml, g);
    }

    // globo terraqueo: oceano y continentes pintados por ruido (dos casillas vecinas de la paleta)
    static void Globo(Malla ml, Vector3 pie, float radio)
    {
        var antes = ml.m;
        ml.m = antes * Matrix4x4.Translate(pie);
        ml.Cilindro(P, Vector3.zero, radio * 0.62f, 0.4f, C(MaderaOscura));
        ml.Tubo(P, new Vector3(0f, 0.4f, 0f), new Vector3(0f, radio * 0.55f, 0f), 0.22f, C(Laton));
        Vector3 centro = new Vector3(0f, radio * 1.5f, 0f);
        ml.m = antes * Matrix4x4.TRS(pie + centro, Quaternion.Euler(0f, 0f, 23f), Vector3.one);
        ml.Tubo(P, new Vector3(0f, -radio - 0.5f, 0f), new Vector3(0f, radio + 0.5f, 0f), 0.12f, C(Laton));
        ml.Esfera(P, Vector3.zero, radio, C(Oceano), 28, 18, p =>
        {
            Vector3 d = p.normalized * 2.1f;
            float ruido = Mathf.PerlinNoise(d.x + 5.3f, d.z + 9.1f) * 0.6f + Mathf.PerlinNoise(d.y * 1.7f + 2.2f, d.x * 1.3f + d.z + 7.7f) * 0.5f;
            return C(ruido > 0.56f && Mathf.Abs(p.normalized.y) < 0.93f ? Tierra : Oceano);
        });
        ml.m = antes;
    }

    // ================================================================== pupitres
    static void Pupitres()
    {
        var g = Grupo("Pupitres");
        var sitios = new List<Vector3>();
        foreach (float z in new[] { -70f, -50f })                 // dos filas al fondo, frente a los libreros
            foreach (float x in new[] { -50f, -28f, -6f, 16f, 38f, 60f }) sitios.Add(new Vector3(x, Y0, z));
        foreach (float z in new[] { -28f, -6f, 16f })             // junto a las ventanas de la derecha
            foreach (float x in new[] { 42f, 62f }) sitios.Add(new Vector3(x, Y0, z));
        foreach (float x in new[] { -6f, 16f, 38f }) sitios.Add(new Vector3(x, Y0, 50f));   // delante, frente al pizarron

        var utiles = new Malla();
        foreach (var s in sitios)
        {
            // todos miran al pizarron (+Z), con la silla detras
            Modelo("SchoolDesk_01", s, 15f, YawPupitre, g);
            Modelo("SchoolChair_01", s + new Vector3(R(-0.6f, 0.6f), 0f, -8.6f + R(-0.5f, 0.5f)), 16f, YawSilla + R(-5f, 5f), g);
            if (R() < 0.7f)
            {   // cuaderno y lapiz
                float yaw = R(-14f, 14f);
                Vector3 c = s + new Vector3(R(-2.5f, 2.5f), 15.12f, R(-1f, 1f));
                utiles.CajaRot(P, c, new Vector3(3.4f, 0.2f, 4.4f), Quaternion.Euler(0f, yaw, 0f), C(PrimerLibro + azar.Next(Libros)));
                utiles.CajaRot(P, c + new Vector3(0f, 0.11f, 0f), new Vector3(3.1f, 0.06f, 4.1f), Quaternion.Euler(0f, yaw, 0f), C(Papel));
                Vector3 l = s + new Vector3(R(-4.5f, 4.5f), 15.12f, R(-2f, 2f));
                Vector3 dir = Quaternion.Euler(0f, R(0f, 360f), 0f) * Vector3.forward;
                utiles.Tubo(P, l - dir * 1.4f, l + dir * 1.4f, 0.11f, C(Amarillo), 6);
            }
        }
        PiezaLab("Final_Utiles", utiles, g);
    }

    // hacia donde miran los modelos de Poly Haven al importarlos
    const float YawPupitre = 0f, YawSilla = 0f;

    // ================================================================== mesa de ciencias (pared de las ventanas)
    static void MesaDeCiencias()
    {
        var g = Grupo("MesaDeCiencias");
        const float x0 = PIzq + 0.5f, x1 = PIzq + 11f;          // de la pared hacia el salon
        const float z0 = -72f, z1 = -14f, alto = 16f;
        float xc = (x0 + x1) / 2, zc = (z0 + z1) / 2;
        var ml = new Malla();
        // mueble blanco con puertas y encimera de pizarra
        ml.Caja(P, new Vector3(xc, Y0 + 0.9f, zc), new Vector3(x1 - x0 - 1.2f, 1.8f, z1 - z0 - 0.6f), C(GrisOscuro));
        ml.Caja(P, new Vector3(xc - 0.2f, Y0 + 1.8f + (alto - 2.7f) / 2, zc), new Vector3(x1 - x0 - 0.4f, alto - 2.7f, z1 - z0), C(Blanco));
        ml.Caja(P, new Vector3(xc + 0.25f, Y0 + alto - 0.45f, zc), new Vector3(x1 - x0 + 0.5f, 0.9f, z1 - z0 + 0.8f), C(Pizarra));
        int puertas = 8; float pw = (z1 - z0) / puertas;
        for (int i = 0; i < puertas; i++)
        {
            float z = z0 + (i + 0.5f) * pw;
            ml.Caja(P, new Vector3(x1 - 0.1f, Y0 + 8.3f, z), new Vector3(0.3f, 11.6f, pw - 0.5f), C(Crema));
            ml.Caja(M, new Vector3(x1 + 0.2f, Y0 + 12.4f, z + (i % 2 == 0 ? pw * 0.32f : -pw * 0.32f)), new Vector3(0.3f, 0.35f, 1.6f), C(GrisClaro));
        }
        float ym = Y0 + alto;      // cara de arriba de la encimera

        // --- microscopios (el ocular hacia el salon)
        foreach (float z in new[] { -64f, -30f })
        {
            ml.En(new Vector3(xc + 0.6f, ym, z), Quaternion.Euler(0f, 90f, 0f));
            ml.Caja(P, new Vector3(0f, 0.25f, 0f), new Vector3(2.6f, 0.5f, 3.6f), C(GrisOscuro));
            ml.CajaRot(P, new Vector3(0f, 2.9f, -1.15f), new Vector3(0.8f, 4.9f, 0.95f), Quaternion.Euler(-10f, 0f, 0f), C(GrisOscuro));
            ml.Caja(P, new Vector3(0f, 2.3f, 0.35f), new Vector3(2.3f, 0.22f, 2.3f), C(Negro));
            ml.Tubo(M, new Vector3(0f, 2.55f, 0.35f), new Vector3(0f, 3.15f, 0.2f), 0.3f, C(GrisClaro));
            ml.Tubo(P, new Vector3(0f, 3.1f, 0.2f), new Vector3(0f, 6f, -0.95f), 0.48f, C(Blanco), 12);
            ml.Tubo(P, new Vector3(0f, 6f, -0.95f), new Vector3(0f, 6.8f, -1.25f), 0.34f, C(Negro), 10);
            ml.Tubo(M, new Vector3(-0.95f, 3.3f, -1.3f), new Vector3(0.95f, 3.3f, -1.3f), 0.5f, C(GrisClaro), 10);
            ml.Mundo();
        }

        // --- matraces con liquidos de colores
        int[] liq = { LiqVerde, LiqAzul, LiqRosa };
        for (int i = 0; i < 3; i++)
        {
            Vector3 o = new Vector3(xc - 1.6f + (i % 2) * 2.4f, ym, -56.5f + i * 3.4f);
            float e = 1f + i * 0.12f;
            ml.Torno(G, o, new[] { new Vector2(0f, 0f), new Vector2(1.5f, 0f) * e, new Vector2(1.55f * e, 0.3f), new Vector2(0.5f, 2.9f * e), new Vector2(0.5f, 3.9f * e), new Vector2(0.64f, 4f * e) }, C(0), 14);
            float nivel = R(0.9f, 1.6f) * e;
            float rN = Mathf.Lerp(1.42f * e, 0.42f, (nivel - 0.3f) / (2.9f * e - 0.3f));
            ml.Torno(P, o, new[] { new Vector2(0f, 0.07f), new Vector2(1.4f * e, 0.07f), new Vector2(1.44f * e, 0.3f), new Vector2(rN, nivel), new Vector2(0f, nivel) }, C(liq[i]), 14);
        }
        // --- vasos de precipitados
        for (int i = 0; i < 2; i++)
        {
            Vector3 o = new Vector3(xc + 2.2f - i * 3.4f, ym, -47f + i * 1.2f);
            ml.Torno(G, o, new[] { new Vector2(0f, 0f), new Vector2(1.25f, 0f), new Vector2(1.25f, 2.9f), new Vector2(1.36f, 3f) }, C(0), 14);
            float nivel = i == 0 ? 1.7f : 1.1f;
            ml.Torno(P, o, new[] { new Vector2(0f, 0.06f), new Vector2(1.15f, 0.06f), new Vector2(1.15f, nivel), new Vector2(0f, nivel) }, C(i == 0 ? LiqAmbar : LiqAzul), 14);
        }
        // --- gradilla con tubos de ensayo
        {
            Vector3 o = new Vector3(xc + 1f, ym, -41f);
            ml.tex = 0.12f;
            ml.Caja(W, o + new Vector3(0f, 0.15f, 0f), new Vector3(1.8f, 0.3f, 6.6f), C(0));
            ml.Caja(W, o + new Vector3(0f, 1.9f, 0f), new Vector3(1.8f, 0.25f, 6.6f), C(0));
            foreach (float dz in new[] { -3.1f, 3.1f }) ml.Caja(W, o + new Vector3(0f, 1f, dz), new Vector3(1.6f, 1.7f, 0.3f), C(0));
            ml.tex = 0f;
            int[] cols = { LiqRosa, LiqVerde, LiqAmbar, LiqAzul, LiqVerde, LiqRosa };
            for (int i = 0; i < 6; i++)
            {
                Vector3 t = o + new Vector3(0f, 0.3f, -2.5f + i);
                ml.Torno(G, t, new[] { new Vector2(0f, 0f), new Vector2(0.22f, 0.07f), new Vector2(0.3f, 0.28f), new Vector2(0.3f, 3.1f), new Vector2(0.36f, 3.15f) }, C(0), 8);
                float nivel = R(1f, 2.2f);
                ml.Torno(P, t, new[] { new Vector2(0f, 0.05f), new Vector2(0.18f, 0.1f), new Vector2(0.24f, 0.28f), new Vector2(0.24f, nivel), new Vector2(0f, nivel) }, C(cols[i]), 8);
            }
        }
        // --- mechero
        {
            Vector3 o = new Vector3(xc - 1.2f, ym, -35.5f);
            ml.Cilindro(P, o, 1.15f, 0.3f, C(GrisOscuro));
            ml.Cilindro(M, o + Vector3.up * 0.3f, 0.3f, 2.7f, C(GrisClaro), 10);
            ml.Torno(P, o + Vector3.up * 3f, new[] { new Vector2(0.26f, 0f), new Vector2(0.36f, 0.45f), new Vector2(0f, 1.7f) }, C(Celeste), 10, true);
        }
        // --- modelo de molecula
        {
            Vector3 o = new Vector3(xc + 0.4f, ym, -24f);
            ml.Cilindro(P, o, 1.5f, 0.3f, C(MaderaOscura));
            Vector3 c = o + Vector3.up * 3.6f;
            ml.Tubo(M, o + Vector3.up * 0.3f, c, 0.12f, C(GrisClaro), 6);
            ml.Esfera(P, c, 1f, C(Negro));
            Vector3[] dirs = { new Vector3(1f, 1f, 1f), new Vector3(-1f, 1f, -1f), new Vector3(1f, -0.4f, -1f), new Vector3(-1f, -0.4f, 1f) };
            int[] col = { Manzana, Blanco, Blanco, LiqAzul };
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = c + dirs[i].normalized * 2.3f;
                ml.Tubo(P, c, p, 0.16f, C(GrisClaro), 6);
                ml.Esfera(P, p, i == 0 ? 0.8f : 0.62f, C(col[i]), 12, 7);
            }
        }
        // --- globo terraqueo y libros
        Globo(ml, new Vector3(xc + 0.3f, ym, -18f), 2.5f);
        float yy = ym;
        for (int i = 0; i < 4; i++)
        {
            float gr = R(0.6f, 1f);
            ml.CajaRot(P, new Vector3(xc, yy + gr / 2, -69.6f), new Vector3(4.6f, gr, 3.6f), Quaternion.Euler(0f, R(-10f, 10f), 0f), C(PrimerLibro + azar.Next(Libros)));
            yy += gr;
        }
        PiezaLab("Final_MesaDeCiencias", ml, g);
    }

    // ================================================================== telescopio junto a la ventana
    static void Telescopio()
    {
        var ml = new Malla();
        Vector3 o = new Vector3(-60f, Y0, 3f);
        Vector3 cima = o + Vector3.up * 17f;
        for (int i = 0; i < 3; i++)
        {
            float a = (i * 120f + 30f) * Mathf.Deg2Rad;
            ml.Tubo(P, cima, o + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 6.2f, 0.36f, C(MaderaOscura), 8);
        }
        ml.Cilindro(M, cima - Vector3.up * 0.4f, 0.8f, 1.4f, C(GrisClaro), 10);
        Vector3 dir = new Vector3(-0.78f, 0.6f, 0.16f).normalized;      // apunta a la ventana, hacia el cielo
        Vector3 c = cima + Vector3.up * 1.8f;
        ml.Tubo(P, c - dir * 5.5f, c + dir * 10f, 1.5f, C(Blanco), 16);
        ml.Tubo(P, c + dir * 10f, c + dir * 11.6f, 1.75f, C(Negro), 16);
        ml.Tubo(P, c - dir * 7.4f, c - dir * 5.5f, 0.55f, C(Negro), 10);
        Vector3 arriba = Vector3.Cross(dir, Vector3.Cross(Vector3.up, dir)).normalized;
        ml.Tubo(P, c + arriba * 2f - dir * 2f, c + arriba * 2f + dir * 4f, 0.4f, C(Negro), 8);
        ml.Tubo(M, c + arriba * 1.3f + dir * 1f, c + arriba * 2f + dir * 1f, 0.2f, C(GrisClaro), 6);
        PiezaLab("Final_Telescopio", ml, Grupo("Telescopio"));
    }

    // ================================================================== tabla periodica (entre las dos ventanas)
    static void TablaPeriodica()
    {
        var g = Grupo("TablaPeriodica");
        Vector3 c = new Vector3(PIzq + 0.2f, 35.5f, 0f);
        var marco = new Malla { tex = 0.1f };
        marco.Caja(W, c, new Vector3(0.3f, 16.4f, 23.4f), C(0));
        PiezaLab("Final_TablaMarco", marco, g);
        var ml = new Malla();
        ml.Panel(0, c + new Vector3(0.18f, 0f, 0f), Vector3.forward, Vector3.up, 22.2f, 15.2f);
        Pieza("Final_Tabla", ml, g, mTabla).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    // ================================================================== reloj de pared (9:36, la hora del final)
    static void Reloj()
    {
        var ml = new Malla();
        // local: Y sale de la pared hacia el salon; las 12 quedan hacia -Z local (arriba en el mundo)
        ml.En(new Vector3(-26f, 45.2f, PFondo + 0.1f), Quaternion.Euler(90f, 0f, 0f));
        ml.Cilindro(P, Vector3.zero, 5f, 0.55f, C(MaderaOscura), 28);
        ml.Cilindro(P, new Vector3(0f, 0.55f, 0f), 4.5f, 0.1f, C(Blanco), 28);
        System.Func<float, Vector3> hacia = grados => new Vector3(-Mathf.Sin(grados * Mathf.Deg2Rad), 0f, -Mathf.Cos(grados * Mathf.Deg2Rad));
        for (int i = 0; i < 12; i++)
        {
            Vector3 d = hacia(i * 30f);
            ml.CajaRot(P, d * 3.8f + Vector3.up * 0.7f, new Vector3(i % 3 == 0 ? 0.34f : 0.18f, 0.1f, i % 3 == 0 ? 0.95f : 0.6f), Quaternion.LookRotation(d, Vector3.up), C(Negro));
        }
        Vector3 h = hacia((9f + 36f / 60f) / 12f * 360f), mi = hacia(36f / 60f * 360f);
        ml.CajaRot(P, h * 1.15f + Vector3.up * 0.74f, new Vector3(0.36f, 0.1f, 2.7f), Quaternion.LookRotation(h, Vector3.up), C(Negro));
        ml.CajaRot(P, mi * 1.75f + Vector3.up * 0.84f, new Vector3(0.24f, 0.1f, 3.9f), Quaternion.LookRotation(mi, Vector3.up), C(Negro));
        ml.Cilindro(P, new Vector3(0f, 0.65f, 0f), 0.3f, 0.3f, C(Manzana), 10);
        ml.Mundo();
        PiezaLab("Final_Reloj", ml, Grupo("Reloj"));
    }

    // ================================================================== la jaula de Bolita, la mascota del salon
    static void JaulaDeBolita()
    {
        var g = Grupo("JaulaDeBolita");
        var ml = new Malla();
        // mueblecito en el rincon del fondo, junto a la mesa de ciencias
        Vector3 o = new Vector3(-66.4f, Y0, PFondo + 4.6f);
        const float mw = 12.4f, mh = 13f, md = 8.4f;
        ml.tex = 0.08f;
        ml.Caja(W, o + new Vector3(0f, mh / 2, 0f), new Vector3(mw, mh, md), C(0));
        ml.Caja(W, o + new Vector3(0f, mh + 0.25f, 0f), new Vector3(mw + 0.8f, 0.5f, md + 0.6f), C(0));
        ml.tex = 0f;
        ml.Caja(P, o + new Vector3(0f, 7f, md / 2 + 0.06f), new Vector3(mw - 1.6f, 9.6f, 0.14f), C(MaderaClara));
        ml.Caja(M, o + new Vector3(0f, 7f, md / 2 + 0.2f), new Vector3(0.3f, 2.2f, 0.25f), C(GrisClaro));

        // jaula: bandeja, viruta, barrotes y techo
        Vector3 j = o + new Vector3(0f, mh + 0.5f, 0f);
        const float jw = 10.6f, jd = 6.6f, jh = 6.2f;
        ml.Caja(P, j + new Vector3(0f, 0.6f, 0f), new Vector3(jw, 1.2f, jd), C(Celeste));
        ml.Caja(P, j + new Vector3(0f, 1.25f, 0f), new Vector3(jw - 0.5f, 0.14f, jd - 0.5f), C(Viruta));
        float yb = 1.2f;
        for (float x = -jw / 2 + 0.2f; x <= jw / 2 - 0.19f; x += 0.68f)
            foreach (float z in new[] { -jd / 2 + 0.2f, jd / 2 - 0.2f })
                ml.Tubo(M, j + new Vector3(x, yb, z), j + new Vector3(x, yb + jh, z), 0.06f, C(GrisClaro), 5);
        for (float z = -jd / 2 + 0.88f; z <= jd / 2 - 0.8f; z += 0.68f)
            foreach (float x in new[] { -jw / 2 + 0.2f, jw / 2 - 0.2f })
                ml.Tubo(M, j + new Vector3(x, yb, z), j + new Vector3(x, yb + jh, z), 0.06f, C(GrisClaro), 5);
        for (float x = -jw / 2 + 0.2f; x <= jw / 2 - 0.19f; x += 0.68f)
            ml.Tubo(M, j + new Vector3(x, yb + jh, -jd / 2 + 0.2f), j + new Vector3(x, yb + jh, jd / 2 - 0.2f), 0.06f, C(GrisClaro), 5);
        foreach (float y in new[] { yb + jh * 0.5f, yb + jh })
        {
            ml.Caja(M, j + new Vector3(0f, y, -jd / 2 + 0.2f), new Vector3(jw - 0.3f, 0.16f, 0.16f), C(GrisClaro));
            ml.Caja(M, j + new Vector3(0f, y, jd / 2 - 0.2f), new Vector3(jw - 0.3f, 0.16f, 0.16f), C(GrisClaro));
            ml.Caja(M, j + new Vector3(-jw / 2 + 0.2f, y, 0f), new Vector3(0.16f, 0.16f, jd - 0.3f), C(GrisClaro));
            ml.Caja(M, j + new Vector3(jw / 2 - 0.2f, y, 0f), new Vector3(0.16f, 0.16f, jd - 0.3f), C(GrisClaro));
        }
        // rueda (eje hacia el salon), casita y bebedero
        Vector3 rueda = j + new Vector3(-2.9f, yb + 2.5f, -1.2f);
        var antes = ml.m;
        ml.m = antes * Matrix4x4.TRS(rueda, Quaternion.Euler(90f, 0f, 0f), Vector3.one);
        ml.Torno(P, new Vector3(0f, -0.75f, 0f), new[] { new Vector2(1.95f, 0f), new Vector2(2.15f, 0f), new Vector2(2.15f, 1.5f), new Vector2(1.95f, 1.5f), new Vector2(1.95f, 0f) }, C(Naranja), 20);
        for (int i = 0; i < 3; i++)
        {
            float a = i * 60f * Mathf.Deg2Rad;
            Vector3 radio = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 2f, atras = new Vector3(0f, -0.72f, 0f);
            ml.Tubo(P, atras + radio, atras - radio, 0.07f, C(Naranja), 5);
        }
        ml.m = antes;
        ml.Tubo(M, j + new Vector3(-2.9f, yb, -2.1f), rueda + new Vector3(0f, 0f, -0.9f), 0.1f, C(GrisClaro), 5);
        ml.Caja(P, j + new Vector3(3.2f, yb + 0.95f, -1.5f), new Vector3(2.6f, 1.7f, 2.4f), C(Manzana));
        ml.CajaRot(P, j + new Vector3(3.2f, yb + 2.05f, -1.5f), new Vector3(2.3f, 0.5f, 2.9f), Quaternion.Euler(0f, 0f, 0f), C(MaderaOscura));
        ml.Caja(P, j + new Vector3(3.2f, yb + 0.7f, -0.28f), new Vector3(1f, 1.1f, 0.1f), C(Negro));
        ml.Tubo(G, j + new Vector3(4.6f, yb + 2.4f, 2.6f), j + new Vector3(4.6f, yb + 5.4f, 2.6f), 0.5f, C(0), 8);

        // Bolita: un hamster redondo, mirando al salon
        Vector3 b = j + new Vector3(0.6f, yb + 1.05f, 1.3f);
        ml.m = antes * Matrix4x4.TRS(b, Quaternion.Euler(0f, -20f, 0f), new Vector3(1.05f, 0.9f, 1.3f));
        ml.Esfera(P, Vector3.zero, 1.05f, C(Pelo), 16, 10);
        ml.m = antes * Matrix4x4.TRS(b, Quaternion.Euler(0f, -20f, 0f), Vector3.one);
        ml.Esfera(P, new Vector3(0f, -0.28f, 0.2f), 0.86f, C(Blanco), 14, 8);                 // pancita
        ml.Esfera(P, new Vector3(0f, 0.3f, 1.15f), 0.68f, C(Pelo), 14, 8);                    // cabeza
        ml.Esfera(P, new Vector3(0f, 0.12f, 1.72f), 0.3f, C(Blanco), 10, 6);                  // hocico
        ml.Esfera(P, new Vector3(0f, 0.2f, 2f), 0.1f, C(Rosa), 8, 5);
        foreach (float sx in new[] { -1f, 1f })
        {
            ml.Esfera(P, new Vector3(sx * 0.46f, 0.88f, 0.95f), 0.24f, C(Rosa), 8, 5);         // orejas
            ml.Esfera(P, new Vector3(sx * 0.33f, 0.48f, 1.68f), 0.09f, C(Negro), 8, 5);        // ojos
            ml.Esfera(P, new Vector3(sx * 0.55f, -0.75f, 0.9f), 0.2f, C(Rosa), 8, 5);          // patitas
        }
        ml.m = antes;
        PiezaLab("Final_JaulaDeBolita", ml, g);

        // el letrero con su nombre
        Texto("Letrero", g, "Bolita", o + new Vector3(0f, 10.4f, md / 2 + 0.16f), Quaternion.Euler(0f, 180f, 0f), new Vector2(9f, 3f), 26f, new Color(0.22f, 0.13f, 0.08f));
    }

    // ================================================================== papelera junto a la puerta
    static void Papelera()
    {
        var ml = new Malla();
        ml.Torno(P, new Vector3(60f, Y0, 79.5f), new[] { new Vector2(0f, 0f), new Vector2(2.3f, 0f), new Vector2(2.8f, 6.6f), new Vector2(2.6f, 6.6f), new Vector2(2.15f, 0.3f), new Vector2(0f, 0.3f) }, C(GrisOscuro), 16);
        PiezaLab("Final_Papelera", ml, Grupo("Papelera"));
    }

    // ================================================================== lo escrito en el pizarron
    static void Pizarron()
    {
        var g = Grupo("Pizarron");
        var b = GameObject.Find("class")?.transform.Find("Center_Board")?.GetComponent<Renderer>();
        Vector3 c = b != null ? b.bounds.center : new Vector3(4.5f, 32.3f, 79.1f);
        float z = (b != null ? b.bounds.min.z : 77.6f) - 0.12f;
        var tiza = new Color(0.96f, 0.96f, 0.9f, 0.94f);
        Texto("Titulo", g, "Clase de Ciencias", new Vector3(c.x, c.y + 6.5f, z), Quaternion.identity, new Vector2(64f, 12f), 82f, tiza);
        Texto("Tema", g, "Hoy: el tamaño de las cosas", new Vector3(c.x, c.y - 2.5f, z), Quaternion.identity, new Vector2(64f, 8f), 46f, tiza);
        Texto("Tarea", g, "Tarea: pag. 50", new Vector3(c.x + 18f, c.y - 10f, z), Quaternion.Euler(0f, 0f, 3f), new Vector2(30f, 6f), 34f, new Color(1f, 0.92f, 0.55f, 0.92f));
    }

    static void Texto(string nombre, Transform padre, string s, Vector3 pos, Quaternion rot, Vector2 caja, float tam, Color color)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.SetPositionAndRotation(pos, rot);
        var t = go.AddComponent<TextMeshPro>();
        var fuente = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Progresion/Resources/Fuentes/PatrickHand SDF.asset");
        if (fuente != null) t.font = fuente;
        t.text = s; t.fontSize = tam; t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.rectTransform.sizeDelta = caja;
        go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
    }
}
