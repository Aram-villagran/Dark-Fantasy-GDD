namespace DarkFantasyGD.Save
{
    /// <summary>Resultado del último intento de cargar el guardado.</summary>
    public enum SaveLoadOutcome
    {
        /// <summary>Aún no se ha intentado cargar.</summary>
        NotAttempted = 0,
        /// <summary>No existe archivo de guardado.</summary>
        NoSave = 1,
        /// <summary>Guardado leído y válido.</summary>
        Loaded = 2,
        /// <summary>El archivo existía pero era inválido (se renombró a copia de seguridad).</summary>
        Corrupt = 3,
        /// <summary>El guardado está suprimido (configuración, checks, modo edición): no se lee ni se escribe.</summary>
        Suppressed = 4
    }
}
