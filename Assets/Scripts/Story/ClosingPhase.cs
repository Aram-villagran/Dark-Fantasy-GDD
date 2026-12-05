namespace DarkFantasyGD.Story
{
    /// <summary>Fases del cierre del Acto I (Act1_Closing).</summary>
    public enum ClosingPhase
    {
        /// <summary>March se acerca a la zona con control libre.</summary>
        Approach,
        /// <summary>Input bloqueado; pausa antes de que Malen actúe.</summary>
        Locked,
        /// <summary>Malen hace lo contrario de lo que eligió el jugador.</summary>
        MalenActs,
        /// <summary>Se muestra la línea de Malen.</summary>
        Subtitle,
        /// <summary>Malen se va caminando fuera de cuadro.</summary>
        MalenLeaves,
        /// <summary>Se muestra el placeholder de fin de acto.</summary>
        EndCard,
        /// <summary>Acto cerrado: fundido y carga de Camp.</summary>
        Closing
    }
}
