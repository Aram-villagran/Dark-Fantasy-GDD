using System;
using DarkFantasyGD.Core;

namespace DarkFantasyGD.Story
{
    /// <summary>Descripción de un final del Acto III (banda moral x desenlace de Malen).</summary>
    [Serializable]
    public struct Act3Ending
    {
        public Act3MoralBand band;
        public Act3MalenOutcome outcome;

        /// <summary>Última línea de Malen tras la decisión (puede ir vacía).</summary>
        public string malenLine;

        public Act3FireState fire;

        /// <summary>True si hay brotes alrededor del campamento.</summary>
        public bool sprouts;

        /// <summary>True si hay ceniza blanca.</summary>
        public bool whiteAsh;

        /// <summary>True si Malen aparece en el epílogo.</summary>
        public bool malenInEpilogue;

        /// <summary>Placeholder de la tarjeta final (no es texto narrativo).</summary>
        public string endCardText;
    }
}
