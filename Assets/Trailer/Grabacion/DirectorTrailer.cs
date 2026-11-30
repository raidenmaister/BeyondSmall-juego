#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Director del trailer (solo editor, solo mientras se graba): piloto automatico + camaras + linea de tiempo.
///  - "Juega" por codigo: simula las teclas a traves de Controles.Simulada, asi el personaje se mueve con su
///    propio PlayerController, sus animaciones y su juice (nada de animaciones falsas).
///  - Camaras propias (fija, viaje, seguimiento) moviendo la Main Camera con el CinemachineBrain apagado.
///  - Linea de tiempo por fotogramas (60 fps fijos con Time.captureFramerate): cada toma sale igual siempre.
///  - Avisa al grabador del editor (GrabadorTrailer) para que Unity Recorder empiece y pare.
/// No toca la escena guardada ni las preferencias: todo se restaura en Restaurar() / al salir del Play.
/// Las tomas estan en Assets/Trailer/Editor/TomasTrailer.cs.
/// </summary>
[DefaultExecutionOrder(-200)]
public class DirectorTrailer : MonoBehaviour
{
    public const int Fps = 60;
    public static DirectorTrailer I { get; private set; }

    /// <summary>Los pone el grabador del editor: empezar (ruta sin extension) y parar Unity Recorder.</summary>
    public static Action<string> EmpezarRecorder;
    public static Action PararRecorder;
    /// <summary>Clave de SessionState: mientras esta puesta, el Play directo se salta la intro de despertar.</summary>
    public const string ClaveSesion = "trailer_grabando";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() { I = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void SaltarIntro()
    {
        if (UnityEditor.SessionState.GetBool(ClaveSesion, false)) Ajustes.IntroPendiente = false;
    }

    // ------------------------------------------------------------------ referencias
    public PlayerController pc;
    public CharacterController cc;
    public PlayerHealth vida;
    public PlayerStamina stamina;
    public Camera cam;
    public Transform rumbo;                 // sustituye a la camara como referencia de direccion del jugador
    public Transform Jugador => pc.transform;

    public bool invulnerable = true, staminaInfinita = true, ocultarHud = true;
    /// <summary>Con false, el hambre corre como en el juego (toma de cocinar y comer).</summary>
    public bool sinHambre = true;
    /// <summary>Canvas que se siguen viendo con el HUD oculto (juice que forma parte de la accion).</summary>
    public readonly HashSet<string> canvasVisibles = new HashSet<string> { "NumerosDanio", "DestelloPantalla" };

    // estado a restaurar
    Behaviour brain;
    Transform camJugadorOriginal;
    int oAutoguardado; Dificultad oDif; bool oTrailer; float oFov, oNear, oFar;
    readonly List<Canvas> canvasOcultos = new List<Canvas>();
    readonly List<UnityEngine.Object> temporales = new List<UnityEngine.Object>();
    bool preparado;
    GameObject avisosSuelo;

    public static DirectorTrailer Asegurar()
    {
        if (I != null) return I;
        var go = new GameObject("DirectorTrailer");
        I = go.AddComponent<DirectorTrailer>();
        I.Preparar();
        return I;
    }

    void Preparar()
    {
        Application.runInBackground = true;
        var intro = GameObject.Find("IntroDespertar"); if (intro != null) Destroy(intro);
        var vi = GameObject.Find("VolumenIntro"); if (vi != null) Destroy(vi);
        Controles.Bloqueado = false; AudioListener.pause = false; Time.timeScale = 1f;

        // nada de guardar partidas mientras se graba
        Partida.RanuraActual = -1;
        oAutoguardado = Ajustes.AutoguardadoMin; Ajustes.AutoguardadoMin = 0;
        oDif = Partida.Dif;
        oTrailer = Ajustes.Trailer; Ajustes.Trailer = true; Ajustes.Aplicar();   // sin Guardar(): no toca PlayerPrefs

        pc = FindAnyObjectByType<PlayerController>();
        cc = pc.GetComponent<CharacterController>();
        vida = pc.GetComponent<PlayerHealth>();
        stamina = pc.GetComponent<PlayerStamina>();
        cam = Camera.main;
        oFov = cam.fieldOfView; oNear = cam.nearClipPlane; oFar = cam.farClipPlane;

        foreach (var mb in cam.GetComponents<Behaviour>())
            if (mb.GetType().Name == "CinemachineBrain") { brain = mb; mb.enabled = false; }
        rumbo = new GameObject("RumboPiloto").transform;
        rumbo.SetParent(transform, false);
        camJugadorOriginal = pc.cameraTransform;
        pc.cameraTransform = rumbo;
        rumbo.rotation = Quaternion.Euler(0f, pc.transform.eulerAngles.y, 0f);

        // los carteles flotantes de "E: recoger" no salen en el trailer
        if (FloorItemPromptManager.Instance != null) { avisosSuelo = FloorItemPromptManager.Instance.gameObject; avisosSuelo.SetActive(false); }

        ModeloVivo.SiempreVisible = true;       // los bichos lejanos tambien se ven y se animan
        Controles.Simulada = Simular;
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        camPos = cam.transform.position; camMira = pc.transform.position + Vector3.up; camFov = cam.fieldOfView;
        preparado = true;
    }

    void OnDestroy() { Restaurar(); if (I == this) I = null; }

    /// <summary>Deja el juego como estaba (lo que se pueda sin salir del Play; salir del Play restaura la escena).</summary>
    public void Restaurar()
    {
        if (!preparado) return;
        preparado = false;
        Time.captureFramerate = 0;
        Controles.Simulada = null;
        ModeloVivo.SiempreVisible = false;
        if (pc != null) pc.cameraTransform = camJugadorOriginal;
        if (brain != null) brain.enabled = true;
        if (avisosSuelo != null) avisosSuelo.SetActive(true);
        if (cam != null) { cam.fieldOfView = oFov; cam.nearClipPlane = oNear; cam.farClipPlane = oFar; }
        foreach (var c in canvasOcultos) if (c != null) c.enabled = true;
        canvasOcultos.Clear();
        foreach (var t in temporales) if (t != null) Destroy(t);
        temporales.Clear();
        foreach (var r in jugadorOculto) if (r != null) r.enabled = true;
        jugadorOculto.Clear();
        MostrarDecorado(); separar.Clear(); radios.Clear();
        Ajustes.AutoguardadoMin = oAutoguardado;
        Partida.Dif = oDif;
        Ajustes.Trailer = oTrailer; Ajustes.Aplicar();
    }

    // jugador invisible (planos de escenario y primera persona): solo apaga renderers, se restaura solo
    readonly List<Renderer> jugadorOculto = new List<Renderer>();
    public void OcultarJugador(bool ocultar, bool dejarArma = false)
    {
        foreach (var r in jugadorOculto) if (r != null) r.enabled = true;
        jugadorOculto.Clear();
        if (!ocultar) return;
        GameObject arma = Armas.Instancia != null ? Leer(Armas.Instancia, "modelo") as GameObject : null;
        foreach (var r in pc.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled) continue;
            if (dejarArma && arma != null && r.transform.IsChildOf(arma.transform)) continue;
            r.enabled = false; jugadorOculto.Add(r);
        }
    }

