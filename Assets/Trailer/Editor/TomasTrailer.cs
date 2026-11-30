using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Las tomas del trailer de lanzamiento, una por menu: Herramientas > Trailer > Rodar > ...
/// Primero "Herramientas/Trailer/Entrar en Play para grabar"; cada toma se graba en Docs/Trailer/tomas/nombre.mp4.
/// Cada una coloca al jugador, el reparto y la camara, y programa lo que pasa en cada segundo (d.En).
/// Para cambiar un plano basta con tocar sus numeros y volver a rodarlo; el montaje (Docs/Trailer/montar.py) lo recoge.
/// Reglas: al jugador SIEMPRE de espaldas (o no sale); nadie atraviesa a nadie (d.separar); la camara no se
/// mete en los muebles; el jugador no pisa hojas de papel (no tienen colision y se hunde: d.QuitarPapeles).
/// Orden recomendado: el final (f1) el ultimo, porque deja la partida "terminada" hasta salir del Play.
/// </summary>
public static partial class TomasTrailer
{
    const string M = "Herramientas/Trailer/Rodar/";

    static DirectorTrailer Listo()
    {
        if (!Application.isPlaying) { Debug.LogWarning("[Trailer] Primero: Herramientas/Trailer/Entrar en Play para grabar"); return null; }
        var d = DirectorTrailer.Asegurar();
        if (d.Ocupado) { Debug.LogWarning("[Trailer] Hay una toma en marcha"); return null; }
        d.Parar(); d.SoltarTodo(); d.LimpiarTemporales(); d.OcultarJugador(false); d.MostrarDecorado(); d.sinHambre = true;
        var inv = ControladorInventario.Instance;
        if (inv != null && inv.IsOpen) inv.ToggleInventario();
        Time.timeScale = 1f;
        foreach (var go in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Exclude))
            if (go.name.StartsWith("Hecatombe_") || go.name.StartsWith("Caida_") || go.name == "BorradorGigante") UnityEngine.Object.Destroy(go);
        var se = UnityEngine.Object.FindAnyObjectByType<StatusEffects>(); if (se != null) se.enabled = false;   // sin el rotulo de "Envenenado"
        Partida.Dif = Dificultad.Normal;
        d.cam = Camera.main; d.miraA = null; d.sigSuaveYaw = 0.35f; d.mano = 0.02f; d.camColision = true; d.ocultarHud = true;
        d.canvasVisibles.Clear(); d.canvasVisibles.Add("NumerosDanio"); d.canvasVisibles.Add("DestelloPantalla");
        if (ConHud) d.MostrarHud();          // tomas de gameplay: se ve el HUD del juego
        return d;
    }

    /// <summary>Rueda varias tomas seguidas, esperando a que acabe cada una.</summary>
    public static void Cola(params Action[] tomas)
    {
        var cola = new Queue<Action>(tomas); int espera = 60;
        EditorApplication.CallbackFunction f = null;
        f = () =>
        {
            if (!Application.isPlaying) { EditorApplication.update -= f; return; }
            if (DirectorTrailer.I != null && DirectorTrailer.I.Ocupado) { espera = 90; return; }
            if (espera-- > 0) return;
            if (cola.Count == 0) { EditorApplication.update -= f; Debug.Log("[Trailer] COLA TERMINADA"); return; }
            espera = 90;
            try { cola.Dequeue()(); } catch (Exception ex) { Debug.LogException(ex); }
        };
        EditorApplication.update += f;
    }

    [MenuItem(M + "TODAS las tomas seguidas (menos el final)")]
    public static void Todas()
    {
        Cola(PasaDeLargo, SeMiran, Arrancan, PersecucionBaja, PersecucionAlta, Pila, CrafteoLanza, CrafteoMazo, Orbita,
             EscAula, EscArbol, EscHormiguero, EscCloaca, Bolita, Bolita, ReinaAbejaToma, ReinaHormigaToma, ReyRataToma,
             PovBicho, PovNino, Rodeado, Borrador, Fogata);
    }

    static void Arma(DirectorTrailer d, string id)
    {
        if (Armas.Instancia == null) return;
        if (id == null) { Armas.Instancia.Equipar(null); return; }
        d.Dar(id); Armas.Instancia.Equipar(Armas.Buscar(id));
    }

    static Vector3 S(float x, float z) { return DirectorTrailer.Suelo(x, z, 6f); }

    // coordenadas locales de la cabina (la puerta mira a +Z)
    static Transform Cab { get { return MaquinaCrecimiento.Instancia.transform; } }
    static Vector3 L(float x, float y, float z) { return Cab.TransformPoint(x, y, z); }
    static Vector3 LS(float x, float z) { Vector3 p = L(x, 0f, z); return DirectorTrailer.Suelo(p.x, p.z, 6f); }
    static float YawCab { get { return Cab.eulerAngles.y; } }
    /// <summary>Vector local (x derecha, y arriba, z delante) girado a un rumbo: CamSeguir pide la mira en mundo.</summary>
    static Vector3 R(float yaw, float x, float y, float z) { return Quaternion.Euler(0f, yaw, 0f) * new Vector3(x, y, z); }
    static float Yaw(Vector3 desde, Vector3 hacia) { Vector3 v = hacia - desde; return Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg; }

    static void IA(GameObject g, bool activa)
    {
        foreach (var mb in g.GetComponents<MonoBehaviour>())
            if (mb is CreatureAI || mb is SpiderAI || mb is RataCloaca) mb.enabled = activa;
    }

    /// <summary>Clona un bicho quieto (sin IA): figurante que mira.</summary>
    static GameObject Figurante(DirectorTrailer d, string nombre, Vector3 pos, float yaw)
    {
        var o = DirectorTrailer.Bicho(nombre); if (o == null) { Debug.LogWarning("[Trailer] No hay " + nombre); return null; }
        var g = d.Clonar(o.gameObject, pos + Vector3.up * 0.15f, yaw, false);
        IA(g, false);
        return g;
    }

    /// <summary>Un figurante se enfada: recupera su IA y va a por el jugador (parandose a su distancia de ataque).</summary>
    static void Enfurecer(DirectorTrailer d, GameObject g, float vel)
    {
        if (g == null) return;
        IA(g, true);
        var ai = g.GetComponent<CreatureAI>();
        if (ai != null) { ai.pasivo = false; ai.detectionDistance = 500f; ai.loseDistance = 900f; ai.speedMultiplier = vel; ai.attackRange = Mathf.Max(ai.attackRange, 2.6f); }
        var sp = g.GetComponent<SpiderAI>(); if (sp != null) { sp.detectionDistance = 500f; sp.loseDistance = 900f; sp.attackRange = Mathf.Max(sp.attackRange, 2.4f); }
        if (!d.separar.Contains(g)) d.separar.Add(g);
    }

    /// <summary>Gira un figurante poco a poco.</summary>
    static void Girar(DirectorTrailer d, GameObject g, float yaw0, float yaw1, float t0, float dur)
    {
        if (g == null) return;
        int n = Mathf.Max(1, Mathf.RoundToInt(dur * 60f));
        for (int i = 0; i <= n; i++)
        {
            float k = DirectorTrailer.Suave(i / (float)n);
            d.En(t0 + i / 60f, () => { if (g != null) g.transform.rotation = Quaternion.Euler(0f, Mathf.LerpAngle(yaw0, yaw1, k), 0f); });
        }
    }

    /// <summary>Clona bichos furiosos en puntos libres del salon, separados entre si. Devuelve los clones.</summary>
    static List<GameObject> Horda(DirectorTrailer d, int cuantos, int semilla, string[] nombres, Func<System.Random, Vector3> punto, float velMin, float velMax, float vida = 1f, Vector3? miranA = null)
    {
        var rnd = new System.Random(semilla);
        var orig = new RatHealth[nombres.Length];
        for (int i = 0; i < nombres.Length; i++) orig[i] = DirectorTrailer.Bicho(nombres[i]);
        var pts = new List<Vector3>();
        for (int i = 0; i < cuantos * 80 && pts.Count < cuantos; i++)
        {
            Vector3 v = punto(rnd);
            if (Mathf.Abs(v.x) > 70f || v.z < -92f || v.z > 78f) continue;
            if (Physics.CheckSphere(new Vector3(v.x, 1.6f, v.z), 1.3f, ~0, QueryTriggerInteraction.Ignore)) continue;
            Vector3 s = DirectorTrailer.Suelo(v.x, v.z, 4f); if (s.y > 0.5f) continue;
            bool cerca = false; foreach (var q in pts) if ((q - s).sqrMagnitude < 3.2f * 3.2f) { cerca = true; break; }
            if (cerca) continue;
            pts.Add(s);
        }
        var lista = new List<GameObject>();
        foreach (var p in pts)
        {
            var o = orig[rnd.Next(orig.Length)]; if (o == null) continue;
            float yaw = -90f;
            if (miranA.HasValue) { Vector3 v = miranA.Value - p; yaw = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg; }
            var g = d.Clonar(o.gameObject, p + Vector3.up * 0.3f, yaw, true);
            Enfurecer(d, g, velMin + (float)rnd.NextDouble() * (velMax - velMin));
            if (vida != 1f) g.GetComponent<RatHealth>().EscalarVida(vida);
            lista.Add(g);
        }
        return lista;
    }

    // bichos grandes y variados: se leen mejor que una masa de hormigas
    static readonly string[] Plaga = { "Hormigas", "Cochinilla", "Escarabajo rinoceronte", "Ciempies", "Araña negra", "Abeja", "Escarabajo rinoceronte", "Cochinilla" };

    /// <summary>Pelea automatica: cada `paso` segundos va a por el clon mas cercano y golpea si llega.</summary>
    static void Pelear(DirectorTrailer d, List<GameObject> lista, float desde, float hasta, float paso, float distancia, float alcance, bool cargado, bool camaraDuelo = false)
    {
        Action pelea = () =>
        {
            float md; var t = d.MasCercano(lista, out md); if (t == null) return;
            if (camaraDuelo) { Vector3 v = t.transform.position - d.Jugador.position; d.sigYaw = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg; }
            d.Acercarse(t.transform, distancia, true);
            if (md < alcance && !d.pc.IsAttacking) { if (cargado) d.GolpeCargado(); else d.Golpe(); }
        };
        for (float t = desde; t < hasta; t += paso) d.En(t, pelea);
    }

    // ================================================================== A: pasas de largo, te miran, se miran, te persiguen
    static void Calma(DirectorTrailer d) { Partida.Dif = Dificultad.Pacifico; d.Hora(16.8f); Arma(d, null); }

    /// <summary>Los animales que miran, a los lados del camino que sale de la puerta de la cabina.</summary>
    static Dictionary<string, GameObject> Publico(DirectorTrailer d)
    {
        d.QuitarPapeles(LS(-2f, 38f), 48f);
        var r = new Dictionary<string, GameObject>();
        Action<string, string, float, float> pon = (clave, nombre, x, z) => { Vector3 p = LS(x, z); r[clave] = Figurante(d, nombre, p, YawCab + 180f + (x > 0f ? 40f : -40f)); };
        pon("rata", "Rata guardiana", -11.5f, 25f);
        pon("escarabajo", "Escarabajo rinoceronte", 5.5f, 23f);
        pon("cochinilla", "Cochinilla", 9.5f, 29f);
        pon("hormigas", "Hormigas", -9f, 33f);
        pon("arana", "Araña negra", 6.5f, 36f);
        pon("ciempies", "Ciempies", -13f, 40f);
        return r;
    }

    [MenuItem(M + "n1 Pasas de largo y todos giran para mirarte")]
    public static void PasaDeLargo()
    {
        var d = Listo(); if (d == null) return;
        Calma(d); var p = Publico(d);
        d.Tele(LS(-3f, 13f) + Vector3.up * 0.1f, YawCab);
        d.mano = 0.012f;
        d.En(-1.0f, () => d.CamSeguir(new Vector3(1.8f, 1.5f, -5.2f), R(YawCab, 0f, 1.0f, 7f), 54f, YawCab, 0.3f));
        d.En(-0.6f, () => d.Ir(LS(-3f, 56f), false));
        // cada animal sigue al nino con el cuerpo en cuanto lo tiene cerca
        foreach (var g in p.Values)
        {
            var bicho = g; if (bicho == null) continue;
            for (int i = -40; i < 340; i++)
                d.En(i / 60f, () =>
                {
                    if (bicho == null) return;
                    Vector3 v = d.Jugador.position - bicho.transform.position; v.y = 0f;
                    if (v.magnitude > 16f) return;
                    Quaternion q = Quaternion.LookRotation(v.normalized, Vector3.up);
                    bicho.transform.rotation = Quaternion.Slerp(bicho.transform.rotation, q, 0.07f);
                });
        }
        d.Rodar("n1_pasa", 5.6f, 1.2f);
    }

    /// <summary>Los dos que se miran (y luego salen a por el): escarabajo y cochinilla, con el resto detras.</summary>
    static void Pareja(DirectorTrailer d, out GameObject a, out GameObject b, out List<GameObject> resto, out Vector3 cam, out Vector3 mira)
    {
        d.QuitarPapeles(LS(-2f, 38f), 48f);
        float y = YawCab;
        a = Figurante(d, "Escarabajo rinoceronte", LS(-5.2f, 30f), y);
        b = Figurante(d, "Cochinilla", LS(-0.6f, 31f), y);
        resto = new List<GameObject>
        {
            Figurante(d, "Hormigas", LS(-9.5f, 25f), y), Figurante(d, "Ciempies", LS(3.5f, 25.5f), y),
            Figurante(d, "Araña negra", LS(-2.5f, 23f), y), Figurante(d, "Cochinilla", LS(-13f, 28f), y),
        };
        cam = LS(-3.2f, 39.5f) + Vector3.up * 0.9f; mira = LS(-3f, 30f) + Vector3.up * 1.0f;
        d.Tele(LS(-3f, 58f) + Vector3.up * 0.1f, YawCab);          // el nino ya paso: esta detras de la camara
    }

    [MenuItem(M + "n2 Los animales se miran entre si")]
    public static void SeMiran()
    {
        var d = Listo(); if (d == null) return;
        Calma(d);
        GameObject a, b; List<GameObject> resto; Vector3 cam, mira;
        Pareja(d, out a, out b, out resto, out cam, out mira);
        float y = YawCab;
        d.mano = 0.01f;
        d.CamFija(cam, mira, 40f);
        d.En(0f, () => d.CamViaje(Vector3.Lerp(cam, mira, 0.1f), mira, 38f, 2.8f, DirectorTrailer.Lineal));
        float ya = Yaw(a.transform.position, b.transform.position), yb = Yaw(b.transform.position, a.transform.position);
        Girar(d, a, y, ya, 0.25f, 0.4f); Girar(d, b, y, yb, 0.45f, 0.4f);      // se miran
        Girar(d, a, ya, y, 1.6f, 0.3f); Girar(d, b, yb, y, 1.7f, 0.3f);        // y vuelven a mirar al frente
        d.Rodar("n2_se_miran", 2.8f, 0.8f);
    }

    [MenuItem(M + "n3 Y salen a por ti")]
    public static void Arrancan()
    {
        var d = Listo(); if (d == null) return;
        Calma(d);
        GameObject a, b; List<GameObject> resto; Vector3 cam, mira;
        Pareja(d, out a, out b, out resto, out cam, out mira);
        d.mano = 0.03f;
        d.CamFija(cam + Vector3.up * 0.2f, mira, 52f);
        d.En(0.1f, () =>
        {
            Partida.Dif = Dificultad.Normal;
            Enfurecer(d, a, 1.25f); Enfurecer(d, b, 1.15f);
            foreach (var g in resto) Enfurecer(d, g, 1.1f);
        });
        d.En(0.2f, () => d.Ir(LS(-3f, 75f), true));
        d.Rodar("n3_arrancan", 2.8f, 0.6f);
    }

    static readonly string[] Perseguidores = { "Escarabajo rinoceronte", "Cochinilla", "Hormigas", "Ciempies", "Araña negra", "Cochinilla", "Escarabajo rinoceronte", "Hormigas" };

    static void Persecucion(string toma, bool alta)
    {
        var d = Listo(); if (d == null) return;
        d.Hora(16.8f); Arma(d, null);
        Vector3 a = S(27f, -33f), b = S(-36f, -33f);
        d.QuitarPapeles((a + b) * 0.5f, 60f);
        d.Tele(a + Vector3.up * 0.3f, -90f);
        Horda(d, 9, 21, Perseguidores, r => new Vector3(33f + (float)r.NextDouble() * 12f, 0f, -40f + (float)r.NextDouble() * 14f), 1.0f, 1.2f);
        d.mano = alta ? 0.02f : 0.06f;
        if (alta)
        {
            // desde arriba y por detras: el nino es un punto con la manada pegada
            d.En(-0.7f, () => { d.CamFija(new Vector3(47f, 17f, -22f), new Vector3(5f, 0f, -33f), 40f); d.miraA = d.Jugador; d.miraAOffset = new Vector3(4f, 0f, 0f); });
        }
        else d.En(-0.7f, () => d.CamSeguir(new Vector3(0.6f, 3.4f, -11f), new Vector3(0f, 0.6f, 0f), 66f, -90f, 0.25f));
        d.En(-0.5f, () => d.Ir(b, true));
        d.Rodar(toma, 4.2f, 0.9f);
    }

    [MenuItem(M + "n4 Persecucion: desde la manada")]
    public static void PersecucionBaja() { Persecucion("n4_persecucion", false); }
    [MenuItem(M + "n5 Persecucion: desde arriba (mides 2 centimetros)")]
    public static void PersecucionAlta() { Persecucion("n5_persecucion_alta", true); }

    [MenuItem(M + "s07 La consola de las 4 pilas")]
    public static void Pila()
    {
        var d = Listo(); if (d == null) return;
        var m = MaquinaCrecimiento.Instancia; m.Restaurar(0);
        d.Hora(16.6f); Partida.Dif = Dificultad.Pacifico; Arma(d, null);
        Vector3 bh = m.bahia.position;
        d.QuitarPapeles(bh, 25f);
        d.Tele(S(bh.x + 1.2f, bh.z - 3.4f) + Vector3.up * 0.2f, 0f); d.Encarar(bh);
        d.mano = 0.012f;
        d.CamFija(new Vector3(-14f, 1.6f, -21f), new Vector3(-28f, 6.5f, -1f), 40f);
        d.En(0f, () => d.CamViaje(new Vector3(-16f, 1.8f, -18.5f), new Vector3(-28f, 7.0f, -1f), 36f, 3.5f, DirectorTrailer.Sale));
        d.En(-0.3f, () => d.Ir(S(bh.x + 0.4f, bh.z - 1.6f), false, 0.3f));
        d.En(1.0f, () => m.Colocar());              // se enciende la primera ranura
        d.En(3.4f, () => m.Restaurar(0));
        d.Rodar("s07_pila", 3.5f, 1.0f);
    }

    // ================================================================== B: fabricar armas en el inventario y usarlas
    static void QuitarArmas()
    {
        var inv = ControladorInventario.Instance; if (inv == null) return;
        if (Armas.Instancia != null) Armas.Instancia.Equipar(null);
        foreach (var def in Armas.Todas) { int n = inv.GetTotalCount(def.id); if (n > 0) inv.RemoveItem(def.id, n); }
    }

    static InventorySlotUI Casilla(ControladorInventario inv, string id)
    {
        foreach (var s in inv.slots) if (s != null && !s.IsEmpty && string.Equals(s.ItemId, id, StringComparison.OrdinalIgnoreCase)) return s;
        return null;
    }

    /// <summary>Arrastra de verdad un objeto de una casilla a otra (los mismos eventos que el raton), con un cursor visible.</summary>
    static void Arrastrar(DirectorTrailer d, float t0, float dur, Func<InventorySlotUI> desde, Func<InventorySlotUI> hasta, Func<RectTransform> cursorDe)
    {
        PointerEventData e = null; InventorySlotUI src = null, dst = null; Vector2 p0 = Vector2.zero, p1 = Vector2.zero; RectTransform cursor = null;
        int n = Mathf.Max(2, Mathf.RoundToInt(dur * 60f));
        d.En(t0, () =>
        {
            cursor = cursorDe();
            src = desde(); dst = hasta(); if (src == null || dst == null) { Debug.LogWarning("[Trailer] Arrastre sin casilla"); return; }
            p0 = src.transform.position; p1 = dst.transform.position;
            e = new PointerEventData(EventSystem.current) { position = p0, button = PointerEventData.InputButton.Left, pointerDrag = src.gameObject };
            src.OnBeginDrag(e);
        });
        for (int i = 1; i < n; i++)
        {
            float k = DirectorTrailer.Suave(i / (float)n);
            d.En(t0 + i / 60f, () => { if (e == null) return; e.position = Vector2.Lerp(p0, p1, k); src.OnDrag(e); if (cursor != null) cursor.position = e.position; });
        }
        d.En(t0 + n / 60f, () => { if (e == null) return; e.position = p1; dst.OnDrop(e); src.OnEndDrag(e); if (cursor != null) cursor.position = p1; });
    }

    static RectTransform CursorFalso(DirectorTrailer d, Canvas lienzo)
    {
        var go = d.Temporal(new GameObject("Trailer_Cursor", typeof(RectTransform), typeof(Image)));
        go.transform.SetParent(lienzo.transform, false); go.transform.SetAsLastSibling();
        var im = go.GetComponent<Image>(); im.sprite = Resources.GetBuiltinResource<Sprite>("UI/Skin/Knob.psd"); im.raycastTarget = false;
        im.color = new Color(1f, 1f, 1f, 0.95f);
        var rt = (RectTransform)go.transform; rt.sizeDelta = new Vector2(24f, 24f); rt.localRotation = Quaternion.Euler(0f, 0f, 45f);
        var o = go.AddComponent<Outline>(); o.effectColor = new Color(0f, 0f, 0f, 0.8f); o.effectDistance = new Vector2(2f, -2f);
        return rt;
    }

    /// <summary>
    /// Fabrica un arma en el inventario del juego (abrir, arrastrar dos objetos a CREAR ARMA, pulsar el resultado,
    /// cerrar) y, sin corte, sale a pegar con ella.
    /// </summary>
    static void CrafteoToma(string toma, string a, string b, string res, string[] bichos, bool cargado, float alcance, float x, float z, float yaw)
    {
        var d = Listo(); if (d == null) return;
        d.Hora(16.6f);
        var inv = ControladorInventario.Instance;
        QuitarArmas();
        Vector3 c = S(x, z); Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        d.QuitarPapeles(c, 40f);
        d.Tele(c + Vector3.up * 0.2f, yaw);
        var lista = new List<GameObject>();
        RectTransform cursor = null; Canvas lienzo = null;
        d.En(-1.2f, () => { QuitarArmas(); d.Dar(a); d.Dar(b); d.Dar("Palo"); d.Dar("Tuerca"); });
        d.En(0.08f, () =>
        {
            lienzo = inv.inventarioUI.GetComponentInParent<Canvas>().rootCanvas;
            d.canvasVisibles.Add(lienzo.name); lienzo.enabled = true;         // el inventario si se ve (solo mientras esta abierto)
            cursor = CursorFalso(d, lienzo); cursor.position = new Vector2(Screen.width * 0.5f, Screen.height * 0.3f);
        });
        d.En(-0.9f, () => d.CamSeguir(new Vector3(2.3f, 1.8f, -3.9f), R(yaw, 0f, 1.1f, 1.8f), 52f, yaw, 0.22f));
        d.En(0.10f, () => d.Pulsar(Controles.Accion.Inventario));           // abre el cuaderno
        Arrastrar(d, 0.55f, 0.42f, () => Casilla(inv, a), () => inv.craftInputSlots[0], () => cursor);
        d.En(0.54f, () => { if (!inv.IsOpen) inv.ToggleInventario(); });
        Arrastrar(d, 1.10f, 0.42f, () => Casilla(inv, b), () => inv.craftInputSlots[1], () => cursor);
        d.En(1.62f, () => { if (cursor != null) cursor.position = inv.craftResultSlot.transform.position; });
        d.En(1.80f, () => { Crafteo.Craftear(inv); SonidosJuice.Tocar(SonidosJuice.GolpeFuerte, d.Jugador.position, 0.7f); });
        d.En(2.25f, () => { if (inv.IsOpen) d.Pulsar(Controles.Accion.Inventario); });
        d.En(2.40f, () =>
        {
            if (inv.IsOpen) inv.ToggleInventario();
            if (cursor != null) cursor.gameObject.SetActive(false);
            if (lienzo != null) { d.canvasVisibles.Remove(lienzo.name); lienzo.enabled = false; }     // y el HUD vuelve a esconderse
            Armas.Instancia.Equipar(Armas.Buscar(res));
            for (int i = 0; i < bichos.Length; i++)
            {
                Vector3 p = c + q * new Vector3((i % 2 == 0 ? 1.5f : -1.8f) * i, 0f, 7f + i * 4.5f);
                var g = d.Clonar(DirectorTrailer.Bicho(bichos[i]).gameObject, S(p.x, p.z) + Vector3.up * 0.2f, yaw + 180f, true);
                Enfurecer(d, g, 0.9f);
                g.GetComponent<RatHealth>().EscalarVida(0.04f); lista.Add(g);
            }
        });
        d.En(2.45f, () => d.CamSeguirViaje(new Vector3(-2.0f, 1.6f, -4.3f), R(yaw, 0f, 1.1f, 1.8f), 50f, 3.4f, yaw + 12f));
        Pelear(d, lista, 2.6f, 6f, 0.1f, alcance - 0.5f, alcance, cargado);      // va a por ellos: nada de quedarse tieso
        d.Rodar(toma, 6f, 1.5f);
    }

    [MenuItem(M + "i1 Inventario: lapiz + navaja = lanza, y a pegar")]
    public static void CrafteoLanza() { CrafteoToma("i1_crafteo_lanza", "Lapiz", "Navaja", "Lanza", new[] { "Araña negra", "Araña negra", "Araña negra" }, false, 3.4f, 22f, -27f, 180f); }
    [MenuItem(M + "i2 Inventario: borrador + chincheta = mazo, y a pegar")]
    public static void CrafteoMazo() { CrafteoToma("i2_crafteo_mazo", "Borrador", "Chincheta", "Mazo", new[] { "Cochinilla", "Cochinilla", "Cochinilla" }, true, 2.9f, 22f, -27f, 180f); }

    [MenuItem(M + "w1 Orbita: cambia de arma y pega (4 armas)")]
    public static void Orbita()
    {
        var d = Listo(); if (d == null) return;
        d.Hora(16.6f);
        QuitarArmas();
        float yaw = 180f; Vector3 c = S(22f, -27f); Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        d.QuitarPapeles(c, 40f);
        d.Tele(c + Vector3.up * 0.2f, yaw);
        var lista = new List<GameObject>();
        d.En(-1.3f, () => { QuitarArmas(); foreach (var id in new[] { "Lanza", "Hacha", "Mazo", "MartilloCuerno" }) d.Dar(id); });
        d.En(-0.8f, () => Armas.Instancia.Equipar(Armas.Buscar("Lanza")));
        // la camara rodea despacio al nino por detras (de un hombro al otro: nunca se le ve la cara)
        d.En(-0.9f, () => d.CamSeguir(new Vector3(0f, 1.9f, -5.0f), R(yaw, 0f, 1.1f, 1.6f), 54f, yaw - 62f, 0.25f));
        d.En(0f, () => d.CamSeguirViaje(new Vector3(0f, 1.9f, -5.0f), R(yaw, 0f, 1.1f, 1.6f), 54f, 9f, yaw + 62f));
        string[] tipos = { "Araña negra", "Escarabajo rinoceronte", "Cochinilla", "Ciempies", "Araña negra", "Cochinilla", "Escarabajo rinoceronte", "Ciempies" };
        for (int i = 0; i < tipos.Length; i++)
        {
            int k = i;
            d.En(-0.4f + k * 1.15f, () =>
            {
                Vector3 p = d.Jugador.position + q * new Vector3((k % 2 == 0 ? 3.5f : -3.5f), 0f, 9f);
                var g = d.Clonar(DirectorTrailer.Bicho(tipos[k]).gameObject, S(p.x, p.z) + Vector3.up * 0.2f, yaw + 180f, true);
                Enfurecer(d, g, 1.0f);
                g.GetComponent<RatHealth>().EscalarVida(0.04f); lista.Add(g);
            });
        }
        foreach (float t in new[] { 2.2f, 4.5f, 6.8f }) d.En(t, () => d.Pulsar(Controles.Accion.CambiarArma));   // cambia de arma como en el juego
        Pelear(d, lista, 0.2f, 9f, 0.1f, 2.2f, 3.0f, false);
        d.Rodar("w1_orbita", 9f, 1.6f);
    }

    // ================================================================== B: los 4 escenarios (sin jugador)
    /// <summary>Busca sola un encuadre libre alrededor de un punto: la direccion mas despejada y un arco corto.</summary>
    static void EscenarioToma(string toma, Vector3 centro, float alto, float dur, float fov, float radioMax = 18f, float relleno = 0f)
    {
        var d = Listo(); if (d == null) return;
        Partida.Dif = Dificultad.Pacifico; d.Hora(12f);
        Vector3 suelo = DirectorTrailer.Suelo(centro.x, centro.z, centro.y + 2.5f, 14f);
        d.Tele(suelo + Vector3.up * 0.2f, 0f);
        d.OcultarJugador(true);
        Vector3 C = suelo + Vector3.up * alto;
        float mejor = 0f; int mk = 0; var dist = new float[36];
        for (int k = 0; k < 36; k++)
        {
            Vector3 dir = Quaternion.Euler(0f, k * 10f, 0f) * Vector3.forward; RaycastHit h;
            dist[k] = Physics.SphereCast(C, 0.6f, dir, out h, 60f, ~0, QueryTriggerInteraction.Ignore) ? h.distance : 60f;
        }
        for (int k = 0; k < 36; k++)
        {
            float v = Mathf.Min(dist[k], dist[(k + 1) % 36], dist[(k + 35) % 36], dist[(k + 2) % 36]);
            if (v > mejor) { mejor = v; mk = k; }
        }
        float r = Mathf.Clamp(mejor - 1.5f, 3f, radioMax);
        Vector3 p0 = C + Quaternion.Euler(0f, mk * 10f - 8f, 0f) * Vector3.forward * r + Vector3.up * 0.6f;
        Vector3 p1 = C + Quaternion.Euler(0f, mk * 10f + 10f, 0f) * Vector3.forward * (r * 0.85f) + Vector3.up * 1.4f;
        if (relleno > 0f)
        {
            var luz = d.Temporal(new GameObject("Trailer_LuzRelleno")).AddComponent<Light>();     // los tuneles son muy oscuros para video
            luz.type = LightType.Point; luz.color = new Color(1f, 0.9f, 0.75f); luz.intensity = relleno; luz.range = 30f;
            luz.transform.position = C + Vector3.up * 2.5f;
        }
        d.mano = 0.02f;
        d.CamFija(p0, C, fov);
        d.En(0f, () => d.CamViaje(p1, C + Vector3.up * 0.4f, fov - 4f, dur, DirectorTrailer.Lineal));
        d.Rodar(toma, dur, 1.2f);
    }

    [MenuItem(M + "e1 Escenario: el aula")]
    public static void EscAula()
    {
        var d = Listo(); if (d == null) return;
        Partida.Dif = Dificultad.Pacifico; d.Hora(16.8f);
        d.Tele(L(0f, 1.05f, -6f), YawCab); d.OcultarJugador(true);
        var rnd = new System.Random(4);
        string[] quien = { "Hormigas", "Escarabajo rinoceronte", "Cochinilla", "Hormigas", "Ciempies", "Cochinilla" };
        var grupo = new List<GameObject>();
        for (int i = 0; i < quien.Length; i++)
        {
            Vector3 p = S(-34f + i * 4.2f, 22f + (float)rnd.NextDouble() * 18f);
            var o = DirectorTrailer.Bicho(quien[i]); if (o != null) grupo.Add(d.Clonar(o.gameObject, p + Vector3.up * 0.2f, (float)rnd.NextDouble() * 360f, false));
        }
        d.separar.AddRange(grupo);
        d.mano = 0.015f;
        d.CamFija(new Vector3(-36f, 1.3f, 48f), new Vector3(-10f, 3f, 10f), 62f);
        d.En(0f, () => d.CamViaje(new Vector3(-37f, 3.4f, 49.5f), new Vector3(-4f, 5f, -2f), 60f, 4f, DirectorTrailer.Suave));
        d.Rodar("e1_aula", 4f, 1.5f);
    }

    [MenuItem(M + "e2 Escenario: el arbol y la colmena")]
    public static void EscArbol() { EscenarioToma("e2_arbol", new Vector3(-189f, 124.5f, -137f), 2.2f, 6.5f, 62f); }
    [MenuItem(M + "e3 Escenario: el hormiguero")]
    public static void EscHormiguero() { EscenarioToma("e3_hormiguero", new Vector3(113f, -39.5f, 69f), 1.0f, 6.5f, 60f, 8f, 40f); }
    [MenuItem(M + "e4 Escenario: la cloaca")]
    public static void EscCloaca() { EscenarioToma("e4_cloaca", new Vector3(150f, -33f, 232f), 2.0f, 6.5f, 64f, 14f, 30f); }

    // ================================================================== C: los cuatro colosos
    static void Desellar()
    {
        // los jefes van en orden en la campana; para grabar se pelea con cualquiera
        if (Campana.Instancia != null) Campana.Instancia.Orden.Clear();
        RatHealth.Inmune = null;
    }

    [MenuItem(M + "c1 Bolita te persigue por la feria, a cuatro patas")]
    public static void Bolita()
    {
        var d = Listo(); if (d == null) return;
        d.Hora(16.6f); Arma(d, null);
        Partida.Dif = Dificultad.Pacifico;
        var hl = Hamsterlandia.Instancia; var b = hl.bolita;
        hl.Restaurar(7);
        DirectorTrailer.Campo(b, "alAtrapar", null);        // en el trailer no llega a atraparte
        foreach (var au in b.GetComponentsInChildren<AudioSource>(true)) au.mute = true;   // sin chillidos
        int[] ruta = { 149, 157, 166, 174, 178, 183, 187, 198, 199, 200, 201, 202, 203 };
        var pts = new Vector3[ruta.Length]; for (int i = 0; i < ruta.Length; i++) pts[i] = b.nodos[ruta[i]];
        d.Tele(b.nodos[144] + Vector3.up * 0.3f, 90f);
        d.mano = 0.03f;
        d.En(-1.1f, () => b.AparecerEn(107, Vector3.right));
        d.En(-0.9f, () => b.Perseguir(d.Jugador, 5.0f));
        d.En(-0.45f, () => d.Ruta(pts, true, 1.0f));
        // la camara va por encima del lomo del hamster (galopa a cuatro patas) y, delante, el nino huyendo
        Vector3 cp = Vector3.zero, cv = Vector3.zero; bool ini = false;
        for (int i = -60; i < 300; i++)
            d.En(i / 60f, () =>
            {
                Vector3 f = b.transform.forward; f.y = 0f; f.Normalize();
                Vector3 w = b.transform.position - f * 8.5f + Vector3.up * 9.5f;
                if (!ini) { cp = w; ini = true; }
                cp = Vector3.SmoothDamp(cp, w, ref cv, 0.35f, 9999f, 1f / 60f);
                Vector3 m = Vector3.Lerp(b.transform.position + Vector3.up * 2.0f, d.Jugador.position + Vector3.up * 1.0f, 0.62f);
                d.CamFija(cp, m, 60f);
            });
        d.Rodar("c1_bolita", 5f, 1.3f);
    }

    static void Duelo(DirectorTrailer d, string toma, GameObject jefe, Vector3 inicio, float yaw, string arma, Vector3 offset, float fov, float altoMira, float distancia, float alcance, bool cargado, float dur, float previo)
    {
        Desellar();
        jefe.GetComponent<RatHealth>().Heal(99999f);
        d.Tele(inicio + Vector3.up * 0.3f, yaw);
        Arma(d, arma);
        d.mano = 0.035f;
        d.canvasVisibles.Remove("DestelloPantalla");       // sin el fogonazo rojo de cuando te pegan
        var lista = new List<GameObject> { jefe };
        // camara de duelo: siempre detras del jugador en la linea hacia el jefe, mirando al jefe
        d.En(-previo + 0.1f, () => { d.CamSeguir(offset, new Vector3(0f, 1.2f, 0f), fov, yaw, 0.2f); d.miraA = jefe.transform; d.miraAOffset = Vector3.up * altoMira; d.sigSuaveYaw = 0.45f; });
        Pelear(d, lista, -previo + 0.3f, dur, 0.15f, distancia, alcance, cargado, true);
        d.Rodar(toma, dur, previo);
    }

    [MenuItem(M + "c2 Reina Abeja: se lanza en picado, la esquivas y la rematas")]
    public static void ReinaAbejaToma()
    {
        var d = Listo(); if (d == null) return;
        var ra = UnityEngine.Object.FindAnyObjectByType<ReinaAbeja>(); Vector3 c = ra.centroCamara;
        Desellar(); ra.GetComponent<RatHealth>().Heal(99999f);
        Vector3 p = DirectorTrailer.Suelo(c.x + 9f, c.z + 2f, c.y + 4f, 12f);
        d.Tele(p + Vector3.up * 0.3f, -90f);
        Arma(d, "Lanza");
        d.mano = 0.035f;
        d.canvasVisibles.Remove("DestelloPantalla");
        // fallo del juego: el modelo de la reina se da la vuelta y vuela de espaldas. Aqui se le fija el sentido cada fotograma.
        var mv = ra.GetComponentInChildren<ModeloVivo>();
        for (int i = -150; i < 330; i++)
            d.En(i / 60f, () => { if (mv != null) { DirectorTrailer.Campo(mv, "signo", 1f); DirectorTrailer.Campo(mv, "calibrado", 1f); } });
        d.En(-2.3f, () =>
        {
            DirectorTrailer.Privado(ra, "Despertar");
            foreach (var cd in new[] { "cdPicada", "cdAguijon", "cdLlamado", "cdVendaval" }) DirectorTrailer.Campo(ra, cd, 99f);   // ataca cuando lo diga la toma
            d.CamSeguir(new Vector3(1.6f, 1.9f, -5.6f), new Vector3(0f, 1.2f, 0f), 64f, -90f, 0.2f);
            d.miraA = ra.transform; d.miraAOffset = Vector3.up * 0.5f; d.sigSuaveYaw = 0.45f;
        });
        Action alJefe = () => { Vector3 v = ra.transform.position - d.Jugador.position; d.sigYaw = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg; };
        for (float t = -2.2f; t < 5.4f; t += 0.1f) d.En(t, alJefe);
        for (float t = -2.2f; t < 1.0f; t += 0.2f) d.En(t, () => d.Encarar(ra.transform.position));
        d.En(0.15f, () => ra.StartCoroutine((IEnumerator)DirectorTrailer.Privado(ra, "Picada")));    // tiembla 0.6 s y se lanza
        d.En(0.95f, () => { Vector3 lado = Vector3.Cross(Vector3.up, (ra.transform.position - d.Jugador.position).normalized); Vector3 q = d.Jugador.position + lado * 6.5f; d.Ir(DirectorTrailer.Suelo(q.x, q.z, q.y + 3f, 8f), true, 0.5f); });   // la esquiva
        var lista = new List<GameObject> { ra.gameObject };
        Pelear(d, lista, 1.9f, 5.4f, 0.12f, 3.3f, 5.5f, false, true);     // queda aturdida en el suelo: a por ella
        d.Rodar("c2_reina_abeja", 5.4f, 2.5f);
    }

    [MenuItem(M + "c3 Reina Hormiga")]
    public static void ReinaHormigaToma() { ReinaHormigaDur("c3_reina_hormiga", 7f); }

    public static void ReinaHormigaDur(string toma, float dur)
    {
        var d = Listo(); if (d == null) return;
        var q = UnityEngine.Object.FindAnyObjectByType<ReinaHormiga>();
        // fallo del juego: las obreras que entran por tuneles altos cruzan la camara por el aire. Fuera de plano.
        Action sinVoladoras = () =>
        {
            foreach (var h in UnityEngine.Object.FindObjectsByType<HormigaNido>(FindObjectsInactive.Exclude))
            {
                if ((h.transform.position - q.transform.position).sqrMagnitude > 60f * 60f) continue;
                if (!Physics.Raycast(h.transform.position + Vector3.up * 0.4f, Vector3.down, 1.8f, ~0, QueryTriggerInteraction.Ignore)) d.OcultarObjeto(h.gameObject);
                else if (!d.separar.Contains(h.gameObject)) d.separar.Add(h.gameObject);
            }
        };
        for (float t = -1.2f; t < dur; t += 0.25f) d.En(t, sinVoladoras);
        Duelo(d, toma, q.gameObject, new Vector3(190f, -94.2f, 199f), 45f, "Hacha", new Vector3(1.9f, 2.6f, -4.6f), 60f, 2.2f, 8f, 10.5f, false, dur, 1.3f);
    }

    [MenuItem(M + "c4 Rey Rata")]
    public static void ReyRataToma() { ReyRataDur("c4_rey_rata", 5f); }

    public static void ReyRataDur(string toma, float dur)
    {
        var d = Listo(); if (d == null) return;
        var q = UnityEngine.Object.FindAnyObjectByType<ReyRata>();
        // sin empujon (lo recibe un muneco) y sin la luz roja de los ojos, que manchaba de rojo el plano
        var muneco = d.Temporal(new GameObject("Trailer_MunecoEmpuje")); var mcc = muneco.AddComponent<CharacterController>();
        muneco.transform.position = new Vector3(0f, -500f, 0f);
        DirectorTrailer.Campo(q, "ccJugador", mcc);
        foreach (var l in q.GetComponentsInChildren<Light>(true)) if (l.name == "BrilloOjos") l.enabled = false;
        var luz = d.Temporal(new GameObject("Trailer_LuzRelleno")).AddComponent<Light>();     // la cloaca es muy oscura para video
        luz.type = LightType.Point; luz.color = new Color(1f, 0.86f, 0.7f); luz.intensity = 55f; luz.range = 38f;
        luz.transform.position = new Vector3(292f, -33f, 200f);
        // el modelo de la rata no trae animacion de ataque: se usa su arranque de carrera como mordisco (solo en la toma)
        try
        {
            DirectorTrailer.Campo(ModeloVivo.Defs["Rata"], "ataque", "run_start_A");
            var mvR = q.GetComponentInChildren<ModeloVivo>();
            if (mvR != null)
            {
                var go = mvR.gameObject; float aj = mvR.ajusteEscala, dist = mvR.distanciaVisible;
                UnityEngine.Object.DestroyImmediate(mvR);
                ModeloVivo.Vestir(go, "Rata", aj, true, dist);
            }
        }
        catch (Exception ex) { Debug.LogWarning("[Trailer] Sin animacion de ataque para la rata: " + ex.Message); }
        Duelo(d, toma, q.gameObject, new Vector3(286f, -42.2f, 194f), 45f, "MartilloCuerno", new Vector3(2.0f, 1.3f, -4.6f), 64f, 3.6f, 9f, 12f, true, dur, 1.6f);
    }

    // ================================================================== C/D: la hecatombe (60 bichos, no 450)
    static Hecatombe Hecatombe(DirectorTrailer d)
    {
        var go = GameObject.Find("HecatombeTrailer");
        if (go == null) { go = new GameObject("HecatombeTrailer"); go.AddComponent<Hecatombe>(); }
        var h = go.GetComponent<Hecatombe>();
        // sin oleadas ni eventos al azar: los dispara la toma cuando toca
        DirectorTrailer.Campo(h, "proxEvento", 9999f); DirectorTrailer.Campo(h, "proxOleada", 9999f);
        return h;
    }

    [MenuItem(M + "h1 POV de bicho: persiguen al nino")]
    public static void PovBicho()
    {
        var d = Listo(); if (d == null) return;
        d.Hora(16.6f); Arma(d, "Mazo");
        Vector3 a = S(27f, -33f), b = S(-36f, -33f);
        d.QuitarPapeles((a + b) * 0.5f, 60f);
        d.Tele(a + Vector3.up * 0.3f, -90f);
        Horda(d, 30, 11, Plaga, r => new Vector3(32f + (float)r.NextDouble() * 26f, 0f, -44f + (float)r.NextDouble() * 22f), 1.0f, 1.3f);
        d.mano = 0.07f;
        d.En(-0.7f, () => d.CamSeguir(new Vector3(0.6f, 3.6f, -9.5f), new Vector3(0f, 0.6f, 0f), 70f, -90f, 0.25f));
        d.En(-0.5f, () => d.Ir(b, true));
        d.Rodar("h1_pov_bicho", 4.6f, 0.9f);
    }

    [MenuItem(M + "h2 POV del nino: se le vienen encima")]
    public static void PovNino()
    {
        var d = Listo(); if (d == null) return;
        d.Hora(16.6f); Arma(d, "Mazo");
        Vector3 c = S(20f, -33f);
        d.Tele(c + Vector3.up * 0.3f, 90f);
        var lista = Horda(d, 28, 8, Plaga, r => c + Quaternion.Euler(0f, 90f - 55f + (float)r.NextDouble() * 110f, 0f) * Vector3.forward * (13f + (float)r.NextDouble() * 24f), 0.9f, 1.25f, 0.5f, c);
        d.mano = 0.04f; d.camColision = false;
        d.En(-0.5f, () => { d.OcultarJugador(true, true); d.CamSeguir(new Vector3(0.15f, 1.9f, -0.2f), R(90f, 0f, 1.0f, 8f), 82f, 90f, 0.04f); });
        for (float t = 0.9f; t < 5f; t += 0.7f) d.En(t, () => d.GolpeCargado());
        d.Rodar("h2_pov_nino", 5f, 0.6f);
    }

    [MenuItem(M + "h3 Rodeado por 45 bichos: pelea y grua")]
    public static void Rodeado()
    {
        var d = Listo(); if (d == null) return;
        d.Hora(16.6f); Arma(d, "Mazo");
        Vector3 c = S(24f, -33f);
        d.QuitarPapeles(c, 45f);
        d.Tele(c + Vector3.up * 0.3f, 90f);
        var lista = Horda(d, 45, 5, Plaga, r => c + Quaternion.Euler(0f, (float)r.NextDouble() * 360f, 0f) * Vector3.forward * (12f + (float)r.NextDouble() * 24f), 0.8f, 1.15f, 0.6f, c);
        d.mano = 0.04f;
        d.En(-0.6f, () => d.CamSeguir(new Vector3(1.8f, 2.6f, -6.0f), new Vector3(0f, 1.0f, 0f), 60f, 60f, 0.25f));
        d.En(0.0f, () => d.CamSeguirViaje(new Vector3(-1.5f, 2.4f, -6.0f), new Vector3(0f, 1.0f, 0f), 60f, 3.6f, 100f));
        d.En(3.6f, () => { d.camColision = false; d.CamSeguirViaje(new Vector3(0f, 15f, -13f), Vector3.zero, 64f, 3.6f, 140f); });
        Pelear(d, lista, -0.3f, 8f, 0.15f, 2.4f, 4.2f, true);
        d.Rodar("h3_rodeado", 8f, 0.7f);
    }

    [MenuItem(M + "s17 Borrador gigante")]
    public static void Borrador()
    {
        var d = Listo(); if (d == null) return;
        d.Hora(16.6f); Arma(d, "Lanza");
        var h = Hecatombe(d);
        d.QuitarPapeles(S(10f, -33f), 60f);
        d.Tele(S(34f, -33f) + Vector3.up * 0.3f, -90f);
        Horda(d, 20, 3, Plaga, r => new Vector3(42f + (float)r.NextDouble() * 24f, 0f, -43f + (float)r.NextDouble() * 24f), 0.75f, 0.75f);
        d.mano = 0.04f;
        d.En(-0.5f, () => { d.CamSeguir(new Vector3(1.8f, 1.1f, -4.6f), new Vector3(-6f, 1.6f, 0f), 64f, -90f, 0.2f); d.Ir(S(-10f, -33f), true); });
        d.En(0.0f, () => DirectorTrailer.Privado(h, "BorradorGigante"));    // rueda hacia el jugador
        d.En(1.35f, () => d.Ir(S(10f, -27.5f), true));                      // lo esquiva por un lado
        d.En(1.9f, () => d.Ir(S(-15f, -29f), true));
        d.Rodar("s17_borrador", 4.5f, 0.8f);
    }

    // ================================================================== el chiste y el final
    [MenuItem(M + "g1 Fogata de noche con invitados (tambien puedes cocinar)")]
    public static void Fogata()
    {
        var d = Listo(); if (d == null) return;
        Partida.Dif = Dificultad.Pacifico;
        d.Hora(21.3f); Arma(d, null);
        var camp = UnityEngine.Object.FindAnyObjectByType<Campfire>();
        Vector3 f = camp.transform.position;
        d.QuitarPapeles(f, 30f);
        d.Dar("Carne", 3); camp.Empezar();
        Vector3 k = S(f.x + 2.6f, f.z + 0.8f);
        d.Tele(k + Vector3.up * 0.2f, 0f); d.Encarar(f);
        Vector3 atras = (k - f); atras.y = 0f; atras.Normalize(); Vector3 lado = Vector3.Cross(Vector3.up, atras);
        // los mismos que antes querian comerselo, ahora sentados al fuego esperando la cena
        string[] quien = { "Rata guardiana", "Escarabajo rinoceronte", "Cochinilla", "Hormigas", "Araña negra" };
        float[] ang = { 150f, 110f, 215f, 255f, 75f }; float[] rad = { 6.2f, 5.2f, 4.6f, 5.0f, 6.0f };
        float baseYaw = Mathf.Atan2(atras.x, atras.z) * Mathf.Rad2Deg;
        for (int i = 0; i < quien.Length; i++)
        {
            Vector3 p = f + Quaternion.Euler(0f, baseYaw + ang[i], 0f) * Vector3.forward * rad[i];
            p = S(p.x, p.z);
            Figurante(d, quien[i], p, Yaw(p, f));
        }
        var luz = d.Temporal(new GameObject("Trailer_LuzFogata")).AddComponent<Light>();     // que el fuego alcance a los invitados
        luz.type = LightType.Point; luz.color = new Color(1f, 0.62f, 0.3f); luz.intensity = 14f; luz.range = 13f;
        luz.transform.position = f + Vector3.up * 1.6f;
        d.mano = 0.008f;
        Vector3 c0 = k + atras * 5.2f + lado * 1.2f + Vector3.up * 3.0f, mira = f + Vector3.up * 0.7f;
        d.CamFija(c0, mira, 50f);
        d.En(0f, () => d.CamViaje(c0 - atras * 1.2f + lado * 0.8f, mira, 46f, 9f, DirectorTrailer.Lineal));
        d.En(8.9f, () => camp.Detener());
        d.Rodar("g1_fogata", 9f, 2.5f);
    }

    [MenuItem(M + "f1 El final: la maquina de crecimiento, siempre de espaldas (rodar la ultima)")]
    public static void Final()
    {
        var d = Listo(); if (d == null) return;
        Partida.Dif = Dificultad.Pacifico;
        d.Hora(17.3f); Arma(d, null);
        var m = MaquinaCrecimiento.Instancia;
        // fuera de plano: las manchas de pared (se ven a traves del cristal como manchas dentro de la capsula) y las
        // flores que cuelgan del techo (vistas desde la altura del nino grande parecen flotar)
        d.OcultarDecorado(r => r.name == "WallPatch" || (r.name.Contains("periwinkle") && r.bounds.center.y > 25f));
        var cam = Camera.main;
        d.cam = null;                                   // primer plano: la camara de la cinematica del juego (la cabina por fuera)
        d.mano = 0.02f;
        d.En(-0.3f, () => { m.Restaurar(4); d.Tele(m.transform.TransformPoint(0f, 1.05f, -2f), m.transform.eulerAngles.y); });
        for (float t = -0.2f; t < 30f; t += 0.1f)
            d.En(t, () =>
            {
                foreach (var au in UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude))
                    if (au.clip != null && au.clip.name == "Final_Musica") au.mute = true;
            });
        // a partir de aqui, camaras propias: la cinematica ensena la cara del nino y aqui va siempre de espaldas
        d.En(5.8f, () => { d.cam = cam; d.CamFija(L(1.7f, 2.2f, -6.8f), L(0f, 5f, 4f), 52f); d.CamViaje(L(1.1f, 1.9f, -5.4f), L(0f, 10f, 4f), 48f, 6f, DirectorTrailer.Lineal); });
        d.En(11.8f, () => { d.CamFija(L(-12f, 5f, -34f), L(0f, 12f, 0f), 54f); d.CamViaje(L(-16f, 9f, -46f), L(0f, 20f, 0f), 54f, 6.5f, DirectorTrailer.Lineal); });
        d.En(19.0f, () => { d.CamFija(L(9.5f, 36.5f, 11f), L(-2f, 4f, 105f), 62f); d.CamViaje(L(9f, 37f, 13f), L(-2f, 2f, 110f), 62f, 11f, DirectorTrailer.Suave); });
        d.Rodar("f1_final", 30f, 0.5f);
    }
}
