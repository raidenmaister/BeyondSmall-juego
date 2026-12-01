using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Herramientas > Portada: monta y fotografia la portada "la huida" dentro del juego (en Play).
/// Vista de perfil: el nino corre hacia la derecha con el brazo estirado, a punto de tocar la luz verde que
/// sale de la cabina (que asoma por el borde derecho, cerrada: no se ve su interior). Detras, a la izquierda,
/// lo persigue una jauria de bichos de todos los tipos, por el suelo y por el aire. Todo queda congelado.
///   1. Dale Play a la escena del juego.
///   2. Herramientas > Portada > Montar y fotografiar (4K)  ->  Docs/Portada/huida_base.png + huida_base_datos.json
///   3. py -3.12 Docs/Portada/componer_huida.py   (haz de luz, motas, logo y acabado)
/// Los campos estaticos son los mandos: se pueden cambiar (execute_code) y volver a montar o fotografiar.
/// Ejes "del nino": adelante = hacia la cabina; la camara esta a su derecha, asi que en la imagen corre a la derecha.
/// </summary>
public static class PortadaJuego
{
    // ---- mandos
    public static float distanciaNino = 15f;                             // del centro de la cabina al nino
    public static Vector3 camLocal = new Vector3(5.4f, 1.2f, 0.1f);      // camara relativa al nino: (a su derecha, alto, hacia atras)
    public static Vector3 miraLocal = new Vector3(0f, 1.5f, 0.08f);      // a donde mira: (lateral, alto, hacia atras; negativo = hacia la cabina)
    public static float fov = 58f;
    public static float hora = 20.4f;
    public static int semilla = 5;
    public static int cuantosSuelo = 90, cuantosAire = 44;
    public static float fase = 0.21f;                                     // zancada de la carrera
    public static Vector3 apunta = new Vector3(0f, 0.42f, -1f);           // direccion del brazo (lateral, arriba, -adelante)
    // la jauria: de 'hordaCerca' a 'hordaLejos' detras del nino, y en profundidad de 'fondoCerca' (hacia la camara, negativo) a 'fondoLejos'
    public static float hordaCerca = 0.5f, hordaLejos = 5.5f, fondoCerca = 0.9f, fondoLejos = 8f;
    public static Vector2 alturaAire = new Vector2(1.9f, 6.0f);
    public static float luzVerde = 46f, luzVerdeAncha = 12f, luzCalida = 110f, luzFria = 75f;
    public static float inclina = 5f;                                    // cuanto se echa hacia delante
    public static bool tapar = true;                                      // cilindro oscuro dentro de la cabina: no se ve su interior

    static Transform raizHorda;
    static readonly List<GameObject> ocultos = new List<GameObject>();

    [MenuItem("Herramientas/Portada/Montar y fotografiar (4K)")]
    static void Menu()
    {
        if (!EditorApplication.isPlaying) { Debug.LogError("[Portada] Dale Play a la escena del juego primero."); return; }
        Montar();
        // la piel de los modelos se actualiza al final del cuadro: la foto va un cuadro despues
        EditorApplication.delayCall += () => EditorApplication.delayCall += () => Debug.Log("[Portada] " + Fotografiar(2160, 3840, "Docs/Portada/huida_base.png"));
    }

    static Vector3 C => MaquinaCrecimiento.Instancia.transform.position;
    static Vector3 Atras => MaquinaCrecimiento.Instancia.transform.forward;       // de la cabina hacia el nino
    static Vector3 Der => Vector3.Cross(Vector3.up, -Atras).normalized;            // la derecha del nino (corre hacia -Atras)

    static Vector3 Local(Vector3 J, Vector3 l) { return J + Der * l.x + Vector3.up * l.y + Atras * l.z; }

