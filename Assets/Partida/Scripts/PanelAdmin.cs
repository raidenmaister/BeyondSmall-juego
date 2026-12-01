using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// Panel de pruebas: F1 lo abre y lo cierra en cualquier momento de la partida (lo crea GestorPartida).
///   IR A      te lleva a cada zona: la cabina, el salon, la fogata, la salida, las entradas del hormiguero, del
///             arbol y de la alcantarilla, y directo a los cuatro jefes (Reina Hormiga, Reina Abeja, Rey Rata, Bolita).
///   JUGADOR   curar, invulnerable, baterias, armas y materiales.
///   MUNDO     la hora, matar a los bichos cercanos, guardar y ver el final.
///   JEFES     derrotar a cada jefe con un boton (aunque aun no le toque) y que suelte su bateria.
///   ARMAS     cada arma con un boton: te la da y la pone en tu mano (o vuelves a los puños).
/// Cada destino busca suelo firme y despejado junto a su objetivo (no hay coordenadas fijas: si un builder
/// mueve una zona, el panel la sigue encontrando). Abajo se ve donde quedaste y en que zona te detecta el juego.
/// Mientras esta abierto el jugador y la camara no responden, pero el juego no se pausa.
/// </summary>
public class PanelAdmin : MonoBehaviour
{
    public static bool Abierto { get; private set; }
    /// <summary>Truco del panel: el jugador no recibe daño.</summary>
    public static bool Invulnerable;
    static PanelAdmin instancia;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() { Abierto = false; Invulnerable = false; instancia = null; }

    class Destino { public string nombre; public System.Func<Punto> donde; }
    struct Punto { public bool ok; public Vector3 pos; public float yaw; }

    readonly List<Destino> destinos = new List<Destino>();
    PlayerController pc;
    CharacterController cc;
    PlayerHealth vida;
    bool bloqueadoAntes;
    MonoBehaviour[] camaraInput;
    string estado = "";
    GUIStyle eTitulo, eBoton, eBotonChico, eTexto, eFondo, eChico;
    Texture2D texFondo;

    void Awake() { instancia = this; }

    void Start()
    {
        pc = FindAnyObjectByType<PlayerController>();
        if (pc != null) { cc = pc.GetComponent<CharacterController>(); vida = pc.GetComponent<PlayerHealth>(); }
    }

    void OnDestroy()
    {
        if (Abierto) Cerrar();
        if (instancia == this) { instancia = null; Invulnerable = false; }
        if (texFondo != null) Destroy(texFondo);
    }

    // ================================================================== abrir / cerrar
    void Update()
    {
        // al morir o empezar el final el panel se cierra solo y deja los controles y el cursor a esas pantallas
        // (antes, cerrarlo despues desbloqueaba los controles y escondia el cursor en la pantalla de muerte)
        if (Abierto && (GestorPartida.Muerto || FinalJuego.Activo)) { Cerrar(false); return; }
        if (!Input.GetKeyDown(KeyCode.F1)) return;
        if (Abierto) Cerrar();
        else if (PuedeAbrir()) Abrir();
    }

    bool PuedeAbrir()
    {
        if (pc == null || IntroDespertar.Activa || GestorPartida.Muerto || FinalJuego.Activo) return false;
        if (Time.timeScale <= 0f || MapaUI.Abierto || PanelMisiones.Abierto) return false;        // pausa u otro panel
        if (ControladorInventario.Instance != null && ControladorInventario.Instance.IsOpen) return false;
        return true;
    }

    void Abrir()
    {
        Abierto = true;
        if (destinos.Count == 0) CrearDestinos();
        bloqueadoAntes = Controles.Bloqueado; Controles.Bloqueado = true;
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        // la camara no gira con el raton mientras se usan los botones
        var l = new List<MonoBehaviour>();
        foreach (var mb in FindObjectsByType<MonoBehaviour>())
            if (mb.GetType().Name == "CinemachineInputAxisController" && mb.enabled) { mb.enabled = false; l.Add(mb); }
        camaraInput = l.ToArray();
        estado = Donde();
    }

    void Cerrar(bool devolverControles = true)
    {
        Abierto = false;
        if (devolverControles)
        {
            Controles.Bloqueado = bloqueadoAntes;
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        }
        if (camaraInput != null) foreach (var mb in camaraInput) if (mb != null) mb.enabled = true;
        camaraInput = null;
    }