    // decorado que se apaga para una toma (hojas de papel sin colision, manchas de pared...): se restaura solo
    readonly List<Renderer> decoradoOculto = new List<Renderer>();
    readonly List<GameObject> objetosOcultos = new List<GameObject>();
    public int OcultarDecorado(Func<Renderer, bool> cual)
    {
        int n = 0;
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            if (r.enabled && cual(r)) { r.enabled = false; decoradoOculto.Add(r); n++; }
        return n;
    }
    /// <summary>Las hojas de papel del suelo no tienen colision y el jugador se hunde en ellas: fuera de plano.</summary>
    public int QuitarPapeles(Vector3 centro, float radio)
    {
        float r2 = radio * radio;
        return OcultarDecorado(r => r.name == "Paper" && (r.bounds.center - centro).sqrMagnitude < r2);
    }
    public void OcultarObjeto(GameObject g) { if (g != null && g.activeSelf) { g.SetActive(false); objetosOcultos.Add(g); } }
    public void MostrarDecorado()
    {
        foreach (var r in decoradoOculto) if (r != null) r.enabled = true;
        decoradoOculto.Clear();
        foreach (var g in objetosOcultos) if (g != null) g.SetActive(true);
        objetosOcultos.Clear();
    }

    // ------------------------------------------------------------------ nadie atraviesa a nadie
    /// <summary>Bichos de la toma que se mantienen separados entre si y del jugador (el juego no tiene colision entre cuerpos).</summary>
    public readonly List<GameObject> separar = new List<GameObject>();
    public float margenJugador = 0.75f;
    readonly Dictionary<GameObject, float> radios = new Dictionary<GameObject, float>();

