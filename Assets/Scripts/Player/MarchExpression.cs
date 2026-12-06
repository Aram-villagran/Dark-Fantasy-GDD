namespace DarkFantasyGD.Player
{
    /// <summary>
    /// Expresión de March. De momento no hay arte: se emite por <see cref="PlayerController.ExpressionRequested"/>
    /// para que el sprite de cada expresión se conecte ahí cuando exista.
    /// </summary>
    public enum MarchExpression
    {
        Neutral,
        Frightened,
        Worried
    }
}
