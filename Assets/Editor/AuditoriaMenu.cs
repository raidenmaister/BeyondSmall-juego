using System.Collections.Generic;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Herramientas > Auditoria > Textos del menu (en Play): abre una por una todas las pantallas del menu
/// (principal o pausa, segun la escena) y busca textos encimados, textos que se salen de su caja o de la
/// pantalla y textos cortados. Mide las letras de verdad (textBounds), no los rectangulos de diseño.
/// El resultado sale por la consola. Sirve tanto en MenuPrincipal como en la escena del juego.
/// </summary>
public static class AuditoriaMenu
{
    const BindingFlags Priv = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    [MenuItem("Herramientas/Auditoria/Textos del menu (en Play)")]
    static void Menu()
    {
        if (!EditorApplication.isPlaying) { Debug.LogError("[Menu] Dale Play primero."); return; }
        Debug.Log(RevisarTodo());
    }

    static MenuUI Ui() { return Object.FindAnyObjectByType<MenuUI>(); }

    static object Llamar(MenuUI ui, string metodo, params object[] args)
    {
        var m = typeof(MenuUI).GetMethod(metodo, Priv);
        if (m == null) throw new System.Exception("MenuUI no tiene " + metodo);
        return m.Invoke(ui, args);
    }

    /// <summary>Cierra todo hasta la lista principal.</summary>
    public static void AlPrincipio()
    {
        var ui = Ui(); if (ui == null) return;
        var pila = (System.Collections.IList)typeof(MenuUI).GetField("pila", Priv).GetValue(ui);
        int guarda = 0;
        while (pila.Count > 1 && guarda++ < 20) Llamar(ui, "Atras");
    }

    /// <summary>Abre una pantalla por su nombre corto (para capturas y pruebas).</summary>
    public static string Abrir(string cual)
    {
        var ui = Ui(); if (ui == null) return "sin MenuUI";
        AlPrincipio();
        System.Action nada = () => { };
        switch (cual)
        {
            case "lista": break;
            case "partidas": Llamar(ui, "AbrirPartidas"); break;
            case "ranura": Llamar(ui, "AbrirRanura", 0); break;
            case "dificultad": Llamar(ui, "AbrirDificultad", 0); break;
            case "audio": Llamar(ui, "AbrirOpciones", 0); break;
            case "video": Llamar(ui, "AbrirOpciones", 1); break;
            case "controles": Llamar(ui, "AbrirOpciones", 2); break;
            case "juego": Llamar(ui, "AbrirOpciones", 3); break;
            case "creditos": Llamar(ui, "AbrirCreditos"); break;
            case "confirmar": Llamar(ui, "Confirmar", "¿Salir del juego?", nada); break;
            case "confirmar2": Llamar(ui, "Confirmar", "¿Salir del juego?\n<size=70%><color=#9aa>Es una partida de prueba: no se guardara.</color></size>", nada); break;
            case "confirmar3": Llamar(ui, "Confirmar", "¿Empezar de nuevo en la Partida 3?\n<size=70%><color=#9aa>Se borrara lo que tenias guardado.</color></size>", nada); break;
            default: return "pantalla desconocida: " + cual;
        }
        Canvas.ForceUpdateCanvases();
        return "abierta " + cual;
    }

    public static readonly string[] Pantallas =
    {
        "lista", "partidas", "ranura", "dificultad", "audio", "video", "controles", "juego", "creditos", "confirmar", "confirmar2", "confirmar3",
    };

    public static string RevisarTodo()
    {
        var sb = new StringBuilder();
        var ui = Ui();
        if (ui == null) return "[Menu] No hay MenuUI en la escena.";
        // en la escena del juego el menu es la pausa: hay que abrirla
        bool pausa = Object.FindAnyObjectByType<PlayerController>() != null;
        var abierto = typeof(MenuUI).GetField("abierto", Priv);
        if (pausa && !(bool)abierto.GetValue(ui)) Llamar(ui, "AbrirPausa");
        sb.AppendLine("[Menu] Auditoria de textos (" + (pausa ? "pausa" : "menu principal") + ", pantalla " + Screen.width + " x " + Screen.height + ")");
        int total = 0;
        foreach (var p in Pantallas)
        {
            if (pausa && (p == "partidas" || p == "ranura" || p == "dificultad" || p == "creditos")) continue;
            string r;
            try { Abrir(p); r = Revisar(out int n); total += n; }
            catch (System.Exception e) { r = "  ERROR: " + (e.InnerException != null ? e.InnerException.Message : e.Message) + "\n"; total++; }
            sb.AppendLine("== " + p); sb.Append(r);
        }
        AlPrincipio();
        if (pausa) Llamar(ui, "CerrarPausa");
        sb.AppendLine(total == 0 ? "SIN PROBLEMAS" : "PROBLEMAS: " + total);
        return sb.ToString();
    }