    static float RadioDe(GameObject g)
    {
        var rh = g.GetComponent<RatHealth>(); string n = rh != null ? rh.EnemyName : g.name;
        if (n.Contains("Hormigas")) return 1.5f;
        if (n.Contains("Cochinilla")) return 1.25f;
        if (n.Contains("Escarabajo")) return 1.7f;
        if (n.Contains("Ciempies")) return 1.9f;
        if (n.Contains("Ara")) return 1.3f;
        if (n.Contains("Abeja")) return 1.0f;
        if (n.Contains("Rata")) return 2.4f;
        if (n.Contains("Hormiga")) return 1.1f;
        return 1.3f;
    }

    void Separar()
    {
        int n = separar.Count; if (n == 0) return;
        Vector3 pj = pc.transform.position;
        for (int i = 0; i < n; i++)
        {
            var a = separar[i]; if (a == null || !a.activeInHierarchy) continue;
            float ra; if (!radios.TryGetValue(a, out ra)) radios[a] = ra = RadioDe(a);
            Vector3 pa = a.transform.position;
            // lejos del jugador
            Vector3 dj = pa - pj; dj.y = 0f; float m = dj.magnitude, min = margenJugador + ra;
            if (m < min) { Vector3 e = m > 0.01f ? dj / m : Vector3.right; pa += e * (min - m); }
            // y de los demas
            for (int j = i + 1; j < n; j++)
            {
                var b = separar[j]; if (b == null || !b.activeInHierarchy) continue;
                float rb; if (!radios.TryGetValue(b, out rb)) radios[b] = rb = RadioDe(b);
                Vector3 pb = b.transform.position; Vector3 dd = pb - pa; dd.y = 0f; float q = dd.magnitude, mm = (ra + rb) * 0.85f;
                if (q < mm)
                {
                    Vector3 e = q > 0.01f ? dd / q : new Vector3(Mathf.Cos(i * 1.7f), 0f, Mathf.Sin(i * 1.7f));
                    float emp = (mm - q) * 0.5f;
                    pa -= e * emp; b.transform.position = pb + e * emp;
                }
            }
            a.transform.position = pa;
        }
    }

    /// <summary>Apunta algo creado para una toma: se destruye al limpiar.</summary>
    public T Temporal<T>(T o) where T : UnityEngine.Object { temporales.Add(o); return o; }

    public void LimpiarTemporales()
    {
        foreach (var t in temporales) if (t != null) Destroy(t);
        temporales.Clear();
        separar.Clear(); radios.Clear();
    }

    // ================================================================== teclas simuladas
    class Tecla { public int desde = int.MaxValue, hasta = int.MaxValue; }
    readonly Dictionary<Controles.Accion, Tecla> teclas = new Dictionary<Controles.Accion, Tecla>();

    bool Simular(Controles.Accion a, int modo)
    {
        Tecla t;
        if (!teclas.TryGetValue(a, out t)) return false;
        int f = Time.frameCount;
        if (modo == 0) return f >= t.desde && f < t.hasta;
        if (modo == 1) return f == t.desde;
        return f == t.hasta;
    }

    Tecla T(Controles.Accion a) { Tecla t; if (!teclas.TryGetValue(a, out t)) teclas[a] = t = new Tecla(); return t; }

