using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Mas tomas del video de gameplay: paseos por las zonas (colmena, cloaca), la oleada vista desde arriba
/// y cocinar y comer con el HUD a la vista. Misma clase que TomasTrailer / TomasGameplay.
/// </summary>
public static partial class TomasTrailer
{
    [MenuItem(G + "Tanda 2: paseos, oleada y cocina")]
    public static void Tanda2()
    {
        Cola(H(PaseoColmena), H(PaseoCloaca), H(Oleada), H(Cocinar));
    }

    /// <summary>
    /// El nino camina por una zona hacia donde hay mas sitio libre, con la camara a su espalda.
    /// Sirve para ensenar cada escenario "jugado" antes de su coloso.
    /// </summary>
    static void Paseo(string toma, Vector3 centro, float hora, bool antorcha, float relleno, float dur, bool corriendo)
    {
        var d = Listo(); if (d == null) return;
        Partida.Dif = Dificultad.Pacifico; d.Hora(hora); Arma(d, null);
        Vector3 suelo = DirectorTrailer.Suelo(centro.x, centro.z, centro.y + 2.5f, 14f);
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
        // empieza un poco atras para tener mas camino por delante
        float atras = Mathf.Clamp(dist[(mk + 18) % 36] - 2f, 0f, 5f);
        Vector3 ini = DirectorTrailer.Suelo(suelo.x - fw.x * atras, suelo.z - fw.z * atras, suelo.y + 3f, 10f);
        d.Tele(ini + Vector3.up * 0.25f, yaw);
        if (relleno > 0f)
        {
            var luz = d.Temporal(new GameObject("Trailer_LuzRelleno")).AddComponent<Light>();
            luz.type = LightType.Point; luz.color = new Color(1f, 0.9f, 0.75f); luz.intensity = relleno; luz.range = 34f;
            luz.transform.position = suelo + fw * Mathf.Min(mejor * 0.5f, 10f) + Vector3.up * 3.5f;
        }
        if (antorcha) { d.En(-1.4f, () => d.Dar("Antorcha")); d.En(0.4f, () => d.Pulsar(Controles.Accion.Antorcha)); }
        d.mano = 0.03f;
        d.En(-1.0f, () => d.CamSeguir(new Vector3(1.2f, 2.0f, -4.4f), R(yaw, 0f, 1.2f, 4f), 60f, null, 0.28f));
        Vector3 meta = suelo + fw * Mathf.Clamp(mejor - 2.5f, 3f, 26f);
        d.En(antorcha ? 1.1f : 0.1f, () => d.Ir(DirectorTrailer.Suelo(meta.x, meta.z, suelo.y + 4f, 14f), corriendo, 0.8f));
        if (antorcha) d.En(dur - 0.1f, () => { if (Antorcha.Encendida) Antorcha.Apagar(); });
        d.Rodar(toma, dur, 1.6f);
    }

    [MenuItem(G + "j10 Paseo por la colmena (sala de las larvas)")]
    public static void PaseoColmena() { Paseo("j10_colmena", new Vector3(-189f, 124.5f, -137f), 12f, false, 0f, 8f, false); }

    [MenuItem(G + "j11 Paseo por la cloaca con antorcha")]
    public static void PaseoCloaca() { Paseo("j11_cloaca", new Vector3(150f, -33f, 232f), 12f, true, 26f, 8f, false); }

    [MenuItem(G + "j9 Oleada vista desde arriba: correr, girarse y aplastar")]
    public static void Oleada()
    {
        var d = Listo(); if (d == null) return;
        d.Hora(17.6f);
        Vector3 a = S(27f, -33f), b = S(-26f, -33f);
        d.QuitarPapeles((a + b) * 0.5f, 65f);
        d.Tele(a + Vector3.up * 0.3f, -90f);
        d.En(-1.2f, () => { d.Dar("MartilloCuerno"); Armas.Instancia.Equipar(Armas.Buscar("MartilloCuerno")); });
        var lista = Horda(d, 44, 23, Plaga, r => new Vector3(33f + (float)r.NextDouble() * 30f, 0f, -46f + (float)r.NextDouble() * 26f), 1.0f, 1.3f, 0.3f);
        d.mano = 0.03f; d.camColision = false;
        // dron: desde arriba y por detras, el nino delante y la manada entrando por abajo
        d.En(-0.7f, () => d.CamSeguir(new Vector3(0f, 12f, -9f), new Vector3(0f, 0.5f, 0f), 60f, -90f, 0.3f));
        d.En(-0.5f, () => d.Ir(b, true));
        // se planta, se gira y reparte con el martillo
        d.En(4.2f, () => d.CamSeguirViaje(new Vector3(0f, 8f, -8f), new Vector3(0f, 0.8f, 0f), 58f, 3f, 90f));
        Pelear(d, lista, 4.0f, 12f, 0.12f, 2.6f, 4.0f, true);
        d.Rodar("j9_oleada", 12f, 0.9f);
    }

