using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// "Modo trailer" (Ajustes > Video): sube todo al maximo para grabar el trailer del juego.
///  - Post-proceso de cine: tonemapping neutro, bloom con suciedad de lente, gradacion de color
///    (sombras frias, luces calidas), profundidad de campo bokeh que enfoca al jugador,
///    desenfoque de movimiento, aberracion cromatica, grano de pelicula y vineta.
///  - Rayos de sol volumetricos (god rays) que se cuelan entre los objetos.
///  - Oclusion ambiental (SSAO) de alta calidad, sombras de 4096 hasta mucho mas lejos,
///    sombras suaves en todas las luces, MSAA 4x + SMAA, supermuestreo (render scale 1.25),
///    mas detalle de LOD y filtrado anisotropico.
///  - Luz ambiental, reflejos y niebla atmosferica un poco mas ricos.
///  - F1 oculta / muestra el HUD para grabar planos limpios.
/// Todo se guarda al encender y se restaura tal cual al apagar (y al salir del juego / del Play),
/// asi el modo normal queda exactamente como estaba.
/// </summary>
public class ModoTrailer : MonoBehaviour
{
    public static bool Activo { get; private set; }
    static ModoTrailer instancia;

    const BindingFlags BF = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    // ---------------------------------------------------------------- valores del modo trailer
    const float SombraDistancia = 130f;
    const int SombraResolucion = 4096;
    const int SombraLucesResolucion = 4096;
    const int Msaa = 4;
    const float EscalaRender = 1.25f;
    const float LodBias = 3f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() { Activo = false; instancia = null; }

    /// <summary>Lo llama Ajustes.Aplicar cada vez que cambia una opcion.</summary>
    public static void Aplicar(bool activo)
    {
        if (!Application.isPlaying) return;
        if (activo)
        {
            if (instancia == null)
            {
                var go = new GameObject("ModoTrailer");
                DontDestroyOnLoad(go);
                instancia = go.AddComponent<ModoTrailer>();
            }
            Activo = true;
            instancia.Encender();
        }
        else
        {
            Activo = false;
            if (instancia != null) instancia.Apagar();
        }
    }

    // ---------------------------------------------------------------- estado
    Volume volumen, volumenExposicion;
    DepthOfField dof;
    ColorAdjustments exposicion;
    float peso;                 // fundido del post-proceso (0..1)
    float enfoque = 6f;
    Material matRayos;
    Texture2D suciedadLente;
    PlayerController jugador;
    bool hudOculto;
    readonly List<Canvas> canvasOcultos = new List<Canvas>();
    float siguienteHud;

    // pipeline tocado (para restaurar)
    UniversalRenderPipelineAsset assetTocado;
    float oSombraDist, oEscala;
    int oSombraRes, oLucesRes, oCascadas, oMsaa;
    ScriptableRendererData datosTocados;
    FullScreenPassRendererFeature rayos;
    object ajustesSsao;
    readonly Dictionary<FieldInfo, object> oSsao = new Dictionary<FieldInfo, object>();

    int calidadTocada = -1;
    float oLodBias; int oMaxLod; AnisotropicFiltering oAniso; int oMipLimit;

    readonly Dictionary<Light, (LightShadows tipo, int nivel, SoftShadowQuality suave)> oLuces = new Dictionary<Light, (LightShadows, int, SoftShadowQuality)>();
    readonly Dictionary<UniversalAdditionalCameraData, (AntialiasingMode modo, AntialiasingQuality calidad)> oCamaras = new Dictionary<UniversalAdditionalCameraData, (AntialiasingMode, AntialiasingQuality)>();

    static readonly int IdSol = Shader.PropertyToID("_TrailerSol");
    static readonly int IdSolColor = Shader.PropertyToID("_TrailerSolColor");
    static readonly int IdRayos = Shader.PropertyToID("_TrailerRayos");

