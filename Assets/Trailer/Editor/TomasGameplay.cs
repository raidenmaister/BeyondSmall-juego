using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tomas del video de gameplay largo (5 minutos): Herramientas > Trailer > Gameplay > ...
/// Se suman a las del trailer (TomasTrailer.cs, misma clase). Dos familias:
///  - p*: paisajes tranquilos sin jugador (cielo estrellado, amanecer, hormigas, mariposas, luciernagas):
///        son las transiciones entre escenas del montaje.
///  - j*: gameplay con el HUD del juego a la vista (recoger, escudo, antorcha, avispas, ratas, batalla larga,
///        mapa, las 4 baterias).
/// "TODO el gameplay" las rueda todas seguidas; el final (f1) va aparte y el ultimo.
/// </summary>
public static partial class TomasTrailer
{
    const string G = "Herramientas/Trailer/Gameplay/";

    /// <summary>Mientras vale true, Listo() deja el HUD del juego a la vista.</summary>
    static bool ConHud;
    static Action H(Action toma) { return () => { ConHud = true; try { toma(); } finally { ConHud = false; } }; }

    [MenuItem(G + "TODO el gameplay seguido (menos el final)")]
    public static void TodoGameplay()
    {
        Cola(Estrellas, Amanecer, PasaDeLargo, SeMiran, Arrancan, PersecucionBaja, PersecucionAlta,
             H(Recoger), CrafteoLanza, CrafteoMazo, H(Orbita), H(Bloqueo), Hormigas, EscAula, H(Jardin), Mariposas,
             H(Avispas), EscArbol, H(ReinaAbejaToma), Atardecer, EscHormiguero, H(AntorchaTunel), H(ReinaHormigaLarga),
             Fogata, Luciernagas, EscCloaca, H(ReyRataLarga), Feria, Bolita, Bolita, H(Mapa),
             PovBicho, PovNino, H(Rodeado), Borrador, H(Batalla), H(Pilas));
    }

    [MenuItem(G + "Solo las tomas nuevas")]
    public static void SoloNuevas()
    {
        Cola(Estrellas, Amanecer, H(Recoger), H(Bloqueo), Hormigas, H(Jardin), Mariposas, H(Avispas), Atardecer,
             H(AntorchaTunel), H(ReinaHormigaLarga), Luciernagas, H(RatasCloaca), H(ReyRataLarga), Feria, H(Mapa), H(Batalla), H(Pilas));
    }

    // ================================================================== paisajes (transiciones)
    /// <summary>
    /// Plano tranquilo sin jugador: la camara viaja de un encuadre a otro. Con hora0 != hora1 el dia avanza
    /// durante el plano (amanecer, atardecer). El jugador (invisible) se queda donde diga `jugadorEn`: las
    /// luciernagas y los bichos viven cerca de el.
    /// </summary>
    static DirectorTrailer Paisaje(string toma, float hora0, float hora1, Vector3 p0, Vector3 m0, Vector3 p1, Vector3 m1, float fov0, float fov1, float dur, Vector3? jugadorEn = null, Func<float, float> curva = null)
    {
        var d = Listo(); if (d == null) return null;
        Partida.Dif = Dificultad.Pacifico; d.Hora(hora0); Arma(d, null);
        Vector3 j = jugadorEn ?? DirectorTrailer.Suelo(p0.x, p0.z, p0.y + 1f, 60f);
        d.Tele(j + Vector3.up * 0.2f, 0f);
        d.OcultarJugador(true);
        d.mano = 0.01f; d.camColision = false;
        d.CamFija(p0, m0, fov0);
        d.En(0f, () => d.CamViaje(p1, m1, fov1, dur, curva ?? DirectorTrailer.Suave));
        if (!Mathf.Approximately(hora0, hora1))
        {
            int n = Mathf.RoundToInt((dur + 1.2f) * 60f);
            for (int i = 0; i <= n; i++)
            {
                float k = Mathf.Clamp01((i - 72) / (dur * 60f));
                d.En(-1.2f + i / 60f, () => d.Hora(Mathf.Lerp(hora0, hora1, k)));
            }
        }
        d.Rodar(toma, dur, 1.2f);
        return d;
    }

