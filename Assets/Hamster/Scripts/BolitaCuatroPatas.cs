using UnityEngine;

/// <summary>
/// Pone a Bolita a cuatro patas. El modelo de Sketchfab es un hamster bipedo (esqueleto tipo mixamo) con una
/// animacion de andar erguido; aqui se apaga esa animacion y se posa el esqueleto por codigo: el tronco se
/// tumba hacia delante, los brazos bajan y hacen de patas delanteras, la cabeza se levanta para mirar al
/// frente y las cuatro patas galopan segun lo que avanza (delanteras y traseras a contratiempo).
/// Tambien corrige que el modelo flotara: lo apoya en el suelo.
/// Se pone solo en el objeto de Bolita al cargar la escena y espera a que ModeloVivo cree el modelo.
/// </summary>
public class BolitaCuatroPatas : MonoBehaviour
{
    [Header("Postura")]
    public float tumbado = 80f;          // grados que se tumba el tronco hacia delante
    public float cabezaArriba = 62f;     // grados que se levanta la cabeza para mirar al frente
    public float altura = 0f;            // ajuste de altura de la cadera (unidades de mundo)
    public float adelante = 0f;          // desplazamiento a lo largo del cuerpo (unidades de mundo)
    public float baseModelo = 0.2f;      // altura local del modelo: antes flotaba a ~2 u del suelo
    public float caderaBaja = 0.55f;     // cuanto baja la cadera al tumbarse (fraccion de su altura erguido)
    [HideInInspector] public float pruebaRitmo = -1f, pruebaFase;   // para posar a mano desde herramientas
    public float brazoAbajo = 78f;       // cuanto bajan los brazos desde la pose en cruz
    public float brazoDelante = 18f;     // cuanto se adelantan las patas delanteras
    [Header("Galope")]
    public float zancada = 34f;          // grados de vaiven de las patas
    public float pasosPorUnidad = 0.42f; // ciclos de galope por unidad recorrida
    public float botes = 0.22f;          // sube y baja del cuerpo

