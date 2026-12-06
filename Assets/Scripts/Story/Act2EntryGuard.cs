using DarkFantasyGD.Core;

namespace DarkFantasyGD.Story
{
    /// <summary>
    /// Guarda de depuración compartida por los directores del Acto II: si una escena del acto se abre directamente
    /// en el editor con el Acto I sin cerrar, lo da por cerrado para poder probar el Acto II suelto.
    /// </summary>
    public static class Act2EntryGuard
    {
        /// <summary>Cierra el Acto I si aún no lo está y Act2Data.AssumeAct1ClosedOnDirectOpen es true.</summary>
        public static void EnsureAct1Closed(RunSession session, Act2Data data)
        {
            if (session == null || data == null || !data.AssumeAct1ClosedOnDirectOpen)
            {
                return;
            }

            if (session.Act1Step != Act1Step.Closed)
            {
                // Progreso supuesto: este Play no debe escribir en el guardado real.
                session.MarkProgressAssumed();
                session.AdvanceAct1(Act1Step.Closed);
            }
        }
    }
}
