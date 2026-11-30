using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// El salon de hace 50 años. Al encogerse, el jugador viajo 50 años al futuro (por eso el salon esta en ruinas);
/// al volver a su tamaño regresa a su epoca. Durante el destello blanco del final, FinalJuego llama a Aplicar():
///  - se esconde toda la ruina (plantas, basura, techo roto, fogata, bichos, Hamsterlandia, objetos del suelo)
///  - el salon recupera pintura, piso, vidrios y metal limpios
///  - aparece "Contenido": techo con lamparas, pupitres en filas, libreros al fondo, mesa de ciencias...
///  - afuera queda un jardin cuidado (pasto y pocos arboles) y la luz de un dia claro
/// Nada de esto se guarda: al recargar la escena todo vuelve a la ruina.
/// Lo genera Herramientas > Final > Construir salon restaurado (SalonFinalBuilder).
/// </summary>
public class SalonRestaurado : MonoBehaviour
{
    public static SalonRestaurado Instancia { get; private set; }
    public static bool Aplicado { get; private set; }

    [Header("Lo que aparece")]
    public GameObject contenido;

    [Header("Materiales limpios del salon")]
    public Material pared;
    public Material paredDetalle;
    public Material piso;
    public Material vidrio;
    public Material metal;

    [Header("El jardin de antes: pasto en vez de tierra y hojarasca")]
    public Texture pasto;
    public Texture pastoNormal;
    public Texture pastoB;
    public Texture pastoBNormal;
    public Color tintePasto = new Color(0.82f, 0.95f, 0.7f);
    public Color tinteLejos = new Color(0.8f, 1f, 0.72f);

    [Header("Luz de un dia claro")]
    public float hora = 9.6f;
    [Tooltip("Rumbo del sol: entra por las ventanas de la izquierda y dibuja los marcos en el piso")]
    public float azimut = 80f;
    public Color ambienteCielo = new Color(0.9f, 0.92f, 0.95f);
    public Color ambienteEcuador = new Color(0.78f, 0.76f, 0.72f);
    public Color ambienteSuelo = new Color(0.5f, 0.46f, 0.4f);
    public Color niebla = new Color(0.72f, 0.82f, 0.92f);
    public float densidadNiebla = 0.0007f;
    public float reflejos = 0.35f;
    public float intensidadSol = 2.6f;
    public float distanciaSombras = 190f;

    // raices de la escena que se quedan tal cual (el resto, si se ve, se esconde)
    static readonly HashSet<string> seQuedan = new HashSet<string>
    {
        "class", "Jugador", "EXTERIOR", "MAQUINA", "ARBOL_COLMENA", "HORMIGUERO", "CLOACA", "SALON_RESTAURADO",
    };

    // del arbol de la colmena solo se queda el arbol
    static readonly string[] fueraDelArbol = { "Abejas", "Larvas", "ReinaAbeja", "Enjambre", "ZumbidoExterior", "ZumbidoInterior" };

    // el jardin de antes: pasto corto, treboles, alguna flor y pocos arboles (nada de maleza, ortigas ni troncos caidos)
    static readonly Dictionary<string, float> jardinCuidado = new Dictionary<string, float>
    {
        { "Pasto", 1f }, { "Trebol", 0.6f }, { "DienteDeLeon", 0.25f }, { "Gazania", 0.2f },
        { "Arbusto", 0.5f }, { "Abeto", 0.7f },
    };

    UniversalRenderPipelineAsset assetTocado;
    float sombraOriginal;
    float siguienteBarrido;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() { Instancia = null; Aplicado = false; VegetacionExterior.soloEstos = null; }

    void Awake()
    {
        Instancia = this;
        if (contenido != null) contenido.SetActive(false);
    }

