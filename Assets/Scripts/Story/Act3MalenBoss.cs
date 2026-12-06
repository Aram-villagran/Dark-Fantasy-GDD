using System;
using DarkFantasyGD.Combat;
using UnityEngine;

namespace DarkFantasyGD.Story
{
    /// <summary>
    /// Jefe del Acto III: Malen pelea con el mismo estilo que March en el flashback del Acto I (combos, dash, bloqueos).
    /// Se coloca junto al TrainingAttacker de Malen (datos Weighty) y lo controla solo con los hooks aditivos del atacante.
    /// En la fase final (vida bajo una fracción) su ataque es lento y, si March lo desvía con un parry, queda aturdido y
    /// vulnerable: se abre el Veredicto (cámara lenta del jugador) y March decide. La vida nunca llega a 0 por daño.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Act3MalenBoss : MonoBehaviour
    {
        [SerializeField] private Act3Data data;
        [SerializeField] private TrainingAttacker attacker;
        [SerializeField] private Transform target;
        [Tooltip("Opcional: sprite al que se aplica el tinte de la fase final.")]
        [SerializeField] private SpriteRenderer visual;

        private float _chainAt = -1f;
        private int _comboCount;
        private float _nextDashTime;
        private float _dashEnd = -1f;
        private Vector2 _dashDirection;
        private float _guardEnd = -1f;
        private int _deathFrame = -1;

        public Act3MalenBossPhase Phase { get; private set; } = Act3MalenBossPhase.Inactive;

        public bool IsFinalPhase => Phase == Act3MalenBossPhase.Final;

        /// <summary>Si es false, Malen nunca bloquea (los checks quitan el azar).</summary>
        public bool GuardEnabled { get; set; } = true;

        /// <summary>Si es false, Malen nunca embiste.</summary>
        public bool DashEnabled { get; set; } = true;

        /// <summary>Si es false, Malen no encadena golpes.</summary>
        public bool ComboEnabled { get; set; } = true;

        public TrainingAttacker Attacker => attacker;

        public bool IsDashing => attacker != null && attacker.MovementOverride.HasValue;

        public bool IsGuarding => attacker != null && attacker.Guarding;

        /// <summary>Embestidas iniciadas (para checks).</summary>
        public int DashCount { get; private set; }

        /// <summary>Bloqueos iniciados (para checks).</summary>
        public int GuardCount { get; private set; }

        /// <summary>Golpes encadenados lanzados en combo (para checks).</summary>
        public int ChainedStrikes { get; private set; }

        /// <summary>Se emite al entrar en la fase final.</summary>
        public event Action FinalPhaseStarted;

        /// <summary>Se emite cuando un parry perfecto deja a Malen vulnerable en la fase final (rematar o perdonar).</summary>
        public event Action FinalParryOpened;

        /// <summary>Se emite al cambiar de fase.</summary>
        public event Action<Act3MalenBossPhase> PhaseChanged;

        private void Awake()
        {
            if (data == null || attacker == null || target == null)
            {
                Debug.LogError("[Act3MalenBoss] Faltan referencias (data, attacker, target).", this);
                enabled = false;
                return;
            }

            ApplyInactive();
        }

        private void OnEnable()
        {
            attacker.StrikeResolved += HandleStrikeResolved;
            attacker.HitIncoming += HandleHitIncoming;
            attacker.VulnerabilityStarted += HandleVulnerabilityStarted;
            attacker.MercyResolved += HandleMercyResolved;
            if (attacker.Health != null)
            {
                attacker.Health.Died += HandleDied;
            }
        }

        private void OnDisable()
        {
            if (attacker == null)
            {
                return;
            }

            attacker.StrikeResolved -= HandleStrikeResolved;
            attacker.HitIncoming -= HandleHitIncoming;
            attacker.VulnerabilityStarted -= HandleVulnerabilityStarted;
            attacker.MercyResolved -= HandleMercyResolved;
            if (attacker.Health != null)
            {
                attacker.Health.Died -= HandleDied;
            }
        }

        /// <summary>Deja a Malen sin atacar y sin poder ser rematado (estado inicial). Lo usa el director al preparar la escena.</summary>
        public void ApplyInactive()
        {
            if (attacker == null)
            {
                return;
            }

            attacker.AutoAttack = false;
            attacker.MercyLocked = true;
            attacker.Guarding = false;
            attacker.MovementOverride = null;
            attacker.TelegraphMultiplier = 1f;
        }

        /// <summary>Empieza el duelo (fase Fighting). No hace nada si ya está activo o resuelto.</summary>
        public void Activate()
        {
            if (Phase != Act3MalenBossPhase.Inactive || attacker == null)
            {
                return;
            }

            attacker.ProtectFromUnresolvedDeath = true;
            attacker.MercyLocked = true;
            attacker.AutoAttack = true;
            SetPhase(Act3MalenBossPhase.Fighting);
        }

        private void Update()
        {
            if (Phase == Act3MalenBossPhase.Inactive || Phase == Act3MalenBossPhase.Resolved)
            {
                return;
            }

            // Red de seguridad: muerto sin decisión, se reincorpora suplicando (se espera un fotograma: Died precede a MercyResolved).
            if (_deathFrame >= 0 && Time.frameCount > _deathFrame)
            {
                _deathFrame = -1;
                if (attacker.IsDead)
                {
                    attacker.ReviveAfterUnresolvedDeath();
                    if (Phase == Act3MalenBossPhase.Fighting)
                    {
                        EnterFinal();
                    }
                }
            }

            if (Phase == Act3MalenBossPhase.Fighting)
            {
                UpdateFighting();
            }
            else if (Phase == Act3MalenBossPhase.Final)
            {
                UpdateFinal();
            }
        }

        private void UpdateFighting()
        {
            Health health = attacker.Health;
            if (health != null && !attacker.IsDead && health.Current <= health.Max * data.MalenFinalPhaseFraction)
            {
                EnterFinal();
                return;
            }

            if (attacker.Guarding && Time.time >= _guardEnd)
            {
                attacker.Guarding = false;
            }

            if (_chainAt >= 0f && Time.time >= _chainAt)
            {
                _chainAt = -1f;
                if (ComboEnabled && attacker.TryBeginTelegraphNow())
                {
                    ChainedStrikes++;
                }
                else
                {
                    _comboCount = 0;
                }
            }

            UpdateDash();
        }

        private void UpdateDash()
        {
            TrainingAttacker.Phase phase = attacker.CurrentPhase;

            if (attacker.MovementOverride.HasValue)
            {
                bool interrupted = phase == TrainingAttacker.Phase.Telegraph
                                   || phase == TrainingAttacker.Phase.Stunned
                                   || phase == TrainingAttacker.Phase.Dead
                                   || phase == TrainingAttacker.Phase.Spared;
                float distance = Vector2.Distance(target.position, attacker.Position);
                if (interrupted || Time.time >= _dashEnd || distance <= attacker.Data.AttackRange)
                {
                    attacker.MovementOverride = null;
                }

                return;
            }

            if (!DashEnabled || Time.time < _nextDashTime)
            {
                return;
            }

            if (phase != TrainingAttacker.Phase.Approach && phase != TrainingAttacker.Phase.Recover)
            {
                return;
            }

            Vector2 toTarget = (Vector2)target.position - attacker.Position;
            if (toTarget.magnitude <= data.MalenDashTriggerDistance)
            {
                return;
            }

            _dashDirection = toTarget.normalized;
            _dashEnd = Time.time + data.MalenDashDuration;
            _nextDashTime = Time.time + data.MalenDashCooldown;
            attacker.MovementOverride = _dashDirection * data.MalenDashSpeed;
            DashCount++;
        }

        private void UpdateFinal()
        {
            // El desbloqueo espera a que termine un aturdimiento previo (nació sin anunciar la vulnerabilidad).
            if (attacker.MercyLocked
                && attacker.CurrentPhase != TrainingAttacker.Phase.Stunned
                && attacker.CurrentPhase != TrainingAttacker.Phase.Dead)
            {
                attacker.MercyLocked = false;
            }
        }

        private void EnterFinal()
        {
            if (Phase != Act3MalenBossPhase.Fighting)
            {
                return;
            }

            // Sin combos, dash ni bloqueo.
            _chainAt = -1f;
            _comboCount = 0;
            _dashEnd = -1f;
            attacker.MovementOverride = null;
            attacker.Guarding = false;
            attacker.TelegraphMultiplier = data.MalenFinalTelegraphMultiplier;
            attacker.SetBaseColor(data.MalenFinalTint);
            if (visual != null)
            {
                visual.color = data.MalenFinalTint;
            }

            if (attacker.CurrentPhase != TrainingAttacker.Phase.Stunned)
            {
                attacker.MercyLocked = false;
            }

            SetPhase(Act3MalenBossPhase.Final);
            FinalPhaseStarted?.Invoke();
        }

        private void HandleStrikeResolved(HitResult result)
        {
            if (Phase != Act3MalenBossPhase.Fighting || !ComboEnabled)
            {
                return;
            }

            if (result == HitResult.Parried)
            {
                _comboCount = 0;
                _chainAt = -1f;
                return;
            }

            _comboCount++;
            if (_comboCount < data.MalenComboLength)
            {
                _chainAt = Time.time + data.MalenComboGap;
            }
            else
            {
                _comboCount = 0;
            }
        }

        private void HandleHitIncoming()
        {
            if (Phase != Act3MalenBossPhase.Fighting || !GuardEnabled || attacker.Guarding)
            {
                return;
            }

            TrainingAttacker.Phase phase = attacker.CurrentPhase;
            if (phase == TrainingAttacker.Phase.Telegraph || phase == TrainingAttacker.Phase.Stunned)
            {
                return;
            }

            if (UnityEngine.Random.value < data.MalenGuardChance)
            {
                attacker.Guarding = true;
                _guardEnd = Time.time + data.MalenGuardDuration;
                GuardCount++;
            }
        }

        private void HandleVulnerabilityStarted(TrainingAttacker who)
        {
            if (Phase == Act3MalenBossPhase.Final)
            {
                FinalParryOpened?.Invoke();
            }
        }

        private void HandleMercyResolved(MercyDecision decision)
        {
            if (Phase == Act3MalenBossPhase.Resolved)
            {
                return;
            }

            _chainAt = -1f;
            _comboCount = 0;
            attacker.MovementOverride = null;
            attacker.Guarding = false;
            attacker.AutoAttack = false;
            attacker.TelegraphMultiplier = 1f;
            SetPhase(Act3MalenBossPhase.Resolved);
        }

        private void HandleDied()
        {
            _deathFrame = Time.frameCount;
        }

        private void SetPhase(Act3MalenBossPhase phase)
        {
            Phase = phase;
            PhaseChanged?.Invoke(phase);
        }
    }
}