    [MenuItem(G + "p1 Cielo estrellado sobre el jardin")]
    public static void Estrellas()
    {
        Paisaje("p1_estrellas", 23f, 23f, new Vector3(104f, 2.2f, 62f), new Vector3(120f, 34f, 110f),
                new Vector3(102.6f, 2.0f, 63.4f), new Vector3(126f, 4.2f, 100f), 56f, 50f, 12f);
    }

    [MenuItem(G + "p2 Amanece (el dia avanza)")]
    public static void Amanecer()
    {
        var dc = DayNightCycle.Instance;
        // se mira hacia donde sale el sol
        dc.hora = 7.4f; dc.AplicarAhora();
        Vector3 s = -dc.sol.transform.forward; s.y = 0f; s.Normalize();
        Vector3 p0 = new Vector3(104f, 2.4f, 30f);
        Vector3 lado = Vector3.Cross(Vector3.up, s);
        Paisaje("p2_amanecer", 5.2f, 7.9f, p0, p0 + s * 80f + Vector3.up * 16f, p0 + lado * 3.5f + Vector3.up * 0.5f, p0 + s * 80f + Vector3.up * 13f, 54f, 50f, 9f, null, DirectorTrailer.Lineal);
    }

    [MenuItem(G + "p4 Atardece (el dia avanza)")]
    public static void Atardecer()
    {
        var dc = DayNightCycle.Instance;
        dc.hora = 18.6f; dc.AplicarAhora();
        Vector3 s = -dc.sol.transform.forward; s.y = 0f; s.Normalize();
        // desde el jardin del lado contrario al sol, para verlo caer sobre las plantas
        Vector3 c = new Vector3(0f, 0f, -6f) + s * 125f;
        Vector3 p0 = DirectorTrailer.Suelo(c.x, c.z, 40f, 80f) + Vector3.up * 17f;
        Vector3 lado = Vector3.Cross(Vector3.up, s);
        Paisaje("p4_atardecer", 17.9f, 19.6f, p0, p0 + s * 200f + Vector3.up * 26f, p0 - lado * 5f - Vector3.up * 3f, p0 + s * 200f + Vector3.up * 2f, 56f, 52f, 9f, DirectorTrailer.Suelo(c.x, c.z, 40f, 80f), DirectorTrailer.Lineal);
    }

    [MenuItem(G + "p5 Luciernagas de noche en el salon")]
    public static void Luciernagas()
    {
        Paisaje("p5_luciernagas", 21.8f, 21.8f, new Vector3(13.5f, 1.0f, 17.2f), new Vector3(3f, 4.2f, 28f),
                new Vector3(9.2f, 1.5f, 15.8f), new Vector3(2.8f, 5.2f, 28.8f), 52f, 48f, 8f, DirectorTrailer.Suelo(9f, 21f, 6f));
    }

    [MenuItem(G + "p3 Fila de hormigas por el salon")]
    public static void Hormigas()
    {
        var d = Listo(); if (d == null) return;
        Partida.Dif = Dificultad.Pacifico; d.Hora(9.6f); Arma(d, null);
        d.QuitarPapeles(S(5f, -33f), 60f);
        d.Tele(L(0f, 1.05f, -6f), YawCab); d.OcultarJugador(true);
        // una fila que cruza el pasillo libre del salon, cada una detras de la otra
        var fila = new List<GameObject>();
        for (int i = 0; i < 5; i++)
        {
            float x = 9f + i * 7.5f, z = -33f + Mathf.Sin(i * 1.3f) * 0.5f;
            var g = Figurante(d, "Hormigas", S(x, z), -90f);
            if (g != null) fila.Add(g);
        }
        float vel = 2.6f;
        for (int i = -80; i < 600; i++)
        {
            d.En(i / 60f, () =>
            {
                float t = d.Tiempo;
                for (int k = 0; k < fila.Count; k++)
                {
                    var g = fila[k]; if (g == null) continue;
                    Vector3 p = g.transform.position; p.x -= vel / 60f;
                    float z = -33f + Mathf.Sin(p.x * 0.22f + k * 0.4f) * 0.7f;
                    Vector3 s = DirectorTrailer.Suelo(p.x, z, 4f);
                    g.transform.SetPositionAndRotation(new Vector3(p.x, s.y + 0.15f, z), Quaternion.Euler(0f, -90f, 0f));
                }
            });
        }
        d.mano = 0.008f; d.camColision = false;
        d.CamFija(new Vector3(6.5f, 0.55f, -27.2f), new Vector3(5.5f, 0.75f, -33f), 38f);
        d.En(0f, () => d.CamViaje(new Vector3(-1.5f, 0.7f, -27.6f), new Vector3(-3f, 0.75f, -33f), 36f, 9f, DirectorTrailer.Lineal));
        d.Rodar("p3_hormigas", 9f, 1.3f);
    }

