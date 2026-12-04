using UnityEngine;
using System;
using System.Collections.Generic;
public static class GuardadoPartida
{
    private const string ClaveNivel = "UltimaChispa_Nivel";
    private const string ClaveCheckpoint = "UltimaChispa_Checkpoint";
    private const string ClaveIdCheckpoint = "UltimaChispa_CheckpointId";

    public static bool HayPartida =>
        PlayerPrefs.HasKey(ClaveNivel) &&
        PlayerPrefs.HasKey(ClaveCheckpoint);

    public static string NivelGuardado =>
        PlayerPrefs.GetString(ClaveNivel, "");

    public static int ObtenerCheckpoint(string nombreNivel)
    {
        if (!HayPartida || NivelGuardado != nombreNivel)
            return 0;

        return PlayerPrefs.GetInt(ClaveCheckpoint, 0);
    }

    public static string ObtenerIdCheckpoint(string nombreNivel) =>
        ObtenerCheckpoint(nombreNivel) > 0 ? PlayerPrefs.GetString(ClaveIdCheckpoint, "") : "";

    public static void Guardar(string nombreNivel, int orden, string idCheckpoint = null)
    {
        if (string.IsNullOrEmpty(nombreNivel) || orden < 1)
            return;

        PlayerPrefs.SetString(ClaveNivel, nombreNivel);
        PlayerPrefs.SetInt(ClaveCheckpoint, orden);
        if (string.IsNullOrWhiteSpace(idCheckpoint))
            PlayerPrefs.DeleteKey(ClaveIdCheckpoint);
        else
            PlayerPrefs.SetString(ClaveIdCheckpoint, idCheckpoint);
        PlayerPrefs.Save();

        Debug.Log(
            $"Partida guardada: {nombreNivel}, checkpoint {orden}"
        );
    }

    public static void GuardarInicioNivel(string nombreNivel)
    {
        if (string.IsNullOrWhiteSpace(nombreNivel))
            return;

        PlayerPrefs.SetString(ClaveNivel, nombreNivel);
        PlayerPrefs.SetInt(ClaveCheckpoint, 0);
        PlayerPrefs.DeleteKey(ClaveIdCheckpoint);
        PlayerPrefs.Save();

        Debug.Log($"Partida guardada: inicio de {nombreNivel}");
    }

    private const string ClaveCristales = "UltimaChispa_Cristales";

    [Serializable]
    private class CristalGuardado
    {
        public string nivel;
        public string id;
    }

    [Serializable]
    private class DatosCristales
    {
        public List<CristalGuardado> recogidos = new List<CristalGuardado>();
    }

    private static DatosCristales LeerCristales()
    {
        string json = PlayerPrefs.GetString(ClaveCristales, "");

        if (string.IsNullOrEmpty(json))
            return new DatosCristales();

        DatosCristales datos = JsonUtility.FromJson<DatosCristales>(json);

        if (datos == null)
            datos = new DatosCristales();

        if (datos.recogidos == null)
            datos.recogidos = new List<CristalGuardado>();

        return datos;
    }

    public static bool CristalRecogido(string nivel, string id)
    {
        DatosCristales datos = LeerCristales();

        return datos.recogidos.Exists(
            cristal => cristal.nivel == nivel && cristal.id == id
        );
    }

    public static bool GuardarCristal(string nivel, string id)
    {
        if (string.IsNullOrWhiteSpace(nivel) ||
            string.IsNullOrWhiteSpace(id))
            return false;

        DatosCristales datos = LeerCristales();

        bool repetido = datos.recogidos.Exists(
            cristal => cristal.nivel == nivel && cristal.id == id
        );

        if (repetido)
            return false;

        datos.recogidos.Add(new CristalGuardado
        {
            nivel = nivel,
            id = id
        });

        PlayerPrefs.SetString(
            ClaveCristales,
            JsonUtility.ToJson(datos)
        );

        // Permite continuar incluso si aún no tocaste un checkpoint.
        if (!HayPartida)
        {
            PlayerPrefs.SetString(ClaveNivel, nivel);
            PlayerPrefs.SetInt(ClaveCheckpoint, 0);
        }

        PlayerPrefs.Save();
        return true;
    }

    public static int ObtenerCristalesNivel(string nivel)
    {
        return LeerCristales().recogidos.FindAll(
            cristal => cristal.nivel == nivel
        ).Count;
    }

    public static int ObtenerTotalCristales()
    {
        return LeerCristales().recogidos.Count;
    }