    [MenuItem(G + "j13 Cocinar y comer en la fogata (con HUD)")]
    public static void Cocinar()
    {
        var d = Listo(); if (d == null) return;
        Partida.Dif = Dificultad.Pacifico;
        d.Hora(20.6f); Arma(d, null);
        var camp = UnityEngine.Object.FindAnyObjectByType<Campfire>();
        Vector3 f = camp.transform.position;
        d.QuitarPapeles(f, 30f);
        Vector3 k = S(f.x + 2.6f, f.z + 0.8f);
        d.Tele(k + Vector3.up * 0.2f, 0f); d.Encarar(f);
        Vector3 atras = (k - f); atras.y = 0f; atras.Normalize(); Vector3 lado = Vector3.Cross(Vector3.up, atras);
        // tiene hambre: la barra de comida va a subir cuando coma
        d.sinHambre = false;
        d.En(-1.4f, () => { d.Dar("Carne", 3); if (PlayerHunger.Instance != null) PlayerHunger.Instance.SetFood(32f); });
        string[] quien = { "Escarabajo rinoceronte", "Cochinilla", "Hormigas" };
        float[] ang = { 115f, 215f, 255f }; float[] rad = { 5.4f, 4.8f, 5.2f };
        float baseYaw = Mathf.Atan2(atras.x, atras.z) * Mathf.Rad2Deg;
        for (int i = 0; i < quien.Length; i++)
        {
            Vector3 p = f + Quaternion.Euler(0f, baseYaw + ang[i], 0f) * Vector3.forward * rad[i];
            p = S(p.x, p.z);
            Figurante(d, quien[i], p, Yaw(p, f));
        }
        var luz = d.Temporal(new GameObject("Trailer_LuzFogata")).AddComponent<Light>();
        luz.type = LightType.Point; luz.color = new Color(1f, 0.62f, 0.3f); luz.intensity = 14f; luz.range = 13f;
        luz.transform.position = f + Vector3.up * 1.6f;
        d.mano = 0.01f; d.camColision = false;
        Vector3 c0 = k + atras * 4.6f + lado * 1.6f + Vector3.up * 2.5f, mira = Vector3.Lerp(f, k, 0.35f) + Vector3.up * 0.9f;
        d.CamFija(c0, mira, 50f);
        d.En(0f, () => d.CamViaje(c0 - atras * 1.0f - lado * 0.5f, mira, 46f, 10f, DirectorTrailer.Lineal));
        d.En(0.5f, () => d.Pulsar(Controles.Accion.Cocinar));
        d.En(0.8f, () => { if (!camp.Cocinando) camp.Empezar(); });
        foreach (float t in new[] { 4.7f, 8.3f }) d.En(t, () => d.Pulsar(Controles.Accion.Comer));
        d.En(9.9f, () => { camp.Detener(); d.sinHambre = true; });
        d.Rodar("j13_cocinar", 10f, 2.0f);
    }
    [MenuItem(G + "Tanda 3: sigilo y pelea de noche")]
    public static void Tanda3() { Cola(H(Sigilo), H(NocheAntorcha)); }

    [MenuItem(G + "j14 Sigilo: agachado por detras de la rata dormida")]
    public static void Sigilo()
    {
        var d = Listo(); if (d == null) return;
        Partida.Dif = Dificultad.Pacifico; d.Hora(14.5f); Arma(d, null);
        Vector3 a = S(22f, -34f), b = S(-8f, -34f);
        d.QuitarPapeles((a + b) * 0.5f, 55f);
        d.Tele(a + Vector3.up * 0.3f, -90f);
        // la rata guardiana, de espaldas al camino; al final nota algo y gira la cabeza
        var rata = Figurante(d, "Rata guardiana", S(7f, -27.2f), 0f);
        Girar(d, rata, 0f, -150f, 5.6f, 0.9f);
        d.mano = 0.02f;
        d.En(-0.9f, () => d.CamSeguir(new Vector3(1.9f, 1.5f, -4.6f), R(-90f, 0.6f, 0.9f, 5f), 54f, -90f, 0.25f));
        d.En(-0.6f, () => d.Mantener(Controles.Accion.Agacharse, true));
        d.En(-0.4f, () => d.Ir(b, false, 0.5f));
        d.En(7.4f, () => d.Mantener(Controles.Accion.Agacharse, false));
        d.Rodar("j14_sigilo", 7.5f, 1.2f);
    }

    [MenuItem(G + "j17 De noche: antorcha en una mano y lanza en la otra")]
    public static void NocheAntorcha()
    {
        var d = Listo(); if (d == null) return;
        d.Hora(22.2f);
        Vector3 c = S(14f, -33f);
        d.QuitarPapeles(c, 55f);
        d.Tele(c + Vector3.up * 0.3f, -90f);
        d.En(-1.6f, () => { d.Dar("Antorcha"); d.Dar("Lanza"); Armas.Instancia.Equipar(Armas.Buscar("Lanza")); });
        d.En(-1.0f, () => { if (!Antorcha.Encendida) d.Pulsar(Controles.Accion.Antorcha); });
        var lista = Horda(d, 9, 41, new[] { "Araña negra" }, r => c + Quaternion.Euler(0f, -90f - 80f + (float)r.NextDouble() * 160f, 0f) * Vector3.forward * (11f + (float)r.NextDouble() * 16f), 0.85f, 1.1f, 0.9f, c);
        d.mano = 0.035f; d.sigSuaveYaw = 0.55f;
        d.En(-0.8f, () => d.CamSeguir(new Vector3(1.5f, 2.2f, -5.4f), new Vector3(0f, 1.3f, 0f), 58f, -90f, 0.22f));
        Pelear(d, lista, -0.2f, 9f, 0.1f, 2.7f, 3.8f, false, true);
        d.En(8.9f, () => { if (Antorcha.Encendida) Antorcha.Apagar(); });
        d.Rodar("j17_noche", 9f, 1.8f);
    }
}