    // ------------------------------------------------------------------ tamaño de la vista de juego
    const string ClaveIndice = "AuditoriaMenu.indiceOriginal";

    /// <summary>
    /// Pone la vista Game a un tamaño fijo para probar otras proporciones (16:9, 21:9, 4:3...). Con (0, 0) vuelve
    /// al tamaño que tenia y quita los tamaños de prueba. Hay que esperar un cuadro para que Screen cambie.
    /// </summary>
    public static string Tamano(int w, int h)
    {
        var asm = typeof(Editor).Assembly;
        var tipoVista = asm.GetType("UnityEditor.GameView");
        var vistas = Resources.FindObjectsOfTypeAll(tipoVista);
        if (vistas.Length == 0) return "no hay vista Game abierta";
        var vista = (EditorWindow)vistas[0];
        var tipoTamanos = asm.GetType("UnityEditor.GameViewSizes");
        var unico = typeof(ScriptableSingleton<>).MakeGenericType(tipoTamanos).GetProperty("instance").GetValue(null);
        var grupo = tipoTamanos.GetProperty("currentGroup", Priv).GetValue(unico);
        var tg = grupo.GetType();
        var propIndice = tipoVista.GetProperty("selectedSizeIndex", Priv);
        int total = (int)tg.GetMethod("GetTotalCount").Invoke(grupo, null);
        int integrados = (int)tg.GetMethod("GetBuiltinCount").Invoke(grupo, null);

        if (w <= 0 || h <= 0)
        {
            int original = SessionState.GetInt(ClaveIndice, -1);
            // quitar los tamaños de prueba (de atras hacia adelante)
            for (int i = total - 1; i >= integrados; i--)
            {
                var s = tg.GetMethod("GetGameViewSize").Invoke(grupo, new object[] { i });
                string nombre = (string)s.GetType().GetProperty("baseText").GetValue(s);
                if (nombre != null && nombre.StartsWith("Auditoria ")) tg.GetMethod("RemoveCustomSize").Invoke(grupo, new object[] { i });
            }
            if (original >= 0) { propIndice.SetValue(vista, original); SessionState.EraseInt(ClaveIndice); }
            vista.Repaint();
            return "vista Game restaurada";
        }

        if (SessionState.GetInt(ClaveIndice, -1) < 0) SessionState.SetInt(ClaveIndice, (int)propIndice.GetValue(vista));
        string etiqueta = "Auditoria " + w + "x" + h;
        int indice = -1;
        for (int i = 0; i < total; i++)
        {
            var s = tg.GetMethod("GetGameViewSize").Invoke(grupo, new object[] { i });
            if ((string)s.GetType().GetProperty("baseText").GetValue(s) == etiqueta) { indice = i; break; }
        }
        if (indice < 0)
        {
            var tipoTam = asm.GetType("UnityEditor.GameViewSize");
            var tipoClase = asm.GetType("UnityEditor.GameViewSizeType");
            var nuevo = System.Activator.CreateInstance(tipoTam, System.Enum.Parse(tipoClase, "FixedResolution"), w, h, etiqueta);
            tg.GetMethod("AddCustomSize").Invoke(grupo, new[] { nuevo });
            indice = (int)tg.GetMethod("GetTotalCount").Invoke(grupo, null) - 1;
        }
        propIndice.SetValue(vista, indice);
        vista.Repaint();
        return "vista Game a " + w + " x " + h;
    }

    class Caja { public TMP_Text t; public Rect r; public string ruta; }

