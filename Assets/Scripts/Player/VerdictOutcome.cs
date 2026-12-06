namespace DarkFantasyGD.Player
{
    /// <summary>Cómo terminó un Veredicto (la ventana de rematar o perdonar tras un parry perfecto).</summary>
    public enum VerdictOutcome
    {
        /// <summary>March remató al enemigo (Q).</summary>
        Executed,

        /// <summary>March perdonó al enemigo (R).</summary>
        Spared,

        /// <summary>Se agotó la ventana sin elegir: el enemigo se recupera y no hay decisión.</summary>
        Lapsed,

        /// <summary>La ventana se cerró sin decisión: March fue golpeado, cayó, o el objetivo murió o desapareció.</summary>
        Interrupted
    }
}
