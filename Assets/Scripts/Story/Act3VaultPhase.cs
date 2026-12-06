namespace DarkFantasyGD.Story
{
    /// <summary>Fases de la Bóveda Abierta.</summary>
    public enum Act3VaultPhase
    {
        /// <summary>Incursión contra los enemigos comunes.</summary>
        Raid,

        /// <summary>Los enemigos con peso han aparecido y siguen sin decidirse.</summary>
        Weighty,

        /// <summary>Todos decididos: la puerta de la arena está abierta.</summary>
        ToArena,

        /// <summary>March ha entrado en la arena; Malen habla y Kip descubre la verdad.</summary>
        Discovery,

        /// <summary>Duelo con Malen.</summary>
        Duel,

        /// <summary>March ha rematado o perdonado a Malen; transición al epílogo.</summary>
        Decided
    }
}
