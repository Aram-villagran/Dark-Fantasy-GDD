namespace DarkFantasyGD.Story
{
    /// <summary>Fases de la revelación del Acto II (Act2_Revelation).</summary>
    public enum Act2RevelationPhase
    {
        /// <summary>March camina hacia Malen.</summary>
        Approach,

        /// <summary>Control de March bloqueado, pausa antes de las líneas.</summary>
        Locked,

        /// <summary>Malen corrige el recuerdo, línea a línea.</summary>
        Correction,

        /// <summary>Fundido a negro y montaje de la visión nítida.</summary>
        VisionIn,

        /// <summary>Visión jugable del jardín de Tessa.</summary>
        Vision,

        /// <summary>Control bloqueado junto a Tessa y fundido a negro.</summary>
        VisionOut,

        /// <summary>Cartel de fin de acto.</summary>
        EndCard,

        /// <summary>Acto cerrado y carga del campamento.</summary>
        Closing
    }
}