    [MenuItem(G + "p7 Mariposa entre las flores del jardin")]
    public static void Mariposas()
    {
        var d = Listo(); if (d == null) return;
        Partida.Dif = Dificultad.Pacifico; d.Hora(10.5f); Arma(d, null);
        // la mariposa del jardin mas cercana al salon
        RatHealth m = null; float md = float.MaxValue;
        foreach (var rh in UnityEngine.Object.FindObjectsByType<RatHealth>(FindObjectsInactive.Exclude))
        {
            if (rh.EnemyName != "Mariposa" || rh.IsDead) continue;
            float q = ZonaJuego.DistanciaCentro(rh.transform.position.x, rh.transform.position.z);
            if (q < md) { md = q; m = rh; }
        }
        if (m == null) { Debug.LogWarning("[Trailer] No hay mariposas"); return; }
        Vector3 b = m.transform.position;
        d.Tele(DirectorTrailer.Suelo(b.x + 14f, b.z + 6f, b.y + 8f, 40f) + Vector3.up * 0.2f, 0f);
        d.OcultarJugador(true);
        d.mano = 0.012f; d.camColision = false;
        Vector3 cp = b + new Vector3(4.5f, 1.4f, 3.5f), cv = Vector3.zero, cm = b, mv = Vector3.zero;
        for (int i = -70; i < 520; i++)
        {
            d.En(i / 60f, () =>
            {
                if (m == null) return;
                float t = d.Tiempo;
                Vector3 q = m.transform.position;
                Vector3 w = q + Quaternion.Euler(0f, 35f + t * 6f, 0f) * new Vector3(0f, 1.2f, 5.2f);
                float suelo = DirectorTrailer.Suelo(w.x, w.z, w.y + 6f, 30f).y;
                if (w.y < suelo + 0.8f) w.y = suelo + 0.8f;
                cp = Vector3.SmoothDamp(cp, w, ref cv, 0.9f, 9999f, 1f / 60f);
                cm = Vector3.SmoothDamp(cm, q, ref mv, 0.25f, 9999f, 1f / 60f);
                d.CamFija(cp, cm, 44f);
            });
        }
        d.Rodar("p7_mariposas", 8f, 1.2f);
    }

    [MenuItem(G + "e5 Escenario: Hamsterlandia (grua)")]
    public static void Feria()
    {
        Paisaje("e5_feria", 16.6f, 16.6f, new Vector3(2f, 9f, -40f), new Vector3(46f, 12f, -72f),
                new Vector3(8f, 20f, -50f), new Vector3(48f, 15f, -74f), 60f, 56f, 7f, L(0f, 1.05f, -6f));
    }

