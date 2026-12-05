namespace DarkFantasyGD.Core
{
    /// <summary>
    /// Progreso del Acto II (solo en memoria, dentro de <see cref="RunSession"/>). El orden de los valores
    /// importa: el progreso nunca retrocede.
    /// </summary>
    public enum Act2Step
    {
        /// <summary>El Acto II aún no ha avanzado.</summary>
        NotStarted = 0,

        /// <summary>Decidida la incursión de la Grieta de Chatarra (rematar o perdonar al enemigo con peso).</summary>
        GrietaDecided = 1,

        /// <summary>Terminada la escena jugada como Malen (la compuerta cerrada).</summary>
        MalenSceneDone = 2,

        /// <summary>Decidida la incursión del Monasterio del Alba Pálida.</summary>
        MonasteryDecided = 3,

        /// <summary>Malen ha corregido el recuerdo de March (primer tiempo de la revelación).</summary>
        MemoryCorrected = 4,

        /// <summary>Acto II cerrado (fin de la visión nítida de Tessa).</summary>
        Closed = 5
    }
}