    void Awake()
    {
        SceneManager.sceneLoaded += AlCargarEscena;
        Application.quitting += RestaurarTodo;
        CrearVolumen();
        var sh = Resources.Load<Shader>("TrailerRayosSol");
        if (sh != null && sh.isSupported) matRayos = new Material(sh) { hideFlags = HideFlags.DontSave };
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
        Application.quitting -= RestaurarTodo;
        RestaurarTodo();
        if (matRayos != null) Destroy(matRayos);
        if (suciedadLente != null) Destroy(suciedadLente);
        if (volumen != null && volumen.sharedProfile != null) Destroy(volumen.sharedProfile);
        if (volumenExposicion != null && volumenExposicion.sharedProfile != null) Destroy(volumenExposicion.sharedProfile);
        if (instancia == this) instancia = null;
    }

    void AlCargarEscena(Scene s, LoadSceneMode m)
    {
        jugador = null;
        canvasOcultos.Clear();
        hudOculto = false;
        if (Activo) { TocarLuces(); TocarCamaras(); }
    }

    void Encender()
    {
        if (volumen != null) { volumen.enabled = true; volumenExposicion.enabled = true; }
        TocarPipeline();
        TocarCalidad();
        TocarLuces();
        TocarCamaras();
    }

    void Apagar()
    {
        RestaurarTodo();
        MostrarHud();
        // el post-proceso se desvanece en LateUpdate
    }

    void RestaurarTodo()
    {
        RestaurarPipeline();
        RestaurarCalidad();
        RestaurarLuces();
        RestaurarCamaras();
    }

    // ================================================================ post-proceso
    void CrearVolumen()
    {
        volumen = gameObject.AddComponent<Volume>();
        volumen.isGlobal = true;
        // por encima del bloom base (1) y por debajo del look nocturno (2), el brillo (50)
        // y los efectos de muerte / intro (100): esos siguen mandando cuando actuan
        volumen.priority = 1.5f;
        volumen.weight = 0f;
        var p = ScriptableObject.CreateInstance<VolumeProfile>();
        p.hideFlags = HideFlags.DontSave;
        volumen.sharedProfile = p;

        var tm = p.Add<Tonemapping>(true);
        tm.mode.Override(TonemappingMode.Neutral);   // como una camara real: no aplasta las sombras

        var ca = p.Add<ColorAdjustments>(true);
        ca.contrast.Override(6f);
        ca.saturation.Override(10f);

        var wb = p.Add<WhiteBalance>(true);
        wb.temperature.Override(4f);

        var smh = p.Add<ShadowsMidtonesHighlights>(true);
        smh.shadows.Override(new Vector4(0.97f, 1.0f, 1.06f, 0f));      // sombras algo azuladas (luz del cielo)
        smh.highlights.Override(new Vector4(1.07f, 1.0f, 0.9f, 0f));    // luces doradas

        // las sombras reales nunca son negras: el cielo y los rebotes las rellenan
        var lgg = p.Add<LiftGammaGain>(true);
        lgg.lift.Override(new Vector4(1f, 1f, 1f, 0.012f));
        lgg.gamma.Override(new Vector4(1f, 1f, 1f, 0.02f));

        var bl = p.Add<Bloom>(true);
        bl.threshold.Override(1.0f);
        bl.intensity.Override(0.9f);
        bl.scatter.Override(0.78f);
        bl.highQualityFiltering.Override(true);
        suciedadLente = CrearSuciedadLente();
        bl.dirtTexture.Override(suciedadLente);
        bl.dirtIntensity.Override(2f);

        var vi = p.Add<Vignette>(true);
        vi.intensity.Override(0.16f);
        vi.smoothness.Override(0.45f);
        vi.color.Override(new Color(0.02f, 0.015f, 0.01f));

        var ab = p.Add<ChromaticAberration>(true);
        ab.intensity.Override(0.07f);

        var fg = p.Add<FilmGrain>(true);
        fg.type.Override(FilmGrainLookup.Thin1);
        fg.intensity.Override(0.16f);
        fg.response.Override(0.8f);

        dof = p.Add<DepthOfField>(true);
        dof.mode.Override(DepthOfFieldMode.Bokeh);
        dof.focusDistance.Override(enfoque);
        dof.focalLength.Override(50f);
        dof.aperture.Override(4f);
        dof.bladeCount.Override(6);
        dof.bladeCurvature.Override(0.9f);
        dof.bladeRotation.Override(15f);

        var mb = p.Add<MotionBlur>(true);
        mb.mode.Override(MotionBlurMode.CameraOnly);
        mb.quality.Override(MotionBlurQuality.High);
        mb.intensity.Override(0.3f);
        mb.clamp.Override(0.04f);

        // exposicion aparte, por encima del look nocturno (2), que pisa la exposicion: se ajusta
        // segun la hora (ver ActualizarExposicion)
        volumenExposicion = gameObject.AddComponent<Volume>();
        volumenExposicion.isGlobal = true;
        volumenExposicion.priority = 3f;
        volumenExposicion.weight = 0f;
        var pe = ScriptableObject.CreateInstance<VolumeProfile>();
        pe.hideFlags = HideFlags.DontSave;
        volumenExposicion.sharedProfile = pe;
        exposicion = pe.Add<ColorAdjustments>(true);
        exposicion.postExposure.Override(0.1f);
    }