    // ================================================================== gameplay con HUD
    [MenuItem(G + "j1 Recoger lo que hay por el suelo")]
    public static void Recoger()
    {
        var d = Listo(); if (d == null) return;
        Partida.Dif = Dificultad.Pacifico; d.Hora(9.2f); Arma(d, null);
        if (FloorItemPromptManager.Instance != null) FloorItemPromptManager.Instance.gameObject.SetActive(true);   // aqui si salen los avisos de [E]
        var objetivos = new List<Vector3>();
        foreach (var n in new[] { "pieza_Tapon_06", "Eraser_19", "nuevo_tuerca_pintado_02" })
        {
            var go = GameObject.Find(n); if (go == null) continue;
            var r = go.GetComponentInChildren<Renderer>(); if (r == null) continue;
            objetivos.Add(S(r.bounds.center.x, r.bounds.center.z));
        }
        if (objetivos.Count == 0) { Debug.LogWarning("[Trailer] No hay objetos que recoger"); return; }
        d.QuitarPapeles(objetivos[0], 45f);
        Vector3 ini = objetivos[0] + new Vector3(9f, 0f, -1.5f);
        d.Tele(S(ini.x, ini.z) + Vector3.up * 0.2f, -90f);
        d.mano = 0.015f;
        d.En(-0.8f, () => d.CamSeguir(new Vector3(1.5f, 2.3f, -5.4f), new Vector3(0f, 1.0f, 0f), 56f, null, 0.25f));
        int k = 0, espera = 0; bool yendo = false;
        for (int i = -30; i < 620; i++)
        {
            d.En(i / 60f, () =>
            {
                if (k >= objetivos.Count) return;
                if (espera > 0) { espera--; if (espera == 0) { d.Mantener(Controles.Accion.Interactuar, false); k++; yendo = false; } return; }
                if (!yendo) { yendo = true; d.Ir(objetivos[k], false, 1.7f, () => { d.Mantener(Controles.Accion.Interactuar, true); espera = 48; }); }
            });
        }
        d.En(9.9f, () => { d.Mantener(Controles.Accion.Interactuar, false); if (FloorItemPromptManager.Instance != null) FloorItemPromptManager.Instance.gameObject.SetActive(false); });
        d.Rodar("j1_recoger", 10f, 1.0f);
    }

    [MenuItem(G + "j2 Escudo: aguantar y contraatacar")]
    public static void Bloqueo()
    {
        var d = Listo(); if (d == null) return;
        d.Hora(11f);
        float yaw = 180f; Vector3 c = S(22f, -27f); Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        d.QuitarPapeles(c, 40f);
        d.Tele(c + Vector3.up * 0.2f, yaw);
        d.En(-1.3f, () => { d.Dar("Escudo"); d.Dar("Mazo"); Armas.Instancia.Equipar(Armas.Buscar("Mazo")); });
        var lista = new List<GameObject>();
        d.En(-1.0f, () =>
        {
            foreach (float x in new[] { -2.2f, 2.4f })
            {
                Vector3 p = c + q * new Vector3(x, 0f, 9.5f);
                var g = d.Clonar(DirectorTrailer.Bicho("Escarabajo rinoceronte").gameObject, S(p.x, p.z) + Vector3.up * 0.2f, yaw + 180f, true);
                Enfurecer(d, g, 1.0f); g.GetComponent<RatHealth>().EscalarVida(0.8f); lista.Add(g);
            }
        });
        d.mano = 0.03f; d.sigSuaveYaw = 0.5f;
        d.En(-0.9f, () => d.CamSeguir(new Vector3(1.7f, 2.0f, -4.8f), new Vector3(0f, 1.2f, 0f), 56f, yaw, 0.22f));
        // aguanta con el escudo arriba mientras le pegan (la camara, siempre a su espalda)...
        d.En(-0.3f, () => d.Mantener(Controles.Accion.Bloquear, true));
        for (float t = -0.8f; t < 3.2f; t += 0.1f)
            d.En(t, () =>
            {
                float md; var e = d.MasCercano(lista, out md); if (e == null) return;
                d.Encarar(e.transform.position);
                Vector3 v = e.transform.position - d.Jugador.position; d.sigYaw = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
            });
        d.En(3.2f, () => d.Mantener(Controles.Accion.Bloquear, false));
        // ...y contraataca
        Pelear(d, lista, 3.3f, 7.5f, 0.1f, 2.3f, 3.2f, true, true);
        d.Rodar("j2_bloqueo", 7.5f, 1.6f);
    }

    [MenuItem(G + "j3 Salir al jardin por la puerta")]
    public static void Jardin()
    {
        var d = Listo(); if (d == null) return;
        d.Hora(9.4f); Arma(d, null);
        Vector3 a = S(58f, 65f), b = DirectorTrailer.Suelo(118f, 65f, 8f, 30f);
        d.QuitarPapeles(a, 40f);
        d.Tele(a + Vector3.up * 0.3f, 90f);
        // lo persiguen hasta la puerta: afuera ya no lo siguen
        Horda(d, 6, 17, Perseguidores, r => new Vector3(40f + (float)r.NextDouble() * 12f, 0f, 58f + (float)r.NextDouble() * 12f), 1.0f, 1.2f);
        d.mano = 0.03f; d.camColision = false;
        d.En(-0.7f, () => d.CamSeguir(new Vector3(0f, 4.6f, -9.5f), new Vector3(0f, 0.8f, 0f), 62f, 90f, 0.3f));
        d.En(-0.5f, () => d.Ir(b, true));
        d.En(3.0f, () => d.CamSeguirViaje(new Vector3(0f, 10f, -11f), new Vector3(0f, 0.5f, 0f), 60f, 5f, 90f));
        d.Rodar("j3_jardin", 9f, 0.9f);
    }