    // ================================================================== montaje
    public static string Montar()
    {
        var maq = MaquinaCrecimiento.Instancia;
        var pc = Object.FindAnyObjectByType<PlayerController>();
        if (maq == null || pc == null) return "falta la cabina o el jugador";
        Random.InitState(semilla);
        Time.timeScale = 1f;

        Partida.Dif = Dificultad.Pacifico;
        ModeloVivo.SiempreVisible = true;       // los modelos buenos se ven aunque la camara del jugador este lejos
        Ajustes.Trailer = true; Ajustes.Aplicar();
        maq.Restaurar(MaquinaCrecimiento.Necesarias);
        var dn = DayNightCycle.Instance;
        if (dn != null) { dn.hora = hora; dn.pausado = true; dn.AplicarAhora(); }
        // sin desenfoque automatico: en la portada el foco lo pone la composicion
        foreach (var v in Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsInactive.Exclude))
            if (v.profile != null && v.profile.TryGet<DepthOfField>(out var dof)) dof.active = false;
        var final = Object.FindAnyObjectByType<FinalJuego>(); if (final != null) final.enabled = false;      // que no arranque la cinematica

        if (FloorItemPromptManager.Instance != null) FloorItemPromptManager.Instance.gameObject.SetActive(false);
        foreach (var cv in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude)) if (cv.renderMode == RenderMode.WorldSpace) cv.enabled = false;
        // (si ya se monto antes, ANIMALES quedo apagado: hay que encenderlo para volver a sacar los moldes)
        foreach (var r in pc.gameObject.scene.GetRootGameObjects()) if (r.name == "ANIMALES") r.SetActive(true);
        var animales = GameObject.Find("ANIMALES");

        Vector3 J = C + Atras * distanciaNino;
        J.y = Piso(J);
        Despejar(J);

        // ---- el nino: corriendo hacia la cabina, inclinado, con el brazo derecho (el que ve la camara) estirado
        var cc = pc.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        pc.enabled = false; Controles.Bloqueado = true;
        pc.transform.SetPositionAndRotation(J + Vector3.up * 0.02f, Quaternion.LookRotation(-Atras));
        var an = pc.GetComponentInChildren<Animator>();
        if (an != null)
        {
            an.enabled = true;
            an.SetBool("IsGrounded", true); an.SetBool("IsCrouching", false); an.SetFloat("Speed", 8f);
            for (int i = 0; i < 30; i++) an.Update(0.05f);         // entra en la carrera
            an.Update(fase);                                        // elige la zancada
            an.enabled = false;                                     // congelado
        }
        Posar(pc.transform);

        // ---- la jauria
        if (raizHorda != null) Object.Destroy(raizHorda.gameObject);
        raizHorda = new GameObject("HordaPortada").transform;
        var moldes = Moldes();
        if (animales != null) animales.SetActive(false);
        CrearHorda(moldes, pc.transform.position);
        Tapar();
        Luces(pc.transform);
        Physics.SyncTransforms();
        Time.timeScale = 0f;                                        // el instante congelado
        return "montado: " + (raizHorda.childCount) + " bichos, tipos: " + string.Join(",", moldes.Select(m => m.tipo));
    }

    /// <summary>Altura del suelo en un punto (la plataforma de la cabina esta mas alta que el piso del salon).</summary>
    static float Piso(Vector3 p)
    {
        float mejor = ZonaJuego.alturaPiso;
        foreach (var h in Physics.RaycastAll(new Vector3(p.x, 9f, p.z), Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (h.normal.y < 0.6f || h.collider.GetComponentInParent<PlayerController>() != null) continue;
            if (h.point.y > mejor && h.point.y < 3f) mejor = h.point.y;
        }
        return mejor;
    }

    static Transform Hueso(Transform raiz, string nombre)
    {
        foreach (var t in raiz.GetComponentsInChildren<Transform>()) if (t.name == nombre) return t;
        return null;
    }

    static void Apuntar(Transform hueso, Transform hijo, Vector3 dir)
    {
        if (hueso == null || hijo == null) return;
        Vector3 ahora = (hijo.position - hueso.position).normalized;
        hueso.rotation = Quaternion.FromToRotation(ahora, dir.normalized) * hueso.rotation;
    }

    static void Posar(Transform nino)
    {
        Vector3 adelante = nino.forward, der = nino.right;
        var columna = Hueso(nino, "mixamorig:Spine"); var cabeza = Hueso(nino, "mixamorig:Head");
        if (columna != null) columna.rotation = Quaternion.AngleAxis(inclina, der) * columna.rotation;            // se lanza hacia delante
        var brazo = Hueso(nino, "mixamorig:RightArm"); var ante = Hueso(nino, "mixamorig:RightForeArm"); var mano = Hueso(nino, "mixamorig:RightHand");
        Vector3 dir = (adelante * -apunta.z + Vector3.up * apunta.y + der * apunta.x).normalized;
        Apuntar(brazo, ante, dir);
        Apuntar(ante, mano, dir);
        Apuntar(mano, Hueso(nino, "mixamorig:RightHandMiddle1"), dir);
        // dedos abiertos, estirados hacia la luz
        if (mano != null)
            foreach (var t in mano.GetComponentsInChildren<Transform>())
                if (t != mano && t.childCount > 0 && !t.name.Contains("Thumb")) Apuntar(t, t.GetChild(0), dir);
        if (cabeza != null) cabeza.rotation = Quaternion.AngleAxis(-inclina - 6f, der) * cabeza.rotation;              // mira a la luz
        // el otro brazo, hacia atras (braceo)
        Apuntar(Hueso(nino, "mixamorig:LeftArm"), Hueso(nino, "mixamorig:LeftForeArm"), (-adelante * 0.85f + Vector3.down * 0.5f - der * 0.2f).normalized);
    }

    /// <summary>Punta de los dedos de la mano que se estira (para la luz y para la composicion).</summary>
    public static Vector3 PuntaMano()
    {
        var pc = Object.FindAnyObjectByType<PlayerController>();
        var mano = Hueso(pc.transform, "mixamorig:RightHand");
        if (mano == null) return pc.transform.position + Vector3.up * 1.5f;
        Vector3 p = mano.position;
        foreach (var t in mano.GetComponentsInChildren<Transform>())
            if (Vector3.Dot(t.position - mano.position, pc.transform.forward) > Vector3.Dot(p - mano.position, pc.transform.forward)) p = t.position;
        return p;
    }

    static void Despejar(Vector3 J)
    {
        foreach (var g in ocultos) if (g != null) g.SetActive(true);
        ocultos.Clear();
        var dec = GameObject.Find("DECAY_ROOT");
        if (dec != null)
            foreach (var r in dec.GetComponentsInChildren<Renderer>())
            {
                Transform t = r.transform; while (t.parent != null && t.parent != dec.transform) t = t.parent;
                string grupo = t.name;
                if (grupo != "Furniture" && grupo != "Planks" && grupo != "Trash" && grupo != "Fill" && grupo != "Vegetation") continue;
                if (r.name == "FloorPatch") continue;
                Vector3 d = r.bounds.center - J; d.y = 0f;
                float radio = (grupo == "Vegetation" || grupo == "Fill") && r.bounds.size.y < 5f ? 16f : 50f;
                if (d.magnitude < radio && r.gameObject.activeSelf) { r.gameObject.SetActive(false); ocultos.Add(r.gameObject); }
            }
        foreach (var wi in Object.FindObjectsByType<WorldItem>(FindObjectsInactive.Exclude))
            if ((wi.transform.position - J).magnitude < 70f) { wi.gameObject.SetActive(false); ocultos.Add(wi.gameObject); }
        var fog = GameObject.Find("Fogata"); if (fog != null) { fog.SetActive(false); ocultos.Add(fog); }
        var consola = MaquinaCrecimiento.Instancia.transform.Find("Consola"); if (consola != null) { consola.gameObject.SetActive(false); ocultos.Add(consola.gameObject); }
    }

    /// <summary>Un cilindro oscuro por dentro del vidrio: desde fuera la cabina se ve cerrada, solo sale su luz.</summary>
    static void Tapar()
    {
        var viejo = GameObject.Find("TapaPortada"); if (viejo != null) Object.DestroyImmediate(viejo);
        if (!tapar) return;
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "TapaPortada";
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.position = C + Vector3.up * 19f;
        go.transform.localScale = new Vector3(25.2f, 19f, 25.2f);
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", new Color(0.035f, 0.05f, 0.06f)); m.SetFloat("_Smoothness", 0.55f); m.SetFloat("_Metallic", 0.6f);
        go.GetComponent<Renderer>().sharedMaterial = m;
    }

    // ================================================================== la jauria
    class Molde { public GameObject go; public bool vuela; public float tam; public float alto; public string tipo; }

    static int Vertices(GameObject go)
    {
        int n = 0;
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled) continue;
            var sk = r as SkinnedMeshRenderer; var mf = r.GetComponent<MeshFilter>();
            var me = sk != null ? sk.sharedMesh : mf != null ? mf.sharedMesh : null;
            if (me != null) n += me.vertexCount;
        }
        return n;
    }

    /// <summary>
    /// Un molde por tipo de bicho. De cada tipo se elige el ejemplar con mas vertices a la vista: los modelos
    /// buenos (los de Sketchfab que pone ModeloVivo) tienen miles, los muñecos provisionales unas decenas.
    /// </summary>
    static List<Molde> Moldes()
    {
        var mejor = new Dictionary<string, Molde>();
        var verts = new Dictionary<string, int>();
        foreach (var rh in Object.FindObjectsByType<RatHealth>(FindObjectsInactive.Exclude))
        {
            var ai = rh.GetComponent<CreatureAI>();
            string tipo = null; bool vuela = false;
            if (ai != null)
            {
                tipo = ai.kind.ToString(); vuela = ai.kind == CreatureAI.Kind.Butterfly;
                // abejas y hormigas: mejor las de la colmena y el hormiguero
                if (ai.kind == CreatureAI.Kind.Worm || ai.kind == CreatureAI.Kind.Bee || ai.kind == CreatureAI.Kind.Ants || ai.kind == CreatureAI.Kind.Caterpillar) tipo = null;
            }
            else if (rh.GetComponent<SpiderAI>() != null) tipo = "Arana";
            else if (rh.name.StartsWith("Jardin_Rat")) tipo = "Rata";
            else if (rh.name.StartsWith("Soldado_")) tipo = "Soldado";
            else if (rh.name.StartsWith("Obrera_") && rh.transform.root.name == "HORMIGUERO") tipo = "Obrera";
            else if (rh.name.StartsWith("GuardiaReal_") || rh.name.StartsWith("GuardiaEntrada_")) { tipo = "Guardia"; vuela = true; }
            else if (rh.name.StartsWith("Forrajera_")) { tipo = "Forrajera"; vuela = true; }
            if (tipo == null) continue;
            var rs = rh.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) continue;
            int v = Vertices(rh.gameObject);
            if (verts.TryGetValue(tipo, out int ya) && ya >= v) continue;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            verts[tipo] = v;
            mejor[tipo] = new Molde { go = rh.gameObject, vuela = vuela, tam = Mathf.Max(b.size.x, b.size.z), alto = rh.transform.position.y - b.min.y, tipo = tipo + ":" + v };
        }
        // sin modelo bueno (menos de mil vertices) no entra: son muñecos de esferas
        return mejor.Where(kv => verts[kv.Key] >= 1000).Select(kv => kv.Value).ToList();
    }

    static GameObject Copia(Molde m, Vector3 pos, Quaternion rot)
    {
        bool activo = m.go.activeSelf;
        m.go.SetActive(false);
        var c = Object.Instantiate(m.go, pos, rot, raizHorda);
        m.go.SetActive(activo);
        // solo queda el cuerpo: sin cerebro, sin vida, sin choques (nadie se mueve ni se duerme)
        foreach (var mb in c.GetComponentsInChildren<MonoBehaviour>(true))
        {
            string n = mb.GetType().Name;
            if (n == "ModeloVivo" || mb is UnityEngine.UI.Graphic) continue;
            Object.DestroyImmediate(mb);
        }
        foreach (var col in c.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);
        foreach (var rb in c.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(rb);
        foreach (var au in c.GetComponentsInChildren<AudioSource>(true)) Object.DestroyImmediate(au);
        foreach (var cv in c.GetComponentsInChildren<Canvas>(true)) cv.gameObject.SetActive(false);
        c.SetActive(true);
        foreach (var mv in c.GetComponentsInChildren<ModeloVivo>()) mv.paseoForzado = 1f;      // en plena carrera
        foreach (var an in c.GetComponentsInChildren<Animator>()) an.Update(Random.Range(0.05f, 1.2f));
        return c;
    }

    static void CrearHorda(List<Molde> moldes, Vector3 J)
    {
        var suelo = moldes.Where(m => !m.vuela).ToList();
        var aire = moldes.Where(m => m.vuela).ToList();
        var puestos = new List<Vector3>();      // x, z, radio
        puestos.Add(new Vector3(J.x, J.z, 1.0f));
        Vector3 haciaCabina = -Atras;

        // por el suelo: todos corren en la misma direccion que el nino, detras de el, repartidos en profundidad
        for (int i = 0; i < cuantosSuelo && suelo.Count > 0; i++)
        {
            var m = i < suelo.Count * 2 ? suelo[i % suelo.Count] : suelo[Random.Range(0, suelo.Count)];      // al menos dos de cada tipo
            for (int intento = 0; intento < 40; intento++)
            {
                float d = Mathf.Lerp(hordaCerca, hordaLejos, Mathf.Pow(Random.value, 1.25f));
                float s = Random.Range(fondoCerca, fondoLejos);
                // los grandes (ratas) al fondo, que no tapen
                if (m.tam > 7f && s < 3f) continue;
                Vector3 p = J + Atras * (d + m.tam * 0.35f) - Der * s; p.y = Piso(p);
                float radio = m.tam * 0.27f;
                bool choca = false;
                foreach (var q in puestos) if (new Vector2(q.x - p.x, q.y - p.z).magnitude < q.z + radio) { choca = true; break; }
                if (choca) continue;
                bool salta = Random.value < 0.28f;
                float alto = m.alto + (salta ? Random.Range(0.4f, 1.8f) : 0f);
                Vector3 mira = (haciaCabina * 3f + (J - p).normalized).normalized; mira.y = 0f;
                var rot = Quaternion.LookRotation(mira) * Quaternion.Euler(salta ? Random.Range(-34f, -14f) : Random.Range(-7f, 3f), Random.Range(-14f, 14f), Random.Range(-8f, 8f));
                Copia(m, p + Vector3.up * alto, rot);
                puestos.Add(new Vector3(p.x, p.z, radio));
                break;
            }
        }
        // por el aire: abejas y mariposas en picado hacia el
        for (int i = 0; i < cuantosAire && aire.Count > 0; i++)
        {
            var m = aire[i % aire.Count];
            float d = Mathf.Lerp(hordaCerca + 0.4f, hordaLejos, Mathf.Pow(Random.value, 1.1f));
            float s = Random.Range(fondoCerca * 0.5f, fondoLejos);
            float y = Mathf.Lerp(alturaAire.x, alturaAire.y, Random.value) + d * Random.Range(0f, 0.25f);
            Vector3 p = J + Atras * d - Der * s + Vector3.up * y;
            Vector3 mira = (haciaCabina * 2f + ((J + Vector3.up * 1.5f) - p).normalized).normalized;
            Copia(m, p, Quaternion.LookRotation(mira) * Quaternion.Euler(Random.Range(-8f, 12f), Random.Range(-12f, 12f), Random.Range(-16f, 16f)));
        }
    }

    // ================================================================== luces
    static void Luces(Transform nino)
    {
        var viejo = GameObject.Find("LucesPortada"); if (viejo != null) Object.DestroyImmediate(viejo);
        var raiz = new GameObject("LucesPortada").transform;
        Vector3 J = nino.position;
        // la luz verde de la cabina: le da de frente al nino y recorta a los bichos que le pisan los talones
        Luz(raiz, "Verde", Local(J, new Vector3(1.2f, 2.2f, -3.2f)), new Color(0.3f, 1f, 0.55f), 14f, luzVerde);
        Luz(raiz, "VerdeAncha", Local(J, new Vector3(-2f, 6f, -5f)), new Color(0.3f, 1f, 0.55f), 40f, luzVerdeAncha);
        // contraluz calido detras de la jauria y relleno frio del lado de la camara, para leer las siluetas
        Luz(raiz, "Calida", Local(J, new Vector3(-4f, 4f, 9f)), new Color(1f, 0.55f, 0.25f), 26f, luzCalida);
        Luz(raiz, "Fria", Local(J, new Vector3(7f, 4f, 3f)), new Color(0.5f, 0.68f, 1f), 26f, luzFria);
    }

    static void Luz(Transform raiz, string n, Vector3 p, Color c, float alcance, float fuerza)
    {
        var go = new GameObject(n); go.transform.SetParent(raiz, false); go.transform.position = p;
        var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.range = alcance; l.intensity = fuerza; l.shadows = LightShadows.None;
    }

    // ================================================================== foto
    public static string Fotografiar(int w, int h, string ruta)
    {
        var pc = Object.FindAnyObjectByType<PlayerController>();
        var main = Camera.main;
        if (pc == null || main == null) return "sin jugador o camara";
        Vector3 J = pc.transform.position;
        var go = new GameObject("CamPortada");
        var cam = go.AddComponent<Camera>(); cam.CopyFrom(main);
        var d = go.AddComponent<UniversalAdditionalCameraData>();
        d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; d.antialiasingQuality = AntialiasingQuality.High; d.renderShadows = true;
        Vector3 pos = Local(J, camLocal), mira = Local(J, miraLocal);
        go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(mira - pos));
        cam.fieldOfView = fov; cam.nearClipPlane = 0.1f;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = w > 1500 ? 8 : 4 };
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        RenderTexture.active = null;
        Directory.CreateDirectory(Path.GetDirectoryName(ruta));
        File.WriteAllBytes(ruta, tex.EncodeToPNG());
        // donde caen en la imagen la mano, la cabeza y el borde de la cabina (para pintar el haz de luz al componer)
        Vector3 vm = cam.WorldToViewportPoint(PuntaMano());
        Vector3 vp = cam.WorldToViewportPoint(C + Atras * 13.2f + Vector3.up * (J.y + 6f));
        var cabeza = Hueso(pc.transform, "mixamorig:Head");
        Vector3 vc = cam.WorldToViewportPoint(cabeza != null ? cabeza.position : J + Vector3.up * 1.8f);
        Vector3 vs = cam.WorldToViewportPoint(J);
        string datos = "{\"mano\": [" + N(vm.x) + ", " + N(1f - vm.y) + "], \"puerta\": [" + N(vp.x) + ", " + N(1f - vp.y) + "], \"cabeza\": [" + N(vc.x) + ", " + N(1f - vc.y) + "], \"pies\": [" + N(vs.x) + ", " + N(1f - vs.y) + "]}";
        File.WriteAllText(Path.ChangeExtension(ruta, null) + "_datos.json", datos);
        cam.targetTexture = null;
        Object.DestroyImmediate(go); Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
        return ruta + " " + datos;
    }

    static string N(float v) { return v.ToString("F4", System.Globalization.CultureInfo.InvariantCulture); }
}