    // Se conserva por separado para respetar checkpoints y cristales existentes.
    private const string ClaveProgreso = "UltimaChispa_ProgresoMecanicas_v1";

    [Serializable]
    private class EstadoGuardado
    {
        public string nivel;
        public string tipo;
        public string id;
    }

    [Serializable]
    private class DatosProgreso
    {
        public bool tieneDatosLuz;
        public bool luzDesbloqueada;
        public int cargasLuz;
        public List<EstadoGuardado> estados = new List<EstadoGuardado>();
    }

    private static DatosProgreso LeerProgreso()
    {
        string json = PlayerPrefs.GetString(ClaveProgreso, "");
        if (string.IsNullOrEmpty(json))
            return new DatosProgreso();

        DatosProgreso datos;
        try { datos = JsonUtility.FromJson<DatosProgreso>(json); }
        catch (ArgumentException)
        {
            Debug.LogWarning("No se pudo leer el progreso de mecanicas.");
            return new DatosProgreso();
        }
        if (datos == null) datos = new DatosProgreso();
        if (datos.estados == null) datos.estados = new List<EstadoGuardado>();
        return datos;
    }

    private static void EscribirProgreso(DatosProgreso datos, string nivel)
    {
        PlayerPrefs.SetString(ClaveProgreso, JsonUtility.ToJson(datos));
        // Mantiene el ultimo checkpoint; solo crea una partida si no existe.
        if (!HayPartida && !string.IsNullOrWhiteSpace(nivel))
        {
            PlayerPrefs.SetString(ClaveNivel, nivel);
            PlayerPrefs.SetInt(ClaveCheckpoint, 0);
        }
        PlayerPrefs.Save();
    }

    public static bool ObtenerLuz(out bool desbloqueada, out int cargas)
    {
        DatosProgreso datos = LeerProgreso();
        desbloqueada = datos.luzDesbloqueada;
        cargas = Mathf.Max(0, datos.cargasLuz);
        return datos.tieneDatosLuz;
    }

    public static void GuardarLuz(string nivel, bool desbloqueada, int cargas)
    {
        DatosProgreso datos = LeerProgreso();
        if (datos.luzDesbloqueada && !desbloqueada)
            return;

        datos.tieneDatosLuz = true;
        datos.luzDesbloqueada = desbloqueada;
        datos.cargasLuz = desbloqueada ? Mathf.Max(0, cargas) : 0;
        EscribirProgreso(datos, nivel);
    }

    public static bool EstadoConseguido(string nivel, string tipo, string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return false;
        return LeerProgreso().estados.Exists(e =>
            e.nivel == nivel && e.tipo == tipo && e.id == id);
    }

    public static void GuardarEstado(string nivel, string tipo, string id)
    {
        if (string.IsNullOrWhiteSpace(nivel) ||
            string.IsNullOrWhiteSpace(tipo) || string.IsNullOrWhiteSpace(id))
            return;
        DatosProgreso datos = LeerProgreso();
        if (datos.estados.Exists(e =>
            e.nivel == nivel && e.tipo == tipo && e.id == id)) return;
        datos.estados.Add(new EstadoGuardado { nivel = nivel, tipo = tipo, id = id });
        EscribirProgreso(datos, nivel);
    }

    public static void ReiniciarProgresoJefe(
    string nivel,
    string tipo,
    string idJefe,
    string idVictoria,
    string[] idsCristales)
    {
        if (string.IsNullOrWhiteSpace(nivel) || idsCristales == null)
            return;

        DatosProgreso progreso = LeerProgreso();

        progreso.estados.RemoveAll(e =>
            e.nivel == nivel &&
            e.tipo == tipo &&
            (e.id == idJefe || e.id == idVictoria));

        DatosCristales cristales = LeerCristales();
        var ids = new HashSet<string>(idsCristales);

        cristales.recogidos.RemoveAll(c =>
            c.nivel == nivel && ids.Contains(c.id));

        PlayerPrefs.SetString(
            ClaveProgreso, JsonUtility.ToJson(progreso));

        PlayerPrefs.SetString(
            ClaveCristales, JsonUtility.ToJson(cristales));

        PlayerPrefs.Save();
    }

    public static void BorrarPartida()
    {
        PlayerPrefs.DeleteKey(ClaveNivel);
        PlayerPrefs.DeleteKey(ClaveCheckpoint);
        PlayerPrefs.DeleteKey(ClaveIdCheckpoint);
        PlayerPrefs.DeleteKey(ClaveCristales);
        PlayerPrefs.DeleteKey(ClaveProgreso);
        PlayerPrefs.Save();
    }
}