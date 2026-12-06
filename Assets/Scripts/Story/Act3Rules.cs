using DarkFantasyGD.Morality;

namespace DarkFantasyGD.Story
{
    /// <summary>Reglas puras del Acto III.</summary>
    public static class Act3Rules
    {
        /// <summary>Banda moral de un nivel 1..5 (fuera de rango se acota por los extremos).</summary>
        public static Act3MoralBand BandFor(int moralLevel)
        {
            if (moralLevel >= 4)
            {
                return Act3MoralBand.Compassionate;
            }

            return moralLevel <= 1 ? Act3MoralBand.Ruthless : Act3MoralBand.Center;
        }

        public static Act3MoralBand BandFor(MoralLevel level)
        {
            return BandFor((int)level);
        }
    }
}
