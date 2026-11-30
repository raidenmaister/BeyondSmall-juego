using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Nada brilla como un espejo. Los modelos importados (.glb / .gltf) traen materiales de cromo pulido
/// (rugosidad 0 - 0,2 y metal 1): con las luciernagas, la luna y el cielo reflejado parecian espejos.
/// Al cargar cada escena se les pone un minimo de rugosidad y un maximo de metal. Los materiales del
/// proyecto (URP/Lit) no se tocan: esos se ajustan en su .mat (el espejo y el CD de Hamsterlandia son
/// espejos a proposito).
/// </summary>
public static class SinEspejos
{
    const float RugosidadMinima = 0.55f;    // suavidad maxima 0,45: satinado
    const float MetalMaximo = 0.6f;

    static readonly int IdRugosidad = Shader.PropertyToID("roughnessFactor");
    static readonly int IdMetal = Shader.PropertyToID("metallicFactor");
    static readonly int IdMapa = Shader.PropertyToID("metallicRoughnessTexture");
    static readonly HashSet<Material> hechos = new HashSet<Material>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() { hechos.Clear(); SceneManager.sceneLoaded -= AlCargar; SceneManager.sceneLoaded += AlCargar; }

    static void AlCargar(Scene s, LoadSceneMode m) { Aplicar(); }

    // la primera escena ya esta cargada cuando se engancha el evento
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AlEmpezar() { Aplicar(); }

    public static int Aplicar()
    {
        int n = 0;
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            foreach (var mat in r.sharedMaterials)
            {
                if (mat == null || !hechos.Add(mat)) continue;
                if (Mate(mat)) n++;
            }
        return n;
    }

    /// <summary>Limita el brillo de un material glTF. Devuelve true si lo cambio.</summary>
    public static bool Mate(Material mat)
    {
        if (mat == null || !mat.HasProperty(IdRugosidad) || !mat.HasProperty(IdMetal)) return false;
        bool cambio = false;
        bool conMapa = mat.HasProperty(IdMapa) && mat.GetTexture(IdMapa) != null;
        // con mapa, la rugosidad sale de la textura (el factor solo la multiplica): ahi se baja el metal
        if (!conMapa && mat.GetFloat(IdRugosidad) < RugosidadMinima) { mat.SetFloat(IdRugosidad, RugosidadMinima); cambio = true; }
        if (mat.GetFloat(IdMetal) > MetalMaximo) { mat.SetFloat(IdMetal, MetalMaximo); cambio = true; }
        return cambio;
    }
}