    void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
        if (!Aplicado) return;
        Aplicado = false;
        VegetacionExterior.Filtrar(null);
        if (assetTocado != null) { assetTocado.shadowDistance = sombraOriginal; assetTocado = null; }
    }

    /// <summary>Cambia la ruina por el salon de hace 50 años. Se llama con la pantalla en blanco.</summary>
    public void Aplicar()
    {
        if (Aplicado) return;
        Aplicado = true;

        EsconderRuina();
        LimpiarSalon();
        if (contenido != null) contenido.SetActive(true);
        VegetacionExterior.Filtrar(jardinCuidado);
        Jardin();
        DiaClaro();

        var a = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (a != null && a.shadowDistance < distanciaSombras)
        {   // el jugador ya es grande y la camara ve el salon entero: las sombras tienen que llegar al fondo
            assetTocado = a; sombraOriginal = a.shadowDistance; a.shadowDistance = distanciaSombras;
        }
    }

    void EsconderRuina()
    {
        foreach (var r in gameObject.scene.GetRootGameObjects())
        {
            if (seQuedan.Contains(r.name) || !r.activeSelf) continue;
            if (r.GetComponentInChildren<Renderer>() == null && r.GetComponentInChildren<Light>() == null) continue;
            if (r.GetComponentInChildren<Camera>() != null || r.GetComponent<DayNightCycle>() != null) continue;
            if (r.GetComponentInChildren<Light>() != null && r.GetComponentInChildren<Renderer>() == null)
            {   // el sol y la luna se quedan; las demas luces sueltas, fuera
                var l = r.GetComponentInChildren<Light>();
                if (l.type == LightType.Directional) continue;
            }
            r.SetActive(false);
        }
        var arbol = GameObject.Find("ARBOL_COLMENA");
        if (arbol != null)
            foreach (var n in fueraDelArbol) { var t = arbol.transform.Find(n); if (t != null) t.gameObject.SetActive(false); }
        // la fogata y las antorchas se apagan con su objeto; las luciernagas son de noche
        var luc = FindAnyObjectByType<FireflySwarm>();
        if (luc != null) luc.gameObject.SetActive(false);
    }

    void LimpiarSalon()
    {
        var cls = GameObject.Find("class");
        if (cls == null) return;
        foreach (var r in cls.GetComponentsInChildren<Renderer>(true))
        {
            // las lamparas viejas (una colgaba torcida) las sustituyen las del techo nuevo
            if (r.name == "Light" || r.name == "Light (1)" || r.name == "Cube") { r.enabled = false; continue; }
            var ms = r.sharedMaterials;
            if (r.name == "Room")
            {
                if (ms.Length > 0 && pared != null) ms[0] = pared;
                if (ms.Length > 1 && paredDetalle != null) ms[1] = paredDetalle;
                if (ms.Length > 2 && piso != null) ms[2] = piso;
            }
            else
                for (int i = 0; i < ms.Length; i++)
                {
                    if (ms[i] == null) continue;
                    string n = ms[i].name;
                    if (n.StartsWith("Decay_Glass") && vidrio != null) ms[i] = vidrio;
                    else if (n.StartsWith("Decay_RustMetal") && metal != null) ms[i] = metal;
                }
            r.sharedMaterials = ms;
        }
    }

    // el suelo de afuera: copias de los materiales (los originales no se tocan) con pasto en lugar de tierra
    void Jardin()
    {
        var ext = GameObject.Find("EXTERIOR");
        if (ext == null) return;
        var suelo = ext.transform.Find("Suelo");
        var rs = suelo != null ? suelo.GetComponent<Renderer>() : null;
        if (rs != null && rs.sharedMaterial != null)
        {
            var m = rs.material;
            if (pasto != null && m.HasProperty("_CapaA")) m.SetTexture("_CapaA", pasto);
            if (pastoNormal != null && m.HasProperty("_NormalA")) m.SetTexture("_NormalA", pastoNormal);
            if (pastoB != null && m.HasProperty("_CapaB")) m.SetTexture("_CapaB", pastoB);
            if (pastoBNormal != null && m.HasProperty("_NormalB")) m.SetTexture("_NormalB", pastoBNormal);
            if (m.HasProperty("_ColorA")) m.SetColor("_ColorA", tintePasto);
            if (m.HasProperty("_ColorB")) m.SetColor("_ColorB", tintePasto);
        }
        var lejos = ext.transform.Find("SueloLejano");
        var rl = lejos != null ? lejos.GetComponent<Renderer>() : null;
        if (rl != null && rl.sharedMaterial != null && rl.sharedMaterial.HasProperty("_BaseColor")) rl.material.SetColor("_BaseColor", tinteLejos);
    }

    void DiaClaro()
    {
        RenderSettings.fog = true;
        var dn = DayNightCycle.Instance;
        if (dn == null) return;
        dn.azimut = azimut;
        dn.ambienteCieloDia = ambienteCielo; dn.ambienteEcuadorDia = ambienteEcuador; dn.ambienteSueloDia = ambienteSuelo;
        dn.nieblaDia = niebla; dn.densidadNieblaDia = densidadNiebla; dn.reflejosDia = reflejos;
        dn.intensidadSol = intensidadSol;
        dn.hora = hora; dn.pausado = true;
        dn.AplicarAhora();
    }

    void Update()
    {
        if (!Aplicado || Time.unscaledTime < siguienteBarrido) return;
        siguienteBarrido = Time.unscaledTime + 0.5f;
        // por si algun gestor hace aparecer un bicho o un objeto mientras dura la cinematica
        foreach (var r in gameObject.scene.GetRootGameObjects())
        {
            if (!r.activeSelf || seQuedan.Contains(r.name)) continue;
            if (r.GetComponent<RatHealth>() != null || r.GetComponent<WorldItem>() != null) r.SetActive(false);
        }
    }
}
