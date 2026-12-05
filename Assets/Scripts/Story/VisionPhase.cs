namespace DarkFantasyGD.Story
{
    /// <summary>Estado de la primera visión de Tessa.</summary>
    public enum VisionPhase
    {
        /// <summary>Esperando un momento tranquilo.</summary>
        Waiting,

        /// <summary>La visión se está reproduciendo (input de March bloqueado).</summary>
        Playing,

        /// <summary>Ya se reprodujo; no vuelve a aparecer.</summary>
        Done
    }
}