    [MenuItem(G + "j4 Antorcha en los tuneles del hormiguero")]
    public static void AntorchaTunel()
    {
        var d = Listo(); if (d == null) return;
        Partida.Dif = Dificultad.Pacifico; d.Hora(12f); Arma(d, null);
        Vector3 suelo = DirectorTrailer.Suelo(113f, 69f, -37f, 14f);
        Vector3 C = suelo + Vector3.up * 1.0f;
        float mejor = 0f; int mk = 0; var dist = new float[36];
        for (int k = 0; k < 36; k++)
        {
            RaycastHit h; Vector3 dir = Quaternion.Euler(0f, k * 10f, 0f) * Vector3.forward;
            dist[k] = Physics.SphereCast(C, 0.7f, dir, out h, 60f, ~0, QueryTriggerInteraction.Ignore) ? h.distance : 60f;
        }
        for (int k = 0; k < 36; k++)
        {
            float v = Mathf.Min(dist[k], dist[(k + 1) % 36], dist[(k + 35) % 36]);
            if (v > mejor) { mejor = v; mk = k; }
        }
        float yaw = mk * 10f; Vector3 fw = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        d.Tele(suelo + Vector3.up * 0.25f, yaw);
        d.En(-1.4f, () => d.Dar("Antorcha"));
        d.mano = 0.03f;
        d.En(-1.0f, () => d.CamSeguir(new Vector3(1.1f, 1.9f, -4.0f), R(yaw, 0f, 1.1f, 3f), 58f, null, 0.25f));
        d.En(0.5f, () => d.Pulsar(Controles.Accion.Antorcha));          // la enciende a oscuras
        Vector3 meta = suelo + fw * Mathf.Clamp(mejor - 2.5f, 3f, 24f);
        d.En(1.3f, () => d.Ir(DirectorTrailer.Suelo(meta.x, meta.z, suelo.y + 4f, 14f), false, 0.8f));
        d.En(7.9f, () => { if (Antorcha.Encendida) Antorcha.Apagar(); });
        d.Rodar("j4_antorcha", 8f, 1.6f);
    }

    [MenuItem(G + "j5 Avispas: la lanza pega desde lejos")]
    public static void Avispas()
    {
        var d = Listo(); if (d == null) return;
        d.Hora(12.5f);
        Vector3 c = S(14f, -33f);
        d.QuitarPapeles(c, 55f);
        d.Tele(c + Vector3.up * 0.3f, -90f);
        d.En(-1.2f, () => { d.Dar("Lanza"); Armas.Instancia.Equipar(Armas.Buscar("Lanza")); });
        var lista = Horda(d, 16, 31, new[] { "Abeja" }, r => c + Quaternion.Euler(0f, -90f - 85f + (float)r.NextDouble() * 170f, 0f) * Vector3.forward * (12f + (float)r.NextDouble() * 20f), 0.8f, 1.15f, 1.3f, c);
        d.mano = 0.035f; d.sigSuaveYaw = 0.55f;
        d.En(-0.8f, () => d.CamSeguir(new Vector3(1.5f, 2.3f, -5.6f), new Vector3(0f, 1.4f, 0f), 58f, -90f, 0.22f));
        Pelear(d, lista, -0.2f, 9f, 0.1f, 2.7f, 3.8f, false, true);
        d.Rodar("j5_avispas", 9f, 1.0f);
    }

