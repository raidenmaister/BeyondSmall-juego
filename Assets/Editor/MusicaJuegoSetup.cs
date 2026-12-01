using UnityEditor;
using UnityEngine;

/// <summary>
/// Herramientas > Musica > Configurar musica del juego: crea (o actualiza) Resources/MusicaJuego con las tres
/// pistas de fondo que usa MusicaJuego. Son las pistas que ya venian en el proyecto (SourceFiles/SoundFX):
/// la del menu para explorar de dia, la de suspenso para la noche y el subsuelo, y la de accion para los combates.
/// Las deja en streaming para que no ocupen memoria. Se puede repetir sin miedo.
/// </summary>
public static class MusicaJuegoSetup
{
    const string Carpeta = "Assets/Progresion/Resources";
    const string Ruta = Carpeta + "/MusicaJuego.asset";
    const string Pistas = "Assets/SourceFiles/SoundFX/";

    [MenuItem("Herramientas/Musica/Configurar musica del juego")]
    public static void Configurar()
    {
        if (!AssetDatabase.IsValidFolder(Carpeta)) AssetDatabase.CreateFolder("Assets/Progresion", "Resources");
        var r = AssetDatabase.LoadAssetAtPath<MusicaJuegoRecursos>(Ruta);
        if (r == null)
        {
            r = ScriptableObject.CreateInstance<MusicaJuegoRecursos>();
            AssetDatabase.CreateAsset(r, Ruta);
        }
        r.dia = Pista("Music_Ethereal.ogg");
        r.noche = Pista("Music_Suspenseful.ogg");
        r.combate = Pista("Music_Exciting.ogg");
        EditorUtility.SetDirty(r);
        AssetDatabase.SaveAssets();
        Debug.Log("[Musica] Pistas: dia " + Nombre(r.dia) + ", noche " + Nombre(r.noche) + ", combate " + Nombre(r.combate));
    }

    static string Nombre(AudioClip c) { return c != null ? c.name + " (" + c.length.ToString("F0") + " s)" : "FALTA"; }

    static AudioClip Pista(string archivo)
    {
        string ruta = Pistas + archivo;
        var imp = AssetImporter.GetAtPath(ruta) as AudioImporter;
        if (imp != null)
        {
            var s = imp.defaultSampleSettings;
            if (s.loadType != AudioClipLoadType.Streaming || !imp.loadInBackground)
            {
                s.loadType = AudioClipLoadType.Streaming;
                imp.defaultSampleSettings = s;
                imp.loadInBackground = true;
                imp.SaveAndReimport();
            }
        }
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ruta);
        if (clip == null) Debug.LogWarning("[Musica] No existe " + ruta);
        return clip;
    }
}
