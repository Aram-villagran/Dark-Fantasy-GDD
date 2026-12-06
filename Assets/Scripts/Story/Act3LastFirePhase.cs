namespace DarkFantasyGD.Story
{
    /// <summary>Fase del último fuego del Acto III (Act3_LastFire).</summary>
    public enum Act3LastFirePhase
    {
        /// <summary>March libre, sin decisión tomada.</summary>
        Free,

        /// <summary>March se lo cuenta a Kip (control bloqueado, líneas en pantalla).</summary>
        Telling,

        /// <summary>Kip reacciona a lo que ha oído.</summary>
        Reacting,

        /// <summary>Decisión tomada (contó o calló); March libre hacia la salida.</summary>
        Decided
    }
}
