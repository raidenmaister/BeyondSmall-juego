using UnityEngine;

/// <summary>
/// Las pistas de la musica de fondo del juego (Resources/MusicaJuego). Las asigna
/// Herramientas > Musica > Configurar musica del juego. Ver MusicaJuego.
/// </summary>
public class MusicaJuegoRecursos : ScriptableObject
{
    [Tooltip("Explorando de dia")]
    public AudioClip dia;
    [Tooltip("De noche, bajo tierra o dentro del arbol")]
    public AudioClip noche;
    [Tooltip("Cuando un bicho te persigue o hay golpes")]
    public AudioClip combate;

    [Range(0f, 1f)] public float volumenDia = 0.34f;
    [Range(0f, 1f)] public float volumenNoche = 0.42f;
    [Range(0f, 1f)] public float volumenCombate = 0.5f;
}
