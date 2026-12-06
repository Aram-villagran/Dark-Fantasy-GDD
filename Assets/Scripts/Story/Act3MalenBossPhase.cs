namespace DarkFantasyGD.Story
{
    /// <summary>Fases del duelo con Malen.</summary>
    public enum Act3MalenBossPhase
    {
        /// <summary>No ataca ni se puede rematar (antes del duelo).</summary>
        Inactive,

        /// <summary>Combate normal: combos, embestida y bloqueos con el estilo de March.</summary>
        Fighting,

        /// <summary>Fase final: ataque lento y legible; un parry perfecto abre rematar o perdonar.</summary>
        Final,

        /// <summary>March ya ha rematado o perdonado a Malen.</summary>
        Resolved
    }
}