    // ================================================================== destinos
    void CrearDestinos()
    {
        destinos.Clear();
        D("La cabina", () =>
        {
            var m = MaquinaCrecimiento.Instancia;
            return m == null ? default : new Punto { ok = true, pos = m.transform.TransformPoint(0f, 1.05f, -2f), yaw = m.transform.eulerAngles.y };
        });
        D("El salon (donde despiertas)", () => Lugar(MapaMundo.TipoLugar.Salon, 0f));
        D("La fogata", () => Lugar(MapaMundo.TipoLugar.Fogata, 6f));
        D("La salida al jardin", () => Lugar(MapaMundo.TipoLugar.Puerta, -8f));       // ya afuera, pasada la puerta
        D("Hormiguero: la entrada", () => Lugar(MapaMundo.TipoLugar.Hormiguero, 12f));
        D("Hormiguero: la Reina Hormiga", () => Jefe<ReinaHormiga>(16f));
        D("Arbol de la colmena: la entrada", () => Lugar(MapaMundo.TipoLugar.Arbol, 28f));
        D("Arbol de la colmena: la Reina Abeja", () => Jefe<ReinaAbeja>(14f));
        D("Alcantarilla: la entrada", () => Lugar(MapaMundo.TipoLugar.Cloaca, 12f));
        D("Alcantarilla: el Rey Rata", () => Jefe<ReyRata>(18f));
        D("Hamsterlandia: la entrada", () => Lugar(MapaMundo.TipoLugar.Hamsterlandia, 10f));
        D("Hamsterlandia: el escenario de Bolita", () =>
        {
            var hl = Hamsterlandia.Instancia;
            var t = hl != null ? hl.transform.Find("PuntoEscenario") : null;
            return t != null ? CercaDe(t.position, 0f, null) : default;
        });
        D("La cerca (el borde del jardin)", () => Lugar(MapaMundo.TipoLugar.Cerca, 14f));
    }

    void D(string nombre, System.Func<Punto> donde) { destinos.Add(new Destino { nombre = nombre, donde = donde }); }

    /// <summary>Un lugar del mapa (entradas de zona), a 'separacion' unidades hacia la cabina, sobre suelo firme.</summary>
    Punto Lugar(MapaMundo.TipoLugar tipo, float separacion)
    {
        var mapa = MapaMundo.Instancia; var maq = MaquinaCrecimiento.Instancia;
        if (mapa == null) return default;
        MapaMundo.Lugar l = null;
        foreach (var x in mapa.lugares) if (x.tipo == tipo) { l = x; break; }
        if (l == null) return default;
        Vector3 hacia = (maq != null ? maq.transform.position : Vector3.zero) - l.pos; hacia.y = 0f;
        Vector3 dir = hacia.sqrMagnitude > 1f ? hacia.normalized : Vector3.forward;
        float[] extras = { 0f, 6f, 12f, 18f, 24f, -6f };
        foreach (float extra in extras)
        {
            Vector3 p = l.pos + dir * (separacion + extra);
            Vector3 suelo;
            if (!Suelo(p, l.pos.y, out suelo)) continue;
            Vector3 mira = separacion >= 0f ? -dir : dir;       // mirando a la entrada (o hacia afuera, en la salida)
            return new Punto { ok = true, pos = suelo + Vector3.up * 1.05f, yaw = Mathf.Atan2(mira.x, mira.z) * Mathf.Rad2Deg };
        }
        return default;
    }

    /// <summary>
    /// El suelo mas bajo cerca de la altura de referencia: ni tejados, ramas o copas arriba, ni los tuneles del
    /// hormiguero o la cloaca abajo. Tiene que estar despejado (no dentro de una raiz ni de un mueble).
    /// </summary>
    static bool Suelo(Vector3 p, float yRef, out Vector3 suelo)
    {
        suelo = p;
        var hits = Physics.RaycastAll(new Vector3(p.x, yRef + 60f, p.z), Vector3.down, 140f, ~0, QueryTriggerInteraction.Ignore);
        bool hay = false; RaycastHit mejor = default;
        foreach (var h in hits)
        {
            if (h.normal.y < 0.7f || h.point.y < yRef - 8f) continue;
            if (h.collider.GetComponentInParent<PlayerController>() != null) continue;
            if (!hay || h.point.y < mejor.point.y) { mejor = h; hay = true; }
        }
        if (!hay) return false;
        if (!Despejado(mejor.point)) return false;
        suelo = mejor.point;
        return true;
    }

