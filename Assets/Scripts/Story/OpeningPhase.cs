namespace DarkFantasyGD.Story
{
    /// <summary>Fases de la apertura jugando como Kip.</summary>
    public enum OpeningPhase
    {
        /// <summary>Kip explora y recoge chatarra (control libre).</summary>
        Exploring,

        /// <summary>Duda: Kip retrocede un poco (control bloqueado).</summary>
        DoubtRetreat,

        /// <summary>Duda: Kip se queda quieto (control bloqueado).</summary>
        DoubtPause,

        /// <summary>Duda: Kip vuelve a acercarse (control bloqueado).</summary>
        DoubtReapproach,

        /// <summary>Control libre junto a March: mantener la tecla de interacción para agarrarlo.</summary>
        Ready,

        /// <summary>Kip arrastra a March (más lento) mientras se mantiene la tecla.</summary>
        Dragging,

        /// <summary>March llegó al refugio: fundido y carga de Camp.</summary>
        Delivering
    }
}