    /// <summary>Mantiene o suelta una tecla (surte efecto en el fotograma siguiente, para todos los scripts a la vez).</summary>
    public void Mantener(Controles.Accion a, bool pulsada)
    {
        var t = T(a); int f = Time.frameCount;
        bool ahora = f + 1 >= t.desde && f + 1 < t.hasta;
        if (pulsada && !ahora) { t.desde = f + 1; t.hasta = int.MaxValue; }
        else if (!pulsada && ahora) t.hasta = f + 1;
    }

    /// <summary>Pulsa una tecla durante unos segundos (por defecto, un toque).</summary>
    public void Pulsar(Controles.Accion a, float segundos = 0.05f)
    {
        var t = T(a); int f = Time.frameCount;
        t.desde = f + 1; t.hasta = f + 1 + Mathf.Max(1, Mathf.RoundToInt(segundos * Fps));
    }

    public void SoltarTodo() { foreach (var t in teclas.Values) { if (Time.frameCount + 1 < t.hasta) t.hasta = Time.frameCount + 1; } destino = null; }

    // ================================================================== piloto
    Vector3? destino; bool correr; float radioLlegada; Action alLlegar;
    Transform perseguido; float distPerseguido;

    /// <summary>Camina o corre hasta un punto (linea recta, con el control normal del jugador).</summary>
    public void Ir(Vector3 p, bool corriendo = true, float radio = 0.6f, Action llegar = null)
    { destino = p; correr = corriendo; radioLlegada = radio; alLlegar = llegar; perseguido = null; }

    /// <summary>Se acerca a un objetivo que se mueve y se queda a esa distancia mirandolo (para pelear).</summary>
    public void Acercarse(Transform t, float distancia = 2f, bool corriendo = true)
    { perseguido = t; distPerseguido = distancia; correr = corriendo; destino = null; }

    /// <summary>Recorre una lista de puntos seguidos (pasillos, tubos, tuneles).</summary>
    public void Ruta(Vector3[] puntos, bool corriendo = true, float radio = 1f, Action llegar = null)
    {
        int k = 0; Action sig = null;
        sig = () => { if (k < puntos.Length) Ir(puntos[k++], corriendo, radio, sig); else if (llegar != null) llegar(); };
        sig();
    }

    public void Parar()
    {
        destino = null; perseguido = null;
        Mantener(Controles.Accion.Adelante, false); Mantener(Controles.Accion.Correr, false);
    }