    [MenuItem(G + "j7 Ratas de la cloaca")]
    public static void RatasCloaca()
    {
        var d = Listo(); if (d == null) return;
        d.Hora(12f);
        // las ratas guardianas de verdad, donde viven
        var todas = new List<RatHealth>();
        foreach (var rh in UnityEngine.Object.FindObjectsByType<RatHealth>(FindObjectsInactive.Exclude))
            if (rh.EnemyName == "Rata guardiana" && !rh.IsDead && !rh.name.StartsWith("Trailer_")) todas.Add(rh);
        if (todas.Count == 0) { Debug.LogWarning("[Trailer] No hay ratas guardianas"); return; }
        Vector3 centro = Vector3.zero; foreach (var r in todas) centro += r.transform.position; centro /= todas.Count;
        todas.Sort((x, y) => (x.transform.position - centro).sqrMagnitude.CompareTo((y.transform.position - centro).sqrMagnitude));
        Vector3 rata = todas[0].transform.position; Vector3 C = rata + Vector3.up * 1.5f;
        float mejor = 0f; int mk = 0;
        for (int k = 0; k < 36; k++)
        {
            RaycastHit h; Vector3 dir = Quaternion.Euler(0f, k * 10f, 0f) * Vector3.forward;
            float v = Physics.SphereCast(C, 0.8f, dir, out h, 40f, ~0, QueryTriggerInteraction.Ignore) ? h.distance : 40f;
            if (v > mejor) { mejor = v; mk = k; }
        }
        Vector3 fw = Quaternion.Euler(0f, mk * 10f, 0f) * Vector3.forward;
        Vector3 p = rata + fw * Mathf.Clamp(mejor - 2f, 5f, 11f);
        p = DirectorTrailer.Suelo(p.x, p.z, rata.y + 3f, 9f);
        d.Tele(p + Vector3.up * 0.3f, mk * 10f + 180f);
        Desellar();
        d.En(-1.3f, () => { d.Dar("Mazo"); Armas.Instancia.Equipar(Armas.Buscar("Mazo")); });
        var luz = d.Temporal(new GameObject("Trailer_LuzRelleno")).AddComponent<Light>();
        luz.type = LightType.Point; luz.color = new Color(1f, 0.86f, 0.7f); luz.intensity = 40f; luz.range = 34f;
        luz.transform.position = (p + rata) * 0.5f + Vector3.up * 5f;
        var lista = new List<GameObject>();
        for (int i = 0; i < todas.Count && i < 4; i++) { lista.Add(todas[i].gameObject); if (!d.separar.Contains(todas[i].gameObject)) d.separar.Add(todas[i].gameObject); }
        d.mano = 0.035f; d.sigSuaveYaw = 0.5f;
        d.canvasVisibles.Remove("DestelloPantalla");
        d.En(-1.0f, () => d.CamSeguir(new Vector3(1.6f, 2.1f, -5.2f), new Vector3(0f, 1.3f, 0f), 60f, mk * 10f + 180f, 0.22f));
        Pelear(d, lista, -0.4f, 9f, 0.12f, 2.6f, 3.8f, true, true);
        d.Rodar("j7_ratas", 9f, 1.5f);
    }

    [MenuItem(G + "c3 Reina Hormiga (larga, con HUD)")]
    public static void ReinaHormigaLarga() { ReinaHormigaDur("c3_reina_hormiga_larga", 14f); }
    [MenuItem(G + "c4 Rey Rata (larga, con HUD)")]
    public static void ReyRataLarga() { ReyRataDur("c4_rey_rata_larga", 12f); }

    [MenuItem(G + "j8 El mapa del cuaderno")]
    public static void Mapa()
    {
        var d = Listo(); if (d == null) return;
        Partida.Dif = Dificultad.Pacifico; d.Hora(11f); Arma(d, null);
        Vector3 c = S(22f, -27f);
        d.QuitarPapeles(c, 40f);
        d.Tele(c + Vector3.up * 0.2f, 180f);
        d.mano = 0.01f;
        d.En(-0.8f, () => d.CamSeguir(new Vector3(1.6f, 2.0f, -4.8f), R(180f, 0f, 1.1f, 2f), 54f, 180f, 0.25f));
        d.En(0.5f, () => d.Pulsar(Controles.Accion.Mapa));
        Action cerrar = () =>
        {
            var m = UnityEngine.Object.FindAnyObjectByType<MapaUI>(FindObjectsInactive.Include);
            if (m != null && MapaUI.Abierto) DirectorTrailer.Privado(m, "Cerrar");
            Time.timeScale = 1f; Controles.Bloqueado = false;
        };
        d.En(5.0f, cerrar);
        d.En(5.9f, cerrar);
        d.Rodar("j8_mapa", 6f, 1.0f);
    }