    void ActualizarExposicion()
    {
        var dc = DayNightCycle.Instance;
        float noche = dc != null ? dc.Noche : 0f;
        // de dia casi neutra; de noche lo que pedia el look nocturno (+0.2) y un poco mas
        exposicion.postExposure.Override(Mathf.Lerp(0.1f, 0.2f, noche));
    }

    /// <summary>Manchas y huellas suaves en el "cristal" de la camara: el bloom las ilumina.</summary>
    static Texture2D CrearSuciedadLente()
    {
        const int W = 512, H = 288;
        var px = new Color[W * H];
        var rnd = new System.Random(1234);
        float R() => (float)rnd.NextDouble();
        // gotas pequenas + manchas grandes muy tenues
        for (int n = 0; n < 90; n++)
        {
            bool grande = n < 14;
            float cx = R() * W, cy = R() * H;
            float radio = grande ? 40f + R() * 70f : 3f + R() * 14f;
            float fuerza = grande ? 0.10f + R() * 0.12f : 0.25f + R() * 0.5f;
            var tinte = Color.Lerp(new Color(1f, 0.92f, 0.8f), new Color(0.8f, 0.9f, 1f), R());
            int x0 = Mathf.Max(0, (int)(cx - radio)), x1 = Mathf.Min(W - 1, (int)(cx + radio));
            int y0 = Mathf.Max(0, (int)(cy - radio)), y1 = Mathf.Min(H - 1, (int)(cy + radio));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / radio;
                    if (d >= 1f) continue;
                    // borde un poco marcado, como una gota seca
                    float k = grande ? (1f - d * d) : Mathf.SmoothStep(0f, 1f, 1f - d) * (0.6f + 0.4f * Mathf.SmoothStep(0.6f, 0.95f, d));
                    px[y * W + x] += tinte * (k * fuerza);
                }
        }
        var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "SuciedadLente", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        t.SetPixels(px);
        t.Apply(true, true);
        return t;
    }

    // ================================================================ pipeline (URP)
    static ScriptableRendererData DatosRenderer(UniversalRenderPipelineAsset a)
    {
        var t = typeof(UniversalRenderPipelineAsset);
        var lista = t.GetField("m_RendererDataList", BF)?.GetValue(a) as ScriptableRendererData[];
        var fi = t.GetField("m_DefaultRendererIndex", BF);
        int i = fi != null ? (int)fi.GetValue(a) : 0;
        return lista != null && i >= 0 && i < lista.Length ? lista[i] : null;
    }

    void TocarPipeline()
    {
        var a = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (a == assetTocado) return;
        RestaurarPipeline();
        if (a == null) return;

        assetTocado = a;
        oSombraDist = a.shadowDistance; oSombraRes = a.mainLightShadowmapResolution;
        oLucesRes = a.additionalLightsShadowmapResolution; oCascadas = a.shadowCascadeCount;
        oMsaa = a.msaaSampleCount; oEscala = a.renderScale;

        a.shadowDistance = Mathf.Max(oSombraDist, SombraDistancia);
        a.mainLightShadowmapResolution = Mathf.Max(oSombraRes, SombraResolucion);
        a.additionalLightsShadowmapResolution = Mathf.Max(oLucesRes, SombraLucesResolucion);
        a.shadowCascadeCount = 4;
        a.msaaSampleCount = Mathf.Max(oMsaa, Msaa);
        a.renderScale = Mathf.Max(oEscala, EscalaRender);

        var datos = DatosRenderer(a);
        if (datos == null) return;
        datosTocados = datos;

        // SSAO de alta calidad (la del renderer, ajustada por reflexion: sus campos son internos)
        foreach (var f in datos.rendererFeatures)
        {
            if (f == null || f.GetType().Name != "ScreenSpaceAmbientOcclusion") continue;
            var fs = f.GetType().GetField("m_Settings", BF);
            ajustesSsao = fs?.GetValue(f);
            if (ajustesSsao == null) break;
            oSsao.Clear();
            // mas calidad pero no mas oscura: solo oscurece rincones y contactos, no las zonas al sol
            PonerSsao("Intensity", 0.5f);
            PonerSsao("Radius", 0.4f);
            PonerSsao("Downsample", false);
            PonerSsao("Samples", "High");
            PonerSsao("BlurQuality", "High");
            PonerSsao("NormalSamples", "High");
            PonerSsao("Falloff", 140f);
            break;
        }

        // rayos de sol: un pase a pantalla completa justo antes del post-proceso
        if (matRayos != null)
        {
            rayos = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
            rayos.name = "TrailerRayosSol";
            rayos.hideFlags = HideFlags.DontSave;
            rayos.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingPostProcessing;
            rayos.fetchColorBuffer = true;
            rayos.requirements = ScriptableRenderPassInput.Depth;
            rayos.passMaterial = matRayos;
            rayos.passIndex = 0;
            rayos.SetActive(true);
            datos.rendererFeatures.Add(rayos);
        }
        datos.SetDirty();
    }

    void PonerSsao(string campo, object valor)
    {
        var f = ajustesSsao.GetType().GetField(campo, BF);
        if (f == null) return;
        oSsao[f] = f.GetValue(ajustesSsao);
        object v = f.FieldType.IsEnum ? System.Enum.Parse(f.FieldType, (string)valor) : valor;
        f.SetValue(ajustesSsao, v);
    }

    void RestaurarPipeline()
    {
        if (assetTocado != null)
        {
            assetTocado.shadowDistance = oSombraDist;
            assetTocado.mainLightShadowmapResolution = oSombraRes;
            assetTocado.additionalLightsShadowmapResolution = oLucesRes;
            assetTocado.shadowCascadeCount = oCascadas;
            assetTocado.msaaSampleCount = oMsaa;
            assetTocado.renderScale = oEscala;
        }
        assetTocado = null;
        if (ajustesSsao != null) foreach (var kv in oSsao) kv.Key.SetValue(ajustesSsao, kv.Value);
        ajustesSsao = null; oSsao.Clear();
        if (datosTocados != null)
        {
            if (rayos != null) datosTocados.rendererFeatures.Remove(rayos);
            datosTocados.SetDirty();
        }
        if (rayos != null) Destroy(rayos);
        rayos = null; datosTocados = null;
    }

    // ================================================================ calidad (LOD, texturas)
    void TocarCalidad()
    {
        int q = QualitySettings.GetQualityLevel();
        if (q == calidadTocada) return;
        RestaurarCalidad();
        calidadTocada = q;
        oLodBias = QualitySettings.lodBias; oMaxLod = QualitySettings.maximumLODLevel;
        oAniso = QualitySettings.anisotropicFiltering; oMipLimit = QualitySettings.globalTextureMipmapLimit;
        QualitySettings.lodBias = Mathf.Max(oLodBias, LodBias);
        QualitySettings.maximumLODLevel = 0;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
        QualitySettings.globalTextureMipmapLimit = 0;
    }

    void RestaurarCalidad()
    {
        if (calidadTocada < 0) return;
        int actual = QualitySettings.GetQualityLevel();
        bool otro = actual != calidadTocada && calidadTocada < QualitySettings.names.Length;
        if (otro) QualitySettings.SetQualityLevel(calidadTocada, false);
        QualitySettings.lodBias = oLodBias; QualitySettings.maximumLODLevel = oMaxLod;
        QualitySettings.anisotropicFiltering = oAniso; QualitySettings.globalTextureMipmapLimit = oMipLimit;
        if (otro) QualitySettings.SetQualityLevel(actual, false);
        calidadTocada = -1;
    }

    // ================================================================ luces y camaras
    void TocarLuces()
    {
        foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include))
        {
            if (l == null || l.shadows == LightShadows.None || oLuces.ContainsKey(l)) continue;
            var d = l.GetUniversalAdditionalLightData();
            oLuces[l] = (l.shadows, d != null ? d.additionalLightsShadowResolutionTier : 0, d != null ? d.softShadowQuality : SoftShadowQuality.UsePipelineSettings);
            l.shadows = LightShadows.Soft;
            if (d != null)
            {
                d.additionalLightsShadowResolutionTier = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh;
                d.softShadowQuality = SoftShadowQuality.High;
            }
        }
    }

    void RestaurarLuces()
    {
        foreach (var kv in oLuces)
        {
            if (kv.Key == null) continue;
            kv.Key.shadows = kv.Value.tipo;
            var d = kv.Key.GetUniversalAdditionalLightData();
            if (d != null) { d.additionalLightsShadowResolutionTier = kv.Value.nivel; d.softShadowQuality = kv.Value.suave; }
        }
        oLuces.Clear();
    }

    void TocarCamaras()
    {
        foreach (var c in FindObjectsByType<Camera>(FindObjectsInactive.Include)) TocarCamara(c);
    }

    void TocarCamara(Camera c)
    {
        if (c == null) return;
        var d = c.GetUniversalAdditionalCameraData();
        if (d == null || oCamaras.ContainsKey(d) || d.renderType != CameraRenderType.Base) return;
        oCamaras[d] = (d.antialiasing, d.antialiasingQuality);
        d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        d.antialiasingQuality = AntialiasingQuality.High;
    }

    void RestaurarCamaras()
    {
        foreach (var kv in oCamaras)
        {
            if (kv.Key == null) continue;
            kv.Key.antialiasing = kv.Value.modo;
            kv.Key.antialiasingQuality = kv.Value.calidad;
        }
        oCamaras.Clear();
    }

    // ================================================================ cada frame
    void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        peso = Mathf.MoveTowards(peso, Activo ? 1f : 0f, dt * 2.5f);
        if (volumen != null)
        {
            volumen.weight = peso;
            volumen.enabled = peso > 0f;
            volumenExposicion.weight = peso;
            volumenExposicion.enabled = peso > 0f;
            ActualizarExposicion();
        }
        if (!Activo)
        {
            ActualizarRayos(null, 0f);
            return;
        }

        // si cambio la calidad o el pipeline mientras tanto, se vuelve a ajustar
        TocarPipeline();
        TocarCalidad();

        var cam = Camera.main;
        TocarCamara(cam);
        ActualizarEnfoque(cam, dt);
        ActualizarRayos(cam, peso);
        RealzarAmbiente();

        // F2 (antes F1; F1 es ahora el panel de pruebas, PanelAdmin, en cualquier modo)
        if (Input.GetKeyDown(KeyCode.F2)) { if (hudOculto) MostrarHud(); else OcultarHud(); }
        if (hudOculto && Time.unscaledTime >= siguienteHud) OcultarHud();
    }

    /// <summary>Profundidad de campo: enfoca al jugador (o a lo que haya en el centro de la pantalla).</summary>
    void ActualizarEnfoque(Camera cam, float dt)
    {
        if (cam == null || dof == null) return;
        if (jugador == null) jugador = FindAnyObjectByType<PlayerController>();
        float objetivo;
        if (jugador != null)
            objetivo = Vector3.Distance(cam.transform.position, jugador.transform.position + Vector3.up * 0.9f);
        else if (Physics.Raycast(cam.transform.position, cam.transform.forward, out var hit, 500f, ~0, QueryTriggerInteraction.Ignore))
            objetivo = hit.distance;
        else
            objetivo = 30f;
        objetivo = Mathf.Max(0.3f, objetivo);
        enfoque = Mathf.Lerp(enfoque, objetivo, 1f - Mathf.Exp(-8f * dt));
        dof.focusDistance.Override(enfoque);
        // de cerca se abre el diafragma (look macro, muy de "mundo diminuto"); de lejos se cierra
        dof.aperture.Override(Mathf.Lerp(5f, 10f, Mathf.InverseLerp(3f, 25f, enfoque)));
    }

    void ActualizarRayos(Camera cam, float k)
    {
        if (matRayos == null) return;
        Light s = RenderSettings.sun;
        float intensidad = 0f;
        Vector3 vp = Vector3.zero;
        Color color = Color.white;
        if (cam != null && k > 0f && s != null && s.isActiveAndEnabled && s.intensity > 0.01f)
        {
            Vector3 haciaSol = -s.transform.forward;
            vp = cam.WorldToViewportPoint(cam.transform.position + haciaSol * Mathf.Min(1000f, cam.farClipPlane * 0.5f));
            float frente = Vector3.Dot(cam.transform.forward, haciaSol);
            if (vp.z > 0f && frente > 0f)
            {
                // se apaga suave cuando el sol se va muy fuera de la pantalla
                float fuera = Mathf.Max(Mathf.Abs(vp.x - 0.5f), Mathf.Abs(vp.y - 0.5f));
                float borde = 1f - Mathf.SmoothStep(0.45f, 1.3f, fuera);
                var dc = DayNightCycle.Instance;
                bool esLuna = dc != null && s == dc.luna;
                float baseI = esLuna ? 0.9f : 1.1f;
                float atardecer = dc != null ? 1f + dc.Atardecer * 0.6f : 1f;    // al atardecer, mas rayos
                float afuera = 1f - Mathf.Clamp01(DayNightCycle.Encierro);
                intensidad = baseI * atardecer * borde * Mathf.Clamp01(frente * 2.5f) * afuera * k
                             * Mathf.Clamp(s.intensity, 0.3f, 1.6f);
                color = s.color;
            }
        }
        matRayos.SetVector(IdSol, new Vector4(vp.x, vp.y, intensidad, 0.55f));
        matRayos.SetColor(IdSolColor, color);
        matRayos.SetVector(IdRayos, new Vector4(0.9f, 0.972f, 1.1f, 0f));
    }

    /// <summary>
    /// Luz ambiental, reflejos y niebla algo mas ricos. Solo si el ciclo dia/noche los
    /// reescribe cada frame (si no, multiplicar aqui se acumularia).
    /// </summary>
    void RealzarAmbiente()
    {
        var dc = DayNightCycle.Instance;
        if (dc == null || !dc.isActiveAndEnabled) return;
        float k = peso;
        // luz de relleno del cielo y rebote del suelo: es lo que aclara las sombras en la realidad
        RenderSettings.ambientSkyColor = Escalar(RenderSettings.ambientSkyColor, Mathf.Lerp(1f, 1.15f, k));
        RenderSettings.ambientEquatorColor = Escalar(RenderSettings.ambientEquatorColor, Mathf.Lerp(1f, 1.18f, k));
        RenderSettings.ambientGroundColor = Escalar(RenderSettings.ambientGroundColor, Mathf.Lerp(1f, 1.2f, k));
        // los reflejos del cielo se quedan como en el juego: duplicarlos hacia que el metal pareciera un espejo
        RenderSettings.fogDensity *= Mathf.Lerp(1f, 1.1f, k);      // mas profundidad atmosferica
        if (dc.sol != null && dc.sol.enabled) dc.sol.intensity *= Mathf.Lerp(1f, 1.1f, k);
    }

    static Color Escalar(Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k, c.a); }

    // ================================================================ HUD (F1)
    void OcultarHud()
    {
        hudOculto = true;
        siguienteHud = Time.unscaledTime + 0.5f;
        foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
        {
            if (c == null || !c.enabled || !c.isRootCanvas || c.renderMode == RenderMode.WorldSpace) continue;
            if (c.GetComponentInParent<MenuUI>() != null) continue;     // el menu de pausa se sigue viendo
            c.enabled = false;
            canvasOcultos.Add(c);
        }
    }

    void MostrarHud()
    {
        foreach (var c in canvasOcultos) if (c != null) c.enabled = true;
        canvasOcultos.Clear();
        hudOculto = false;
    }
}