    public void Tele(Vector3 p, float yaw)
    {
        cc.enabled = false;
        pc.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, yaw, 0f));
        cc.enabled = true;
        rumbo.rotation = Quaternion.Euler(0f, yaw, 0f);
        Physics.SyncTransforms();
    }

    /// <summary>Gira al jugador de golpe hacia un punto.</summary>
    public void Encarar(Vector3 p)
    {
        Vector3 d = p - pc.transform.position; d.y = 0f;
        if (d.sqrMagnitude < 0.0001f) return;
        float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        pc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        rumbo.rotation = Quaternion.Euler(0f, yaw, 0f);
    }

    public void Saltar(float mantener = 0.35f) { Pulsar(Controles.Accion.Saltar, mantener); }
    public void Golpe() { Pulsar(Controles.Accion.Atacar, 0.05f); }
    public void GolpeCargado() { Pulsar(Controles.Accion.Atacar, 0.6f); }

    /// <summary>Punto de suelo bajo (x,z), buscando desde yDesde hacia abajo.</summary>
    public static Vector3 Suelo(float x, float z, float yDesde = 300f, float alcance = 700f)
    {
        RaycastHit h;
        if (Physics.Raycast(new Vector3(x, yDesde, z), Vector3.down, out h, alcance, ~0, QueryTriggerInteraction.Ignore)) return h.point;
        return new Vector3(x, 0f, z);
    }

    void Pilotar()
    {
        Vector3 objetivo; float radio;
        if (perseguido != null) { objetivo = perseguido.position; radio = distPerseguido; }
        else if (destino.HasValue) { objetivo = destino.Value; radio = radioLlegada; }
        else return;
        Vector3 d = objetivo - pc.transform.position; d.y = 0f;
        float dist = d.magnitude;
        if (dist > 0.05f) rumbo.rotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
        if (dist <= radio)
        {
            Mantener(Controles.Accion.Adelante, false);
            Mantener(Controles.Accion.Correr, false);
            if (perseguido != null) { if (!pc.IsAttacking) Encarar(objetivo); return; }
            destino = null;
            var a = alLlegar; alLlegar = null; if (a != null) a();
            return;
        }
        Mantener(Controles.Accion.Adelante, true);
        Mantener(Controles.Accion.Correr, correr);
    }

    // ================================================================== camara
    public enum ModoCam { Libre, Seguir }
    public ModoCam modoCam = ModoCam.Libre;
    Vector3 camPos, camMira; float camFov = 50f;
    // viaje (modo libre)
    Vector3 vPos0, vPos1, vMira0, vMira1; float vFov0, vFov1; int vIni, vDur; Func<float, float> vCurva; bool viajando;
    // seguimiento
    public Vector3 sigOffset = new Vector3(0f, 2.2f, -5f), sigMira = new Vector3(0f, 1.2f, 0f);
    public float sigYaw; public bool sigYawJugador = true; public float sigSuave = 0.18f, sigSuaveMira = 0.08f, sigSuaveYaw = 0.35f;
    Vector3 sigVelPos, sigVelMira; float sigYawActual, sigVelYaw;
    Vector3 sOff0, sOff1, sMira0, sMira1; float sFov0, sFov1, sYaw0, sYaw1; int sIni, sDur; bool sViajando;
    /// <summary>Temblor de camara en mano (unidades de mundo). 0 = tripode.</summary>
    public float mano = 0.02f;
    /// <summary>Si no es null, la camara mira aqui en vez de al jugador (modo seguir) o al punto fijo.</summary>
    public Transform miraA; public Vector3 miraAOffset;

    public static float Suave(float t) { return t * t * (3f - 2f * t); }
    public static float Sale(float t) { return 1f - (1f - t) * (1f - t) * (1f - t); }
    public static float Entra(float t) { return t * t * t; }
    public static float Lineal(float t) { return t; }

    /// <summary>Corta a una camara fija.</summary>
    public void CamFija(Vector3 pos, Vector3 mira, float fov = 50f)
    {
        modoCam = ModoCam.Libre; viajando = false; miraA = null;
        camPos = pos; camMira = mira; camFov = fov;
        AplicarCamara(true);
    }

    /// <summary>Viaja desde donde este la camara hasta otro encuadre.</summary>
    public void CamViaje(Vector3 pos, Vector3 mira, float fov, float segundos, Func<float, float> curva = null)
    {
        modoCam = ModoCam.Libre; viajando = true;
        vPos0 = camPos; vMira0 = camMira; vFov0 = camFov; vPos1 = pos; vMira1 = mira; vFov1 = fov;
        vIni = reloj; vDur = Mathf.Max(1, Mathf.RoundToInt(segundos * Fps)); vCurva = curva ?? Suave;
    }

    /// <summary>Corta a una camara que sigue al jugador. offset en el espacio del rumbo (x derecha, y arriba, z delante).</summary>
    public void CamSeguir(Vector3 offset, Vector3 mira, float fov = 55f, float? yawFijo = null, float suave = 0.18f)
    {
        modoCam = ModoCam.Seguir; sViajando = false; miraA = null;
        sigOffset = offset; sigMira = mira; camFov = fov; sigSuave = suave;
        sigYawJugador = !yawFijo.HasValue;
        sigYaw = yawFijo ?? pc.transform.eulerAngles.y; sigYawActual = sigYaw; sigVelYaw = 0f;
        camPos = pc.transform.position + Quaternion.Euler(0f, sigYawActual, 0f) * sigOffset;
        camMira = pc.transform.position + sigMira;
        sigVelPos = sigVelMira = Vector3.zero;
        AplicarCamara(true);
    }

    /// <summary>Durante el seguimiento, cambia poco a poco el encuadre (travelling alrededor del jugador).</summary>
    public void CamSeguirViaje(Vector3 offset, Vector3 mira, float fov, float segundos, float? yaw = null)
    {
        sViajando = true; sOff0 = sigOffset; sMira0 = sigMira; sFov0 = camFov; sYaw0 = sigYaw;
        sOff1 = offset; sMira1 = mira; sFov1 = fov; sYaw1 = yaw ?? sigYaw;
        sIni = reloj; sDur = Mathf.Max(1, Mathf.RoundToInt(segundos * Fps));
    }

    void MoverCamara(float dt)
    {
        if (modoCam == ModoCam.Libre)
        {
            if (viajando)
            {
                float k = Mathf.Clamp01((reloj - vIni) / (float)vDur);
                float e = vCurva(k);
                camPos = Vector3.LerpUnclamped(vPos0, vPos1, e); camMira = Vector3.LerpUnclamped(vMira0, vMira1, e); camFov = Mathf.LerpUnclamped(vFov0, vFov1, e);
                if (k >= 1f) viajando = false;
            }
            if (miraA != null) camMira = Vector3.Lerp(camMira, miraA.position + miraAOffset, 1f - Mathf.Exp(-10f * dt));
        }
        else
        {
            if (sViajando)
            {
                float k = Mathf.Clamp01((reloj - sIni) / (float)sDur);
                float e = Suave(k);
                sigOffset = Vector3.Lerp(sOff0, sOff1, e); sigMira = Vector3.Lerp(sMira0, sMira1, e); camFov = Mathf.Lerp(sFov0, sFov1, e);
                sigYaw = Mathf.LerpAngle(sYaw0, sYaw1, e);
                if (k >= 1f) sViajando = false;
            }
            float yawObjetivo = sigYawJugador && !sViajando ? rumbo.eulerAngles.y : sigYaw;
            if (sigYawJugador && !sViajando) sigYaw = yawObjetivo;
            sigYawActual = Mathf.SmoothDampAngle(sigYawActual, yawObjetivo, ref sigVelYaw, sigSuaveYaw, 9999f, dt);
            Vector3 quiere = pc.transform.position + Quaternion.Euler(0f, sigYawActual, 0f) * sigOffset;
            camPos = Vector3.SmoothDamp(camPos, quiere, ref sigVelPos, sigSuave, 9999f, dt);
            Vector3 mira = miraA != null ? miraA.position + miraAOffset : pc.transform.position + sigMira;
            camMira = Vector3.SmoothDamp(camMira, mira, ref sigVelMira, sigSuaveMira, 9999f, dt);
        }
        AplicarCamara(false);
    }

    /// <summary>En modo seguir, la camara no se mete dentro de muebles ni paredes: se acerca al jugador.</summary>
    public bool camColision = true;

    void AplicarCamara(bool corte)
    {
        if (cam == null) return;
        Vector3 p = camPos;
        if (camColision && modoCam == ModoCam.Seguir && pc != null)
        {
            Vector3 o = pc.transform.position + Vector3.up * 1.3f; Vector3 v = p - o; float L = v.magnitude;
            if (L > 0.8f)
            {
                RaycastHit h;
                if (Physics.SphereCast(o, 0.35f, v / L, out h, L, ~0, QueryTriggerInteraction.Ignore)
                    && !h.collider.transform.IsChildOf(pc.transform) && !h.collider.transform.root.name.StartsWith("Trailer_"))
                    p = o + v / L * Mathf.Max(0.7f, h.distance - 0.15f);
            }
        }
        if (mano > 0f)
        {
            float t = reloj / (float)Fps;
            p += new Vector3(Mathf.PerlinNoise(t * 0.7f, 3.1f) - 0.5f, Mathf.PerlinNoise(7.3f, t * 0.6f) - 0.5f, Mathf.PerlinNoise(t * 0.5f, t * 0.4f) - 0.5f) * mano * 2f;
        }
        Vector3 d = camMira - p;
        if (d.sqrMagnitude < 0.0001f) d = Vector3.forward;
        cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(d.normalized, Vector3.up));
        cam.fieldOfView = camFov;
    }

    // ================================================================== linea de tiempo y grabacion
    struct Evento { public int f; public Action a; }
    readonly List<Evento> eventos = new List<Evento>();
    int reloj;                              // fotogramas desde el inicio de la toma (negativo durante la preparacion)
    public bool Grabando { get; private set; }
    public bool Ocupado { get; private set; }
    public string UltimaToma { get; private set; }
    public float Tiempo => reloj / (float)Fps;

    /// <summary>Programa algo en el segundo t de la toma (t negativo = durante la preparacion previa).</summary>
    public void En(float t, Action a) { eventos.Add(new Evento { f = Mathf.RoundToInt(t * Fps), a = a }); }

    /// <summary>
    /// Rueda una toma: `previo` segundos de preparacion sin grabar (para que todo se asiente) y `duracion`
    /// segundos grabados en Docs/Trailer/tomas/nombre.mp4. Con grabar = false solo ensaya.
    /// </summary>
    public void Rodar(string nombre, float duracion, float previo = 1f, bool grabar = true)
    {
        if (Ocupado) { Debug.LogWarning("[Trailer] Ya hay una toma en marcha"); return; }
        StartCoroutine(Toma(nombre, duracion, previo, grabar));
    }

    IEnumerator Toma(string nombre, float duracion, float previo, bool grabar)
    {
        Ocupado = true; UltimaToma = nombre;
        Time.captureFramerate = Fps;
        reloj = -Mathf.RoundToInt(previo * Fps);
        int fin = Mathf.RoundToInt(duracion * Fps);
        eventos.Sort((a, b) => a.f.CompareTo(b.f));
        while (reloj < fin)
        {
            if (reloj == -2 && grabar && EmpezarRecorder != null) { EmpezarRecorder(nombre); Grabando = true; }
            while (eventos.Count > 0 && eventos[0].f <= reloj)
            {
                var e = eventos[0]; eventos.RemoveAt(0);
                try { e.a(); } catch (Exception ex) { Debug.LogException(ex); }
            }
            yield return null;
            reloj++;
        }
        if (Grabando && PararRecorder != null) PararRecorder();
        Grabando = false;
        yield return null;
        Time.captureFramerate = 0;
        eventos.Clear();
        SoltarTodo(); Parar();
        Ocupado = false;
        Debug.Log("[Trailer] Toma terminada: " + nombre);
    }

    /// <summary>Corta la toma en curso (ensayos).</summary>
    public void Cortar()
    {
        StopAllCoroutines();
        if (Grabando && PararRecorder != null) PararRecorder();
        Grabando = false; Ocupado = false; Time.captureFramerate = 0; eventos.Clear(); SoltarTodo(); Parar();
    }

    // ================================================================== ciclo
    int tic;

    void Update()
    {
        if (!preparado || pc == null) return;
        if (invulnerable && vida != null && vida.CurrentHealth < vida.MaxHealth) vida.SetHealth(vida.MaxHealth, vida.MaxHealth);
        if (staminaInfinita && stamina != null && stamina.CurrentStamina < stamina.MaxStamina) stamina.SetStamina(stamina.MaxStamina, stamina.MaxStamina);
        if (sinHambre && PlayerHunger.Instance != null && (tic % 120) == 0) PlayerHunger.Instance.SetFood(100f);
        if (ocultarHud && (tic % 10) == 0) OcultarHud();
        tic++;
        Pilotar();
    }

    void LateUpdate()
    {
        if (!preparado) return;
        Separar();
        if (cam == null) return;
        MoverCamara(1f / Fps);
    }

    void OcultarHud()
    {
        foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
        {
            if (c == null || !c.enabled || !c.isRootCanvas || c.renderMode == RenderMode.WorldSpace) continue;
            if (canvasVisibles.Contains(c.name)) continue;
            c.enabled = false;
            canvasOcultos.Add(c);
        }
    }

    public void MostrarHud()
    {
        ocultarHud = false;
        foreach (var c in canvasOcultos) if (c != null) c.enabled = true;
        canvasOcultos.Clear();
    }

    // ================================================================== utilidades de reparto
    /// <summary>Llama a un metodo privado del juego (para activar cosas sin tocar su codigo).</summary>
    public static object Privado(object obj, string metodo, params object[] args)
    {
        var m = obj.GetType().GetMethod(metodo, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (m == null) { Debug.LogWarning("[Trailer] No existe " + obj.GetType().Name + "." + metodo); return null; }
        return m.Invoke(obj, args);
    }

    public static void Campo(object obj, string campo, object valor)
    {
        var f = obj.GetType().GetField(campo, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (f != null) f.SetValue(obj, valor); else Debug.LogWarning("[Trailer] No existe el campo " + campo);
    }

    public static object Leer(object obj, string campo)
    {
        var f = obj.GetType().GetField(campo, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        return f != null ? f.GetValue(obj) : null;
    }

    /// <summary>Hora del dia fija para la toma.</summary>
    public void Hora(float h)
    {
        var d = DayNightCycle.Instance; if (d == null) return;
        d.hora = h; d.pausado = true; d.AplicarAhora();
    }

    /// <summary>Da un objeto al jugador (armas, mejoras, escudo...).</summary>
    public void Dar(string id, int n = 1)
    {
        var inv = ControladorInventario.Instance; if (inv == null) return;
        if (inv.GetTotalCount(id) < n) inv.AddItem(id, inv.GetIconByName(id), n);
    }

    /// <summary>El bicho vivo mas cercano a un punto (opcionalmente de un tipo de CreatureAI).</summary>
    public static RatHealth BichoCerca(Vector3 p, float radio, CreatureAI.Kind? tipo = null)
    {
        RatHealth mejor = null; float md = radio * radio;
        foreach (var rh in FindObjectsByType<RatHealth>(FindObjectsInactive.Exclude))
        {
            if (rh.IsDead) continue;
            if (tipo.HasValue) { var ai = rh.GetComponent<CreatureAI>(); if (ai == null || ai.kind != tipo.Value) continue; }
            float d = (rh.transform.position - p).sqrMagnitude;
            if (d < md) { md = d; mejor = rh; }
        }
        return mejor;
    }

    /// <summary>Un bicho original de la escena por su nombre de enemigo ("Hormigas", "Rata guardiana"...).</summary>
    public static RatHealth Bicho(string nombre)
    {
        foreach (var rh in FindObjectsByType<RatHealth>(FindObjectsInactive.Exclude))
            if (rh.EnemyName == nombre && !rh.name.StartsWith("Trailer_") && !rh.IsDead) return rh;
        return null;
    }

    /// <summary>El clon vivo mas cercano al jugador de una lista (para coreografiar peleas).</summary>
    public RatHealth MasCercano(List<GameObject> lista, out float distancia)
    {
        RatHealth t = null; float md = float.MaxValue;
        foreach (var g in lista)
        {
            if (g == null) continue;
            var rh = g.GetComponent<RatHealth>(); if (rh == null || rh.IsDead) continue;
            float dd = (g.transform.position - pc.transform.position).magnitude;
            if (dd < md) { md = dd; t = rh; }
        }
        distancia = md; return t;
    }

    /// <summary>Clona un bicho en otro sitio (solo para la toma; se destruye al limpiar).</summary>
    public GameObject Clonar(GameObject original, Vector3 pos, float yaw, bool furioso = true)
    {
        var g = Instantiate(original, pos, Quaternion.Euler(0f, yaw, 0f));
        g.name = "Trailer_" + original.name;
        g.SetActive(true);
        if (furioso)
        {
            var ai = g.GetComponent<CreatureAI>();
            if (ai != null) { ai.pasivo = false; ai.detectionDistance = 200f; ai.loseDistance = 400f; }
            var sp = g.GetComponent<SpiderAI>();
            if (sp != null) { sp.detectionDistance = 200f; sp.loseDistance = 400f; }
        }
        var dt = g.GetComponent<DropTable>(); if (dt != null) Destroy(dt);
        temporales.Add(g);
        return g;
    }
}
#endif