    /// <summary>Revisa la pantalla que esta arriba ahora mismo.</summary>
    public static string Revisar(out int problemas)
    {
        problemas = 0;
        var sb = new StringBuilder();
        var ui = Ui(); if (ui == null) return "sin MenuUI\n";
        Canvas.ForceUpdateCanvases();
        var pila = (System.Collections.IList)typeof(MenuUI).GetField("pila", Priv).GetValue(ui);
        if (pila.Count == 0) return "  (sin pantalla)\n";
        object actual = pila[pila.Count - 1];
        var raiz = (GameObject)actual.GetType().GetField("raiz").GetValue(actual);
        var canvas = raiz.GetComponentInParent<Canvas>();
        float k = canvas != null ? canvas.scaleFactor : 1f;        // de unidades del menu a pixeles
        var pantalla = new Rect(0, 0, Screen.width, Screen.height);
        var caja = raiz.transform.Find("Caja") as RectTransform;
        Rect limites = caja != null ? Mundo(caja) : pantalla;

        var cajas = new List<Caja>();
        foreach (var t in raiz.GetComponentsInChildren<TMP_Text>(false))
        {
            if (!t.enabled || string.IsNullOrEmpty(t.text) || t.color.a < 0.05f) continue;
            t.ForceMeshUpdate();
            var b = t.textBounds;
            if (b.size.x <= 0.01f || b.size.y <= 0.01f) continue;
            Rect r = Mundo(t.rectTransform, b);
            string ruta = Ruta(t.transform, raiz.transform);
            // lo que tapa una mascara no se ve: se recorta
            bool visible = true;
            foreach (var m in t.GetComponentsInParent<RectMask2D>())
            {
                Rect rm = Mundo((RectTransform)m.transform);
                r = Interseccion(r, rm);
                if (r.width <= 1f || r.height <= 1f) { visible = false; break; }
            }
            if (!visible) continue;
            cajas.Add(new Caja { t = t, r = r, ruta = ruta });

            // se sale de la pantalla o de su panel
            if (Fuera(r, pantalla, 1f)) { sb.AppendLine("  FUERA DE PANTALLA  " + ruta + "  \"" + Corto(t) + "\""); problemas++; }
            else if (caja != null && Fuera(r, limites, 1f)) { sb.AppendLine("  FUERA DEL PANEL  " + ruta + "  \"" + Corto(t) + "\""); problemas++; }
            // las letras no caben en su rectangulo (se montarian sobre lo de al lado)
            Rect propio = Mundo(t.rectTransform);
            if (b.size.x * k > propio.width + 2f && t.textWrappingMode == TextWrappingModes.NoWrap)
            { sb.AppendLine("  MAS ANCHO QUE SU HUECO (" + Mathf.RoundToInt(b.size.x) + " > " + Mathf.RoundToInt(propio.width / k) + ")  " + ruta + "  \"" + Corto(t) + "\""); problemas++; }
            if (t.isTextTruncated) { sb.AppendLine("  CORTADO  " + ruta + "  \"" + Corto(t) + "\""); problemas++; }
        }
        // parejas encimadas
        for (int i = 0; i < cajas.Count; i++)
            for (int j = i + 1; j < cajas.Count; j++)
            {
                Rect x = Interseccion(cajas[i].r, cajas[j].r);
                if (x.width > 3f * k && x.height > 3f * k)
                {
                    sb.AppendLine("  ENCIMADOS  \"" + Corto(cajas[i].t) + "\" (" + cajas[i].ruta + ")  y  \"" + Corto(cajas[j].t) + "\" (" + cajas[j].ruta + ")  " + Mathf.RoundToInt(x.width / k) + " x " + Mathf.RoundToInt(x.height / k));
                    problemas++;
                }
            }
        // texto encima de una barra deslizante
        foreach (var img in raiz.GetComponentsInChildren<Image>(false))
        {
            if (img.name != "Barra" && img.transform.parent.name != "Barra") continue;
            Rect rb = Mundo(img.rectTransform);
            foreach (var c in cajas)
            {
                if (!c.t.transform.IsChildOf(img.transform.parent.parent) && !c.t.transform.IsChildOf(img.transform.parent)) continue;
                Rect x = Interseccion(rb, c.r);
                if (x.width > 3f * k && x.height > 1f) { sb.AppendLine("  TEXTO SOBRE LA BARRA  \"" + Corto(c.t) + "\" (" + c.ruta + ")"); problemas++; }
            }
        }
        if (problemas == 0) sb.AppendLine("  bien (" + cajas.Count + " textos)");
        return sb.ToString();
    }

    static string Corto(TMP_Text t)
    {
        string s = t.GetParsedText().Replace("\n", " / ");
        return s.Length > 46 ? s.Substring(0, 46) + "..." : s;
    }

    static string Ruta(Transform t, Transform raiz)
    {
        string s = t.name;
        for (var p = t.parent; p != null && p != raiz; p = p.parent) s = p.name + "/" + s;
        return s;
    }

    static Rect Mundo(RectTransform rt)
    {
        var c = new Vector3[4]; rt.GetWorldCorners(c);
        return Rect.MinMaxRect(Mathf.Min(c[0].x, c[2].x), Mathf.Min(c[0].y, c[2].y), Mathf.Max(c[0].x, c[2].x), Mathf.Max(c[0].y, c[2].y));
    }

    static Rect Mundo(RectTransform rt, Bounds local)
    {
        Vector3 a = rt.TransformPoint(local.min), b = rt.TransformPoint(local.max);
        return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
    }

    static Rect Interseccion(Rect a, Rect b)
    {
        float x0 = Mathf.Max(a.xMin, b.xMin), x1 = Mathf.Min(a.xMax, b.xMax), y0 = Mathf.Max(a.yMin, b.yMin), y1 = Mathf.Min(a.yMax, b.yMax);
        return x1 > x0 && y1 > y0 ? Rect.MinMaxRect(x0, y0, x1, y1) : new Rect(0, 0, 0, 0);
    }

    static bool Fuera(Rect r, Rect limite, float margen)
    {
        return r.xMin < limite.xMin - margen || r.xMax > limite.xMax + margen || r.yMin < limite.yMin - margen || r.yMax > limite.yMax + margen;
    }
}
