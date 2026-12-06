using DarkFantasyGD.Core;

namespace DarkFantasyGD.Story
{
    /// <summary>
    /// Guarda de depuración compartida por los directores del Acto III: si una escena del acto se abre
    /// directamente en el editor con el Acto II sin cerrar, da por cerrados el Acto I y el II.
    /// </summary>
    public static class Act3EntryGuard
    {
        /// <summary>Cierra Acto I y Acto II si el Acto II no está cerrado y Act3Data.AssumeAct2ClosedOnDirectOpen es true.</summary>
        public static void EnsureAct2Closed(RunSession session, Act3Data data)
        {
            if (session == null || data == null || !data.AssumeAct2ClosedOnDirectOpen)
            {
                return;
            }

            if (session.Act2Step == Act2Step.Closed)
            {
                return;
            }

            // Progreso supuesto: este Play no debe escribir en el guardado real.
            session.MarkProgressAssumed();
            session.AdvanceAct1(Act1Step.Closed);
            session.AdvanceAct2(Act2Step.Closed);
        }
    }
}
