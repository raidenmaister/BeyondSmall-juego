using System.IO;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;

/// <summary>
/// Conecta el DirectorTrailer con Unity Recorder: cada toma se graba fotograma a fotograma (60 fps exactos aunque
/// el PC vaya lento) en Docs/Trailer/tomas/nombre.mp4, a 1920x1080, H.264 de calidad alta y con el audio del juego.
/// </summary>
[InitializeOnLoad]
public static class GrabadorTrailer
{
    public const string Carpeta = "Docs/Trailer/tomas";
    public const int Ancho = 1920, Alto = 1080;

    static RecorderController controlador;
    static RecorderControllerSettings ajustes;

    static GrabadorTrailer()
    {
        DirectorTrailer.EmpezarRecorder = Empezar;
        DirectorTrailer.PararRecorder = Parar;
        EditorApplication.playModeStateChanged += AlCambiarPlay;
    }

    static void AlCambiarPlay(PlayModeStateChange c)
    {
        if (c == PlayModeStateChange.ExitingPlayMode) Parar();
        // al volver al editor ya no hay grabacion: el siguiente Play normal vuelve a tener su intro
        if (c == PlayModeStateChange.EnteredEditMode) SessionState.SetBool(DirectorTrailer.ClaveSesion, false);
    }

    /// <summary>Entra en Play listo para grabar (sin la intro de despertar).</summary>
    [MenuItem("Herramientas/Trailer/Entrar en Play para grabar")]
    public static void EntrarEnPlay()
    {
        SessionState.SetBool(DirectorTrailer.ClaveSesion, true);
        if (!EditorApplication.isPlaying) EditorApplication.isPlaying = true;
    }

    public static bool Grabando => controlador != null && controlador.IsRecording();

    static void Empezar(string nombre)
    {
        Parar();
        string raiz = Path.GetDirectoryName(Application.dataPath).Replace('\\', '/');
        Directory.CreateDirectory(raiz + "/" + Carpeta);

        ajustes = ScriptableObject.CreateInstance<RecorderControllerSettings>();
        var video = ScriptableObject.CreateInstance<MovieRecorderSettings>();
        video.name = "Trailer";
        video.Enabled = true;
        video.EncoderSettings = new CoreEncoderSettings
        {
            Codec = CoreEncoderSettings.OutputCodec.MP4,
            EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.Custom,
            TargetBitRate = 45f,            // Mbps: las tomas son material intermedio, que no se note la compresion
            EncodingProfile = CoreEncoderSettings.H264EncodingProfile.High,
        };
        video.ImageInputSettings = new GameViewInputSettings { OutputWidth = Ancho, OutputHeight = Alto };
        video.CaptureAudio = true;
        video.OutputFile = raiz + "/" + Carpeta + "/" + nombre;
        ajustes.AddRecorderSettings(video);
        ajustes.SetRecordModeToManual();
        ajustes.FrameRate = DirectorTrailer.Fps;
        ajustes.FrameRatePlayback = FrameRatePlayback.Constant;
        ajustes.CapFrameRate = false;       // offline: sin esperar al reloj real

        controlador = new RecorderController(ajustes);
        controlador.PrepareRecording();
        if (!controlador.StartRecording()) Debug.LogError("[Trailer] Unity Recorder no pudo empezar: " + nombre);
    }

    static void Parar()
    {
        if (controlador != null && controlador.IsRecording()) controlador.StopRecording();
        controlador = null;
        if (ajustes != null) Object.DestroyImmediate(ajustes);
        ajustes = null;
    }
}
