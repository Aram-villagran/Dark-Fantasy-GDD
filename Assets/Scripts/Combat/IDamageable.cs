namespace DarkFantasyGD.Combat
{
    /// <summary>
    /// Contrato de cualquier objetivo que pueda recibir un golpe.
    /// </summary>
    public interface IDamageable
    {
        HitResult ReceiveHit(in HitInfo hit);
    }
}
