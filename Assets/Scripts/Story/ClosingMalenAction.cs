namespace DarkFantasyGD.Story
{
    /// <summary>Lo que hace Malen ante la persona quemada en el cierre del Acto I.</summary>
    public enum ClosingMalenAction
    {
        /// <summary>Aún no ha actuado.</summary>
        None,
        /// <summary>Malen la remata (el jugador había perdonado).</summary>
        Executes,
        /// <summary>Malen la perdona (el jugador había rematado).</summary>
        Spares
    }
}
