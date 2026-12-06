namespace DarkFantasyGD.Combat
{
    /// <summary>
    /// Quien puede abrir un Veredicto (March). El enemigo consciente que queda vulnerable tras un parry perfecto
    /// se lo notifica a la víctima de su golpe, sin conocer al jugador.
    /// </summary>
    public interface IVerdictHost
    {
        /// <summary>Abre el Veredicto sobre el enemigo indicado. Devuelve false si no se pudo abrir.</summary>
        bool BeginVerdict(TrainingAttacker attacker);
    }
}
