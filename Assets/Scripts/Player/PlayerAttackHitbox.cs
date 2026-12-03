using System.Collections.Generic;
using DarkFantasyGD.Combat;
using UnityEngine;

namespace DarkFantasyGD.Player
{
    /// <summary>
    /// Detección del golpe del jugador. Helper estático y reutilizable (no usa estado propio salvo buffers).
    /// </summary>
    public static class PlayerAttackHitbox
    {
        private static readonly List<Collider2D> ColliderBuffer = new List<Collider2D>(16);
        private static readonly List<IDamageable> TargetBuffer = new List<IDamageable>(8);
        private static readonly List<Vector2> PointBuffer = new List<Vector2>(8);

        public static Vector2 GetCenter(Vector2 origin, Vector2 facing, float offset)
        {
            Vector2 direction = facing.sqrMagnitude > 0.0001f ? facing.normalized : Vector2.down;
            return origin + direction * offset;
        }

        /// <summary>
        /// Busca objetivos únicos en la hitbox sin golpearlos. Ignora colliders del propio origen.
        /// </summary>
        public static int Query(
            Vector2 origin,
            Vector2 facing,
            PlayerAttackData data,
            Transform source,
            List<IDamageable> results)
        {
            results.Clear();
            PointBuffer.Clear();
            Collect(GetCenter(origin, facing, data.HitboxOffset), data, source, results, PointBuffer);
            return results.Count;
        }

        /// <summary>
        /// Aplica el golpe a cada objetivo único de la hitbox. Devuelve cuántos golpes conectaron.
        /// </summary>
        public static int Apply(
            Vector2 origin,
            Vector2 facing,
            PlayerAttackData data,
            Transform source,
            float damageMultiplier = 1f)
        {
            TargetBuffer.Clear();
            PointBuffer.Clear();

            Vector2 center = GetCenter(origin, facing, data.HitboxOffset);
            Collect(center, data, source, TargetBuffer, PointBuffer);

            Vector2 fallback = facing.sqrMagnitude > 0.0001f ? facing.normalized : Vector2.down;
            int connected = 0;

            for (int i = 0; i < TargetBuffer.Count; i++)
            {
                Vector2 toTarget = PointBuffer[i] - origin;
                Vector2 direction = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : fallback;
                HitInfo hit = new HitInfo(source, data.Damage * damageMultiplier, direction);

                if (TargetBuffer[i].ReceiveHit(in hit) == HitResult.Hit)
                {
                    connected++;
                }
            }

            return connected;
        }

        private static void Collect(
            Vector2 center,
            PlayerAttackData data,
            Transform source,
            List<IDamageable> targets,
            List<Vector2> points)
        {
            ContactFilter2D filter = new ContactFilter2D();
            filter.useTriggers = true;
            filter.SetLayerMask(data.HitMask);

            Physics2D.OverlapBox(center, data.HitboxSize, 0f, filter, ColliderBuffer);

            for (int i = 0; i < ColliderBuffer.Count; i++)
            {
                Collider2D collider = ColliderBuffer[i];

                if (source != null && collider.transform.IsChildOf(source))
                {
                    continue;
                }

                IDamageable damageable = collider.GetComponentInParent<IDamageable>();
                if (damageable == null || targets.Contains(damageable))
                {
                    continue;
                }

                targets.Add(damageable);
                points.Add(collider.bounds.center);
            }
        }
    }
}