    [MenuItem(G + "j6 Batalla larga: 60 bichos, 4 armas")]
    public static void Batalla()
    {
        var d = Listo(); if (d == null) return;
        d.Hora(16.9f);
        Vector3 c = S(24f, -33f);
        d.QuitarPapeles(c, 60f);
        d.Tele(c + Vector3.up * 0.3f, 90f);
        d.En(-1.2f, () => { QuitarArmas(); foreach (var id in new[] { "Lanza", "Hacha", "Mazo", "MartilloCuerno" }) d.Dar(id); });
        d.En(-0.9f, () => Armas.Instancia.Equipar(Armas.Buscar("Lanza")));
        var lista = Horda(d, 38, 5, Plaga, r => c + Quaternion.Euler(0f, (float)r.NextDouble() * 360f, 0f) * Vector3.forward * (12f + (float)r.NextDouble() * 24f), 0.8f, 1.15f, 0.45f, c);
        // segunda oleada: cuando ya ha limpiado la primera, llegan mas
        d.En(12.5f, () => lista.AddRange(Horda(d, 26, 9, Plaga, r => d.Jugador.position + Quaternion.Euler(0f, (float)r.NextDouble() * 360f, 0f) * Vector3.forward * (15f + (float)r.NextDouble() * 20f), 0.9f, 1.25f, 0.4f, d.Jugador.position)));
        foreach (float t in new[] { 5.5f, 11f, 16.5f, 22f }) d.En(t, () => d.Pulsar(Controles.Accion.CambiarArma));
        d.mano = 0.04f; d.sigSuaveYaw = 0.7f;
        d.En(-0.6f, () => d.CamSeguir(new Vector3(1.7f, 2.7f, -6.4f), new Vector3(0f, 1.0f, 0f), 60f, 90f, 0.25f));
        d.En(23.0f, () => { d.camColision = false; d.CamSeguirViaje(new Vector3(0f, 16f, -14f), Vector3.zero, 64f, 5f); });
        Pelear(d, lista, -0.3f, 23f, 0.12f, 2.4f, 3.7f, false, true);
        Pelear(d, lista, 23f, 28f, 0.12f, 2.4f, 3.7f, true, false);
        d.Rodar("j6_batalla", 28f, 0.8f);
    }

    [MenuItem(G + "f0 Las cuatro baterias en la consola")]
    public static void Pilas()
    {
        var d = Listo(); if (d == null) return;
        var m = MaquinaCrecimiento.Instancia; m.Restaurar(0);
        d.Hora(17.1f); Partida.Dif = Dificultad.Pacifico; Arma(d, null);
        Vector3 bh = m.bahia.position;
        d.QuitarPapeles(bh, 25f);
        d.Tele(S(bh.x + 1.2f, bh.z - 3.4f) + Vector3.up * 0.2f, 0f); d.Encarar(bh);
        d.mano = 0.012f; d.camColision = false;
        d.CamFija(new Vector3(-13.5f, 1.7f, -21.5f), new Vector3(-28f, 6.2f, -1f), 42f);
        d.En(0f, () => d.CamViaje(new Vector3(-16.5f, 1.9f, -18f), new Vector3(-28f, 7.2f, -1f), 35f, 9.6f, DirectorTrailer.Lineal));
        d.En(-0.3f, () => d.Ir(S(bh.x + 0.4f, bh.z - 1.6f), false, 0.3f));
        foreach (float t in new[] { 1.2f, 3.6f, 6.0f, 8.4f }) d.En(t, () => m.Colocar());      // una a una: la cuarta enciende la cabina
        // y la cabina despierta, vista por fuera
        d.En(9.7f, () => { d.CamFija(L(-12f, 5f, -34f), L(0f, 12f, 0f), 54f); d.CamViaje(L(-13.5f, 6.5f, -38f), L(0f, 15f, 0f), 52f, 3.6f, DirectorTrailer.Lineal); });
        d.Rodar("f0_pilas", 13.2f, 1.0f);
    }
}
