namespace DarkFantasyGD.Story
{
    /// <summary>Fases de la escena jugada como Malen (Act2_Malen).</summary>
    public enum Act2MalenPhase
    {
        /// <summary>Malen pelea contra la fauna.</summary>
        Fighting,

        /// <summary>Vencidos todos los enemigos: Malen camina hacia la palanca.</summary>
        ToGate,

        /// <summary>Control bloqueado junto a la palanca.</summary>
        Locked,

        /// <summary>La compuerta se cierra y el herido se arrastra hacia ella.</summary>
        Sealing,

        /// <summary>Línea de Malen en pantalla.</summary>
        Subtitle,

        /// <summary>Retardo final, fundido y carga del campamento.</summary>
        Closing
    }
}
