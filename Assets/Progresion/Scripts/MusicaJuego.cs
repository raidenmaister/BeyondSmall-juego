using UnityEngine;

/// <summary>
/// Musica de fondo mientras se juega. Antes solo sonaba musica en momentos sueltos (el vals de Hamsterlandia
/// con las palancas, la cuenta atras del final), asi que casi toda la partida iba en silencio y parecia un fallo.
/// Ahora siempre hay una pista, segun lo que pasa:
///   dia      explorando con luz
///   noche    de noche, bajo tierra (hormiguero, cloaca) o dentro del arbol
///   combate  un bicho te persigue o hay golpes (entra rapido y se va a los pocos segundos de calma)
/// Se funden entre si. Calla cuando otra musica manda: Hamsterlandia (se apaga al acercarse), la cuenta atras
/// y la hecatombe (Campana), la muerte y el final. Respeta el volumen de Musica de Opciones.
/// Las pistas tienen la prioridad mas alta: con muchos bichos sonando a la vez Unity apagaba las voces de menor
/// prioridad (solo hay 32 reales) y la musica podia ser una de ellas.
/// Lo crea GestorPartida; las pistas estan en Resources/MusicaJuego (MusicaJuegoRecursos).
/// </summary>
public class MusicaJuego : MonoBehaviour
{
    public enum Pista { Ninguna = -1, Dia = 0, Noche = 1, Combate = 2 }

    public static MusicaJuego Instancia { get; private set; }
    /// <summary>La pista que deberia sonar ahora (para el panel de pruebas).</summary>
    public Pista Actual { get; private set; } = Pista.Ninguna;
    /// <summary>Volumen real de la pista actual, 0..1.</summary>
    public float VolumenActual => Actual >= 0 && fuentes[(int)Actual] != null ? fuentes[(int)Actual].volume : 0f;
    public bool Sonando => Actual >= 0 && fuentes[(int)Actual] != null && fuentes[(int)Actual].isPlaying;

    const float CalmaTrasCombate = 7f;      // segundos sin amenaza para volver a la musica tranquila

    static float ultimaAmenaza = -999f;
    /// <summary>Un bicho persigue o ataca al jugador, o hubo un golpe: la musica pasa a combate.</summary>
    public static void Amenaza() { ultimaAmenaza = Time.time; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() { Instancia = null; ultimaAmenaza = -999f; }

    readonly AudioSource[] fuentes = new AudioSource[3];
    readonly float[] nivel = new float[3];
    MusicaJuegoRecursos rec;
    Transform jugador;
    PlayerHealth vida;
    float silencio = 1f;        // 0 = callada por otra musica, 1 = normal

    void Awake() { Instancia = this; }

    void Start()
    {
        rec = Resources.Load<MusicaJuegoRecursos>("MusicaJuego");
        if (rec == null) { Debug.LogWarning("[Musica] Falta Resources/MusicaJuego: Herramientas > Musica > Configurar musica del juego"); enabled = false; return; }
        var pc = FindAnyObjectByType<PlayerController>();
        if (pc != null) { jugador = pc.transform; vida = pc.GetComponent<PlayerHealth>(); }
        if (vida != null) vida.AlRecibirGolpe += AlGolpe;

        var clips = new[] { rec.dia, rec.noche, rec.combate };
        nivel[0] = rec.volumenDia; nivel[1] = rec.volumenNoche; nivel[2] = rec.volumenCombate;
        for (int i = 0; i < 3; i++)
        {
            if (clips[i] == null) continue;
            var go = new GameObject("Musica_" + (Pista)i);
            go.transform.SetParent(transform, false);
            var f = go.AddComponent<AudioSource>();
            f.clip = clips[i]; f.loop = true; f.playOnAwake = false; f.spatialBlend = 0f; f.volume = 0f;
            f.priority = 0;                    // nunca se queda sin voz
            f.bypassReverbZones = true; f.dopplerLevel = 0f;
            fuentes[i] = f;
        }
    }

    void OnDestroy()
    {
        if (vida != null) vida.AlRecibirGolpe -= AlGolpe;
        if (Instancia == this) Instancia = null;
    }

    void AlGolpe(float danio) { Amenaza(); }

    Pista Elegir()
    {
        if (FinalJuego.Activo || GestorPartida.Muerto || IntroDespertar.Activa) return Pista.Ninguna;
        var c = Campana.Instancia;
        if (c != null && (c.fase == Campana.Fase.CuentaAtras || c.fase == Campana.Fase.Hecatombe || c.fase == Campana.Fase.Victoria)) return Pista.Ninguna;
        if (Partida.Agresivos && Time.time - ultimaAmenaza < CalmaTrasCombate && fuentes[2] != null) return Pista.Combate;
        var dn = DayNightCycle.Instance;
        bool oscuro = (dn != null && dn.Noche > 0.5f) || DayNightCycle.Encierro > 0.5f;
        if (oscuro && fuentes[1] != null) return Pista.Noche;
        return fuentes[0] != null ? Pista.Dia : (fuentes[1] != null ? Pista.Noche : Pista.Ninguna);
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        Actual = Elegir();

        // Hamsterlandia tiene su propia musica (vals, galope): la de fondo se apaga al acercarse
        float meta = 1f;
        var hl = Hamsterlandia.Instancia;
        if (hl != null && jugador != null)
            meta = Mathf.Clamp01((Mathf.Sqrt(hl.zona.SqrDistance(jugador.position)) - 6f) / 40f);
        silencio = Mathf.MoveTowards(silencio, meta, dt * 0.5f);

        for (int i = 0; i < 3; i++)
        {
            var f = fuentes[i];
            if (f == null) continue;
            bool activa = i == (int)Actual;
            float objetivo = activa ? nivel[i] * silencio * Ajustes.VolMusica : 0f;
            // el combate entra de golpe; lo demas se funde despacio
            float ritmo = (activa && i == (int)Pista.Combate) ? 0.9f : (Actual == Pista.Combate ? 0.7f : 0.22f);
            f.volume = Mathf.MoveTowards(f.volume, objetivo, dt * ritmo);
            // las tres pistas corren siempre (las calladas a volumen 0): nada de pausar y reanudar, que con
            // pistas en streaming dejaba a veces la musica parada. Si alguna se detiene, se vuelve a lanzar
            if (!f.isPlaying && !AudioListener.pause) f.Play();
        }
    }
}