    static bool Despejado(Vector3 suelo)
    {
        foreach (var c in Physics.OverlapCapsule(suelo + Vector3.up * 0.75f, suelo + Vector3.up * 1.9f, 0.5f, ~0, QueryTriggerInteraction.Ignore))
            if (c.GetComponentInParent<PlayerController>() == null) return false;
        return true;
    }

    /// <summary>Junto a un jefe: en el suelo de su sala, a unos pasos y con el jefe a la vista.</summary>
    Punto Jefe<T>(float distancia) where T : Component
    {
        T jefe = null;
        foreach (var x in FindObjectsByType<T>(FindObjectsInactive.Exclude)) { jefe = x; break; }
        if (jefe == null) return default;
        return CercaDe(jefe.transform.position, distancia, jefe.transform);
    }

    Punto CercaDe(Vector3 centro, float distancia, Transform objetivo)
    {
        float[] radios = distancia > 0f ? new[] { distancia, distancia * 1.4f, distancia * 0.7f, distancia * 2f, distancia * 0.45f } : new[] { 0f, 3f, 6f };
        foreach (float r in radios)
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI * 2f / 16f;
                Vector3 p = centro + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * r;
                // el suelo de la sala: lo primero que mire hacia arriba por debajo de la altura del jefe
                var hits = Physics.RaycastAll(p + Vector3.up * 6f, Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore);
                bool hay = false; RaycastHit mejor = default;
                foreach (var h in hits)
                {
                    if (h.normal.y < 0.6f) continue;
                    if (objetivo != null && h.collider.transform.IsChildOf(objetivo)) continue;
                    if (h.collider.GetComponentInParent<PlayerController>() != null) continue;
                    if (!hay || h.point.y > mejor.point.y) { mejor = h; hay = true; }
                }
                if (!hay || !Despejado(mejor.point)) { if (r <= 0f) break; continue; }
                Vector3 ojos = mejor.point + Vector3.up * 1.6f;
                if (objetivo != null)
                {   // nada de quedar al otro lado de una pared
                    Vector3 blanco = centro + Vector3.up * 1.5f;
                    RaycastHit tapa;
                    if (Physics.Linecast(ojos, blanco, out tapa, ~0, QueryTriggerInteraction.Ignore)
                        && !tapa.collider.transform.IsChildOf(objetivo) && Vector3.Distance(tapa.point, blanco) > 4f) continue;
                }
                Vector3 mira = centro - mejor.point; mira.y = 0f;
                float yaw = mira.sqrMagnitude > 0.01f ? Mathf.Atan2(mira.x, mira.z) * Mathf.Rad2Deg : pc.transform.eulerAngles.y;
                return new Punto { ok = true, pos = mejor.point + Vector3.up * 1.05f, yaw = yaw };
            }
        return default;
    }

    // ================================================================== acciones
    public static string[] NombresDestinos()
    {
        if (instancia == null) return new string[0];
        if (instancia.destinos.Count == 0) instancia.CrearDestinos();
        var n = new string[instancia.destinos.Count];
        for (int i = 0; i < n.Length; i++) n[i] = instancia.destinos[i].nombre;
        return n;
    }

    /// <summary>Lleva al jugador a un destino del panel. Devuelve false si no encontro donde ponerlo.</summary>
    public static bool IrA(string nombre)
    {
        if (instancia == null) return false;
        if (instancia.destinos.Count == 0) instancia.CrearDestinos();
        foreach (var d in instancia.destinos) if (d.nombre == nombre) return instancia.Ir(d);
        return false;
    }

    bool Ir(Destino d)
    {
        if (pc == null) return false;
        Punto p;
        try { p = d.donde(); }
        catch (System.Exception e) { Debug.LogError("[Panel] " + d.nombre + ": " + e); p = default; }
        if (!p.ok) { estado = "No encontre donde ponerte en: " + d.nombre; Debug.LogWarning("[Panel] " + estado); return false; }
        if (cc != null) cc.enabled = false;
        pc.transform.SetPositionAndRotation(p.pos, Quaternion.Euler(0f, p.yaw, 0f));
        if (cc != null) cc.enabled = true;
        Physics.SyncTransforms();
        // la camara salta con el jugador en vez de cruzar el mapa volando
        foreach (var cam in FindObjectsByType<CinemachineVirtualCameraBase>(FindObjectsInactive.Exclude)) cam.PreviousStateIsValid = false;
        Debug.Log("[Panel] " + d.nombre + " -> " + p.pos.ToString("F1"));
        estado = "Viajando a: " + d.nombre + "...";
        StopAllCoroutines();
        StartCoroutine(Confirmar(d.nombre));
        return true;
    }

    IEnumerator Confirmar(string nombre)
    {
        yield return new WaitForSecondsRealtime(0.8f);     // que las zonas se enteren y el jugador asiente
        estado = nombre + "  ·  " + Donde();
    }

    /// <summary>En que zona detecta el juego al jugador ahora mismo.</summary>
    public static string Donde()
    {
        var pc = instancia != null ? instancia.pc : null;
        if (pc == null) return "";
        Vector3 p = pc.transform.position;
        string zona;
        if (Hormiguero.Instancia != null && Hormiguero.Instancia.JugadorDentro) zona = "dentro del hormiguero";
        else if (Cloaca.Instancia != null && Cloaca.Instancia.JugadorDentro) zona = "dentro de la alcantarilla";
        else if (Colmena.Instancia != null && Colmena.Instancia.JugadorDentro) zona = "dentro del arbol";
        else if (Hamsterlandia.Instancia != null && Hamsterlandia.Instancia.JugadorDentro) zona = "en Hamsterlandia";
        else if (ZonaJuego.EnEdificio(p)) zona = "en el salon";
        else zona = "en el jardin";
        bool piso = instancia.cc != null && instancia.cc.isGrounded;
        return "Estas " + zona + "  (" + p.x.ToString("F0") + ", " + p.y.ToString("F0") + ", " + p.z.ToString("F0") + ")" + (piso ? "" : "  · en el aire");
    }

    void Curar()
    {
        if (vida != null) vida.Heal(vida.MaxHealth);
        if (PlayerHunger.Instance != null) PlayerHunger.Instance.SetFood(PlayerHunger.Instance.MaxFood);
        Decir("Vida y comida al maximo");
    }

    void Dar(Catalogo.Tipo tipo, int cantidad, string que)
    {
        var inv = ControladorInventario.Instance;
        if (inv == null) return;
        int n = 0;
        foreach (var it in Catalogo.Todos)
        {
            if (it.tipo != tipo) continue;
            if (tipo != Catalogo.Tipo.Material && inv.GetTotalCount(it.id) > 0) continue;
            if (inv.AddItem(it.id, inv.GetIconByName(it.id), cantidad)) n++;
        }
        Decir(n > 0 ? "Recibiste " + n + " " + que : "No cabe nada mas en la mochila");
    }

    void PonerBaterias()
    {
        var m = MaquinaCrecimiento.Instancia;
        if (m == null) return;
        m.Restaurar(MaquinaCrecimiento.Necesarias);
        Decir("La cabina tiene las 4 baterias: entra en ella para ver el final");
    }

    void Hora(float h, string nombre)
    {
        var dn = DayNightCycle.Instance;
        if (dn == null) return;
        dn.hora = h; dn.AplicarAhora();
        Decir("Ahora es " + nombre);
    }

    void MatarCercanos()
    {
        if (pc == null) return;
        int n = 0;
        foreach (var rh in FindObjectsByType<RatHealth>(FindObjectsInactive.Exclude))
        {
            if (rh.IsDead || (rh.transform.position - pc.transform.position).sqrMagnitude > 45f * 45f) continue;
            rh.DamageFilter = null;
            if (rh.TakeDamage(999999f) > 0f) n++;
        }
        Decir(n > 0 ? "Bichos eliminados: " + n : "No hay bichos a menos de 45 unidades");
    }

    // ------------------------------------------------------------------ combate: jefes y armas
    /// <summary>Derrota a un jefe por su tipo de Campana ("Bolita", "ReinaAbeja", "ReinaHormiga", "ReyRata").
    /// Ignora el sello de orden y las armaduras; suelta su bateria como si lo hubieras vencido.</summary>
    public static string DerrotarJefe(string tipo)
    {
        if (instancia == null) return "Sin panel";
        string r = instancia.Derrotar(tipo);
        instancia.Decir(r);
        return r;
    }

    string Derrotar(string tipo)
    {
        if (tipo == "Bolita")
        {
            var hl = Hamsterlandia.Instancia;
            if (hl == null) return "No encontre Hamsterlandia";
            return hl.RendirsePorPanel() ? "Bolita se rindio: la pila verde esta en tu mochila" : "Bolita ya estaba vencida";
        }
        Component jefe = null;
        if (tipo == "ReinaAbeja") jefe = FindAnyObjectByType<ReinaAbeja>(FindObjectsInactive.Include);
        else if (tipo == "ReinaHormiga") jefe = FindAnyObjectByType<ReinaHormiga>(FindObjectsInactive.Include);
        else if (tipo == "ReyRata") jefe = FindAnyObjectByType<ReyRata>(FindObjectsInactive.Include);
        string nombre = NombreJefe(tipo);
        var rh = jefe != null ? jefe.GetComponent<RatHealth>() : null;
        if (rh == null) return "No encontre a " + nombre;
        if (rh.IsDead) return nombre + " ya estaba derrotado";
        if (!rh.gameObject.activeInHierarchy) rh.gameObject.SetActive(true);
        // ni el sello de la Campana (jefes en orden) ni la armadura del jefe frenan el golpe del panel
        var inmune = RatHealth.Inmune; var filtro = rh.DamageFilter;
        RatHealth.Inmune = null; rh.DamageFilter = null;
        try { rh.TakeDamage(rh.MaxHealth * 10f + 999999f); }
        finally { RatHealth.Inmune = inmune; if (!rh.IsDead) rh.DamageFilter = filtro; }
        if (!rh.IsDead) return "No pude derrotar a " + nombre;
        return tipo == "ReyRata" ? "Derrotaste al Rey Rata (la corriente te saca con su bateria)"
                                 : "Derrotaste a " + nombre + ": su bateria cae junto a su cuerpo";
    }

    static readonly string[] Jefes = { "Bolita", "ReinaAbeja", "ReinaHormiga", "ReyRata" };

    static string NombreJefe(string tipo)
    {
        switch (tipo)
        {
            case "Bolita": return "Bolita";
            case "ReinaAbeja": return "la Reina Abeja";
            case "ReinaHormiga": return "la Reina Hormiga";
            case "ReyRata": return "el Rey Rata";
        }
        return tipo;
    }

    static bool JefeHecho(string tipo) => Campana.Instancia != null && Campana.Instancia.Hecho(tipo);

    void DerrotarTodos()
    {
        int n = 0;
        // en el orden de la Campana; el Rey Rata al final (su corriente te lleva a la superficie)
        foreach (var t in Jefes)
        {
            if (JefeHecho(t)) continue;
            Derrotar(t);
            if (JefeHecho(t)) n++;
        }
        Decir(n > 0 ? n + " jefes derrotados. Recoge sus baterias o usa \"Dame las baterias que faltan\"" : "Ya no quedan jefes");
    }

    /// <summary>Da el arma (si no la tenias) y la pone en la mano. null = puños.</summary>
    public static bool DarYEquipar(string id)
    {
        if (instancia == null) return false;
        return instancia.Empunar(id == null ? null : Armas.Buscar(id));
    }

    bool Empunar(Armas.Def d)
    {
        var armas = Armas.Instancia;
        if (armas == null) { Decir("El jugador no tiene el sistema de armas"); return false; }
        if (d == null) { armas.Equipar(null); Decir("A puñetazos"); return true; }
        var inv = ControladorInventario.Instance;
        if (inv == null) return false;
        if (inv.GetTotalCount(d.id) <= 0 && !inv.AddItem(d.id, inv.GetIconByName(d.id), 1))
        { Decir("No cabe " + d.nombre + " en la mochila"); return false; }
        armas.Equipar(d);
        Decir("En la mano: " + d.nombre + " (" + d.danio + " de daño)");
        return Armas.Equipada == d;
    }

    void Guardar()
    {
        bool ok = GestorPartida.Instancia != null && GestorPartida.Instancia.GuardarManual();
        Decir(ok ? "Partida guardada" : "No se pudo guardar (sin ranura: entra desde el menu)");
    }

    void Decir(string s)
    {
        estado = s;
        SurvivalUI.Aviso("Panel: " + s, new Color(0.55f, 0.9f, 1f));
    }

    // ================================================================== dibujo (IMGUI)
    void Estilos()
    {
        if (eBoton != null && texFondo != null) return;
        texFondo = new Texture2D(1, 1); texFondo.SetPixel(0, 0, new Color(0.05f, 0.07f, 0.1f, 0.93f)); texFondo.Apply();
        eFondo = new GUIStyle(GUI.skin.box); eFondo.normal.background = texFondo;
        eTitulo = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold }; eTitulo.normal.textColor = new Color(0.45f, 0.9f, 0.8f);
        eTexto = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true }; eTexto.normal.textColor = Color.white;
        eChico = new GUIStyle(eTexto) { fontSize = 15 }; eChico.normal.textColor = new Color(0.75f, 0.8f, 0.85f);
        eBoton = new GUIStyle(GUI.skin.button) { fontSize = 18, alignment = TextAnchor.MiddleLeft, fixedHeight = 36 };
        eBoton.padding = new RectOffset(12, 8, 4, 4);
        eBotonChico = new GUIStyle(eBoton) { fontSize = 16, fixedHeight = 34 };
        eBotonChico.padding = new RectOffset(8, 4, 4, 4);
    }

    void OnGUI()
    {
        if (!Abierto) return;
        Estilos();
        // todo se dibuja como si la pantalla midiera 1080 de alto
        float k = Screen.height / 1080f;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(k, k, 1f));
        float ancho = Screen.width / k;
        var r = new Rect(Mathf.Max(20f, (ancho - 1780f) * 0.5f), 70f, Mathf.Min(1780f, ancho - 40f), 900f);
        GUI.Box(r, GUIContent.none, eFondo);
        GUILayout.BeginArea(new Rect(r.x + 24f, r.y + 16f, r.width - 48f, r.height - 32f));

        GUILayout.BeginHorizontal();
        GUILayout.Label("PANEL DE PRUEBAS", eTitulo);
        GUILayout.FlexibleSpace();
        GUILayout.Label(Partida.Nombre(Partida.Dif) + (Partida.RanuraActual >= 0 ? "  ·  Partida " + (Partida.RanuraActual + 1) : "  ·  sin ranura") + "     ", eChico);
        if (GUILayout.Button("Cerrar (F1)", eBoton, GUILayout.Width(150f))) { Cerrar(); GUILayout.EndHorizontal(); GUILayout.EndArea(); return; }
        GUILayout.EndHorizontal();
        GUILayout.Space(10f);

        GUILayout.BeginHorizontal();
        // ---- ir a
        GUILayout.BeginVertical(GUILayout.Width(420f));
        GUILayout.Label("IR A", eTitulo);
        foreach (var d in destinos) if (GUILayout.Button(d.nombre, eBoton)) Ir(d);
        GUILayout.EndVertical();
        GUILayout.Space(20f);

        // ---- jugador
        GUILayout.BeginVertical(GUILayout.Width(340f));
        GUILayout.Label("JUGADOR", eTitulo);
        if (GUILayout.Button("Curar y saciar", eBoton)) Curar();
        if (GUILayout.Button("Invulnerable: " + (Invulnerable ? "SI" : "NO"), eBoton)) { Invulnerable = !Invulnerable; Decir(Invulnerable ? "Ya no recibes daño" : "Vuelves a recibir daño"); }
        if (GUILayout.Button("Dame las baterias que faltan", eBoton)) Trucos.DarBaterias();
        if (GUILayout.Button("Poner las 4 baterias en la cabina", eBoton)) PonerBaterias();
        if (GUILayout.Button("Dame todas las armas", eBoton)) Dar(Catalogo.Tipo.Arma, 1, "armas");
        if (GUILayout.Button("Dame las mejoras y herramientas", eBoton)) { Dar(Catalogo.Tipo.Mejora, 1, "mejoras"); Dar(Catalogo.Tipo.Herramienta, 1, "herramientas"); }
        if (GUILayout.Button("Dame 5 de cada material", eBoton)) Dar(Catalogo.Tipo.Material, 5, "tipos de material");
        if (GUILayout.Button("Dame vendas y pociones", eBoton)) Dar(Catalogo.Tipo.Curacion, 3, "curaciones");
        GUILayout.EndVertical();
        GUILayout.Space(20f);

        // ---- mundo
        GUILayout.BeginVertical(GUILayout.Width(330f));
        GUILayout.Label("MUNDO", eTitulo);
        if (GUILayout.Button("Hora: mañana (9:00)", eBoton)) Hora(9f, "de mañana");
        if (GUILayout.Button("Hora: atardecer (18:30)", eBoton)) Hora(18.5f, "el atardecer");
        if (GUILayout.Button("Hora: noche (23:00)", eBoton)) Hora(23f, "de noche");
        if (GUILayout.Button("Eliminar bichos cercanos", eBoton)) MatarCercanos();
        if (GUILayout.Button("Guardar la partida", eBoton)) Guardar();
        GUILayout.Space(14f);
        var mj = MusicaJuego.Instancia;
        GUILayout.Label("Musica: " + (mj == null ? "sin gestor" : mj.Actual == MusicaJuego.Pista.Ninguna ? "callada (otra musica o escena)" : mj.Actual + (mj.Sonando ? "  ·  sonando al " + Mathf.RoundToInt(mj.VolumenActual * 100f) + "%" : "  ·  detenida")), eChico);
        GUILayout.Label("Volumen de musica en Opciones: " + Mathf.RoundToInt(Ajustes.VolMusica * 100f) + "%   general: " + Mathf.RoundToInt(Ajustes.VolGeneral * 100f) + "%", eChico);
        var sp = SpawnerNocturno.Instancia;
        GUILayout.Label("Bichos extra por dificultad: " + (sp == null ? "ninguno (solo en Dificil y Extremo)" : sp.Vivos + " vivos  ·  tope de noche " + sp.maxExtras + ", de dia " + sp.maxExtrasDia), eChico);
        var dn = DayNightCycle.Instance;
        if (dn != null) GUILayout.Label("Hora: " + Mathf.FloorToInt(dn.hora).ToString("00") + ":" + Mathf.FloorToInt(dn.hora % 1f * 60f).ToString("00"), eChico);
        GUILayout.EndVertical();
        GUILayout.Space(20f);

        // ---- combate: jefes y armas
        GUILayout.BeginVertical();
        GUILayout.Label("JEFES", eTitulo);
        foreach (var t in Jefes)
        {
            bool hecho = JefeHecho(t);
            GUI.enabled = !hecho;
            string n = NombreJefe(t);
            string accion = n.StartsWith("el ") ? "Derrotar al " + n.Substring(3) : "Derrotar a " + n;
            if (GUILayout.Button(hecho ? char.ToUpper(n[0]) + n.Substring(1) + ": derrotado" : accion, eBoton)) Decir(Derrotar(t));
            GUI.enabled = true;
        }
        if (GUILayout.Button("Derrotar a todos los jefes", eBoton)) DerrotarTodos();
        GUILayout.Space(10f);
        GUILayout.Label("ARMAS", eTitulo);
        GUILayout.Label("Clic: te la da y la pone en tu mano.  En la mano: " + (Armas.Equipada != null ? Armas.Equipada.nombre : "puños"), eChico);
        var todas = Armas.Todas;
        for (int i = 0; i < todas.Count; i += 2)
        {
            GUILayout.BeginHorizontal();
            for (int j = i; j < i + 2 && j < todas.Count; j++)
            {
                var d = todas[j];
                bool enMano = Armas.Equipada == d;
                if (GUILayout.Button((enMano ? "> " : "") + d.nombre, eBotonChico)) Empunar(d);
            }
            GUILayout.EndHorizontal();
        }
        if (GUILayout.Button((Armas.Equipada == null ? "> " : "") + "Puños (sin arma)", eBotonChico)) Empunar(null);
        GUILayout.EndVertical();
        GUILayout.EndHorizontal();

        GUILayout.FlexibleSpace();
        GUILayout.Label(estado, eTexto);
        GUILayout.Label("F1 cierra el panel. Los botones funcionan con el raton; el juego sigue corriendo.", eChico);
        GUILayout.EndArea();
    }
}