    Bolita bolita;
    Transform modelo;                    // hijo de "ModeloVivo" que lleva el Animator
    SkinnedMeshRenderer piel;
    Transform[] huesos; Quaternion[] reposo; Vector3[] reposoPos;   // pose de reposo, en el espacio del modelo
    int iCadera = -1, iCuello = -1, iCabeza = -1, iBrazoI = -1, iBrazoD = -1, iAnteI = -1, iAnteD = -1,
        iMusloI = -1, iMusloD = -1, iPiernaI = -1, iPiernaD = -1;
    Vector3 posAntes; float fase, ritmo;
    bool listo;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Poner()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (e, m) => Buscar();
        Buscar();
    }

    static void Buscar()
    {
        foreach (var b in FindObjectsByType<Bolita>(FindObjectsInactive.Include))
            if (b.GetComponent<BolitaCuatroPatas>() == null) b.gameObject.AddComponent<BolitaCuatroPatas>();
    }

    void Awake() { bolita = GetComponent<Bolita>(); }

    int Hueso(string trozo, string excluye = null)
    {
        for (int i = 0; i < huesos.Length; i++)
        {
            string n = huesos[i].name;
            if (n.Contains(trozo) && (excluye == null || !n.Contains(excluye)) && !n.Contains("_end")) return i;
        }
        return -1;
    }

    bool Preparar()
    {
        Transform mv = null;
        foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == "ModeloVivo") { mv = t; break; }
        if (mv == null || mv.childCount == 0) return false;
        modelo = mv.GetChild(0);
        // la malla del cuerpo es la que tiene mas huesos (el glb trae un segundo hamster pequeno oculto)
        foreach (var s in modelo.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            if (s.gameObject.activeInHierarchy && (piel == null || s.bones.Length > piel.bones.Length)) piel = s;
        if (piel == null || piel.sharedMesh == null) return false;
        var an = modelo.GetComponentInChildren<Animator>();
        if (an != null) an.enabled = false;             // adios al andar erguido

        huesos = piel.bones;
        var bind = piel.sharedMesh.bindposes;
        reposo = new Quaternion[huesos.Length]; reposoPos = new Vector3[huesos.Length];
        // pose de reposo (la de enlace de la malla), expresada en el espacio del modelo
        Matrix4x4 aModelo = modelo.worldToLocalMatrix * piel.transform.localToWorldMatrix;
        for (int i = 0; i < huesos.Length && i < bind.Length; i++)
        {
            Matrix4x4 m = aModelo * bind[i].inverse;
            reposo[i] = Quaternion.LookRotation(m.GetColumn(2), m.GetColumn(1));
            reposoPos[i] = m.GetColumn(3);
        }
        iCadera = Hueso("Hips"); iCuello = Hueso("Neck"); iCabeza = Hueso("Head_", "HeadTop");
        iBrazoI = Hueso("LeftShoulder.001"); iBrazoD = Hueso("RightShoulder.001");
        iAnteI = Hueso("LeftShoulder.002"); iAnteD = Hueso("RightShoulder.002");
        iMusloI = Hueso("LeftUpLeg"); iMusloD = Hueso("RightUpLeg");
        iPiernaI = Hueso("LeftLeg"); iPiernaD = Hueso("RightLeg");
        if (iCadera < 0 || iBrazoI < 0 || iBrazoD < 0 || iMusloI < 0 || iMusloD < 0) { enabled = false; return false; }
        var lp = modelo.localPosition; lp.y = baseModelo; modelo.localPosition = lp;
        posAntes = transform.position;
        return true;
    }

    /// <summary>Gira un hueso respecto a su reposo con una rotacion dada en el espacio del modelo.</summary>
    void Posar(int i, Quaternion q) { if (i >= 0) huesos[i].rotation = modelo.rotation * q * reposo[i]; }

    void LateUpdate()
    {
        if (!listo) { listo = Preparar(); if (!listo) return; }
        if (modelo == null) return;

        // galope: avanza con lo que recorre de verdad
        Vector3 p = transform.position; Vector3 dv = p - posAntes; dv.y = 0f; posAntes = p;
        float paso = dv.magnitude;
        float vel = Time.deltaTime > 0f ? paso / Time.deltaTime : 0f;
        ritmo = Mathf.Lerp(ritmo, Mathf.Clamp01(vel / 2.5f), Mathf.Clamp01(Time.deltaTime * 6f));
        fase += paso * pasosPorUnidad * Mathf.PI * 2f;
        if (pruebaRitmo >= 0f) { ritmo = pruebaRitmo; fase = pruebaFase; }
        float s = Mathf.Sin(fase), c = Mathf.Cos(fase);

        // todo a reposo y luego la postura (los huesos van de padres a hijos en la lista)
        for (int i = 0; i < huesos.Length; i++)
            huesos[i].SetPositionAndRotation(modelo.TransformPoint(reposoPos[i]), modelo.rotation * reposo[i]);

        Vector3 X = Vector3.right, Z = Vector3.forward;
        float bote = Mathf.Abs(s) * botes * ritmo;
        float cabeceo = c * 5f * ritmo;
        Quaternion tronco = Quaternion.AngleAxis(tumbado + cabeceo, X);
        // la cadera es el pivote: se tumba el tronco entero y se apoya en el suelo
        Vector3 cadera = reposoPos[iCadera];
        huesos[iCadera].position = modelo.TransformPoint(new Vector3(cadera.x, cadera.y * caderaBaja, cadera.z))
                                   + modelo.up * (altura + bote) + modelo.forward * adelante;
        Posar(iCadera, tronco);
        // patas traseras: siguen verticales y dan zancadas
        float zt = s * zancada * ritmo;
        Posar(iMusloI, Quaternion.AngleAxis(zt, X)); Posar(iMusloD, Quaternion.AngleAxis(zt * 0.85f - 6f * ritmo, X));
        Posar(iPiernaI, Quaternion.AngleAxis(zt * 0.5f + 12f * ritmo, X)); Posar(iPiernaD, Quaternion.AngleAxis(zt * 0.45f + 12f * ritmo, X));
        // patas delanteras (los brazos): bajan desde la cruz y van a contratiempo
        float zd = -s * zancada * ritmo;
        Quaternion bi = Quaternion.AngleAxis(zd - brazoDelante, X) * Quaternion.AngleAxis(brazoAbajo, Z);
        Quaternion bd = Quaternion.AngleAxis(zd * 0.85f - brazoDelante + 6f * ritmo, X) * Quaternion.AngleAxis(-brazoAbajo, Z);
        Posar(iBrazoI, bi); Posar(iBrazoD, bd);
        Posar(iAnteI, Quaternion.AngleAxis(zd * 0.4f - brazoDelante * 0.5f, X) * Quaternion.AngleAxis(brazoAbajo + 8f, Z));
        Posar(iAnteD, Quaternion.AngleAxis(zd * 0.4f - brazoDelante * 0.5f, X) * Quaternion.AngleAxis(-brazoAbajo - 8f, Z));
        // cuello y cabeza: se levantan para mirar al frente
        Posar(iCuello, Quaternion.AngleAxis(tumbado - cabezaArriba * 0.55f, X));
        Posar(iCabeza, Quaternion.AngleAxis(tumbado - cabezaArriba - cabeceo, X));
    }
}
