using System;
using System.Collections;
using System.Collections.Generic;
using DarkFantasyGD.Camp;
using DarkFantasyGD.Combat;
using DarkFantasyGD.Companion;
using DarkFantasyGD.Core;
using DarkFantasyGD.Morality;
using DarkFantasyGD.Player;
using DarkFantasyGD.Raid;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.EditorTools
{
    /// <summary>
    /// Prueba en Play Mode del campamento y del bucle incursión-campamento (apertura, hoguera por nivel, Kip,
    /// muerte con rescate y salidas). Misma infraestructura que <see cref="MoralityPlaymodeChecks"/>.
    /// </summary>
    public static class CampPlaymodeChecks
    {
        private const string ArmedKey = "DarkFantasyGD.CampPlay.Armed";
        private const string ExitCodeKey = "DarkFantasyGD.CampPlay.ExitCode";
        private const string PendingEnterKey = "DarkFantasyGD.CampPlay.PendingEnter";
        private const double TimeoutSeconds = 240.0;
        private const double SettleSeconds = 10.0;
        private const string RaidSceneName = "TestLighting";
        private const string CampSceneName = "Camp";

        private static readonly Stack<IEnumerator> RoutineStack = new Stack<IEnumerator>();
        private static double _enterDeadline;
        private static double _deadline;
        private static int _failures;
        private static int _errors;
        private static bool _running;
        private static bool _ok;

        private static RunSession _session;
        private static CampLoopData _loopData;
        private static CampfireMoodData _moodData;
        private static PlayerController _march;
        private static PlayerMorality _morality;
        private static KipCompanion _kip;
        private static Campfire _campfire;
        private static CampArrival _arrival;
        private static TrainingAttacker _attacker;
        private static RaidDeathLoop _deathLoop;
        private static readonly List<ScrapPickup> Pickups = new List<ScrapPickup>();
        private static readonly List<MercyDecision> Reactions = new List<MercyDecision>();
        private static int _downedRecovered;
        private static int _rescueStarted;

        public static void Begin()
        {
            SessionState.SetBool(ArmedKey, true);
            SessionState.SetInt(ExitCodeKey, -1);
            SessionState.SetBool(PendingEnterKey, true);
            EditorSceneManager.OpenScene(DevSetup.CampScenePath, OpenSceneMode.Single);
            Resume();
        }

        [InitializeOnLoadMethod]
        private static void Resume()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.update -= WaitThenEnterPlaymode;

            if (SessionState.GetBool(ArmedKey, false) || SessionState.GetInt(ExitCodeKey, -1) >= 0)
            {
                EditorApplication.playModeStateChanged += OnPlayModeChanged;
            }

            if (SessionState.GetBool(PendingEnterKey, false))
            {
                _enterDeadline = EditorApplication.timeSinceStartup + SettleSeconds;
                EditorApplication.update += WaitThenEnterPlaymode;
            }
        }

        private static void WaitThenEnterPlaymode()
        {
            if (EditorApplication.timeSinceStartup < _enterDeadline
                || EditorApplication.isCompiling
                || EditorApplication.isUpdating)
            {
                return;
            }

            EditorApplication.update -= WaitThenEnterPlaymode;
            SessionState.SetBool(PendingEnterKey, false);
            PlayModeStartScene.EnterPlaymodeInOpenScene();
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(ArmedKey, false))
            {
                SessionState.SetBool(ArmedKey, false);
                StartDriver();
            }
            else if (change == PlayModeStateChange.EnteredEditMode)
            {
                int code = SessionState.GetInt(ExitCodeKey, -1);
                if (code >= 0)
                {
                    SessionState.SetInt(ExitCodeKey, -1);
                    EditorApplication.playModeStateChanged -= OnPlayModeChanged;
                    if (Application.isBatchMode)
                    {
                        EditorApplication.Exit(code);
                    }
                }
            }
        }

        private static void StartDriver()
        {
            _failures = 0;
            _errors = 0;
            _running = true;
            _march = null;
            _kip = null;
            _attacker = null;
            _deadline = EditorApplication.timeSinceStartup + TimeoutSeconds;
            Application.logMessageReceived += OnLog;
            RoutineStack.Clear();
            RoutineStack.Push(Sequence());
            EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            if (!_running)
            {
                return;
            }

            if (EditorApplication.timeSinceStartup > _deadline)
            {
                Check("timeout global", false);
                Finish();
                return;
            }

            try
            {
                while (RoutineStack.Count > 0)
                {
                    IEnumerator top = RoutineStack.Peek();
                    if (!top.MoveNext())
                    {
                        RoutineStack.Pop();
                        continue;
                    }

                    if (top.Current is IEnumerator inner)
                    {
                        RoutineStack.Push(inner);
                        continue;
                    }

                    return;
                }

                Finish();
            }
            catch (Exception exception)
            {
                Check("excepción en la prueba: " + exception.Message, false);
                Finish();
            }
        }

        private static void Finish()
        {
            _running = false;
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;

            Check("0 errores en consola", _errors == 0);
            Debug.Log($"[CampChecks] Fallos (camp playmode): {_failures}");
            SessionState.SetInt(ExitCodeKey, _failures > 0 ? 1 : 0);
            EditorApplication.isPlaying = false;
        }

        private static void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                _errors++;
            }
        }

        private static void Check(string name, bool passed)
        {
            if (!passed) _failures++;
            Debug.Log($"[CampChecks] {(passed ? "PASS" : "FAIL")} {name}");
        }

        // ------------------------------------------------------------------ Utilidades de secuencia

        private static IEnumerator Wait(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end)
            {
                yield return null;
            }
        }

        /// <summary>Espera en tiempo sin escalar (el Veredicto ralentiza Time.time).</summary>
        private static IEnumerator WaitUnscaled(float seconds)
        {
            float end = Time.unscaledTime + seconds;
            while (Time.unscaledTime < end)
            {
                yield return null;
            }
        }

        /// <summary>Espera hasta que se cumpla la condición o venza el tiempo; deja el resultado en _ok.</summary>
        private static IEnumerator WaitFor(Func<bool> condition, float timeout)
        {
            float end = Time.time + timeout;
            while (!condition() && Time.time < end)
            {
                yield return null;
            }

            _ok = condition();
        }

        private static IEnumerator LoadScene(string sceneName)
        {
            SceneManager.LoadScene(sceneName);
            yield return null;
            while (SceneManager.GetActiveScene().name != sceneName)
            {
                yield return null;
            }

            yield return null;
            yield return null;
            yield return null;
        }

        private static T Find<T>() where T : Component
        {
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                T found = root.GetComponentInChildren<T>(true);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private static T FindNamed<T>(string name) where T : Component
        {
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.name == name)
                {
                    return root.GetComponentInChildren<T>(true);
                }
            }

            return null;
        }

        private static Transform FindPoint(string refugeChild)
        {
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.name == DevSetup.CampRefugeName)
                {
                    return root.transform.Find(refugeChild);
                }
            }

            return null;
        }

        private static void FindCampRefs()
        {
            _march = Find<PlayerController>();
            _morality = Find<PlayerMorality>();
            _kip = Find<KipCompanion>();
            _campfire = Find<Campfire>();
            _arrival = Find<CampArrival>();
        }

        private static void FindRaidRefs()
        {
            _march = Find<PlayerController>();
            _morality = Find<PlayerMorality>();
            _kip = Find<KipCompanion>();
            _attacker = Find<TrainingAttacker>();
            _deathLoop = Find<RaidDeathLoop>();
            Pickups.Clear();
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                Pickups.AddRange(root.GetComponentsInChildren<ScrapPickup>(true));
            }

            // El reinicio clásico de TestLighting no debe interferir con estos casos.
            TestSceneRestarter restarter = Find<TestSceneRestarter>();
            if (restarter != null)
            {
                restarter.enabled = false;
            }
        }

        private static void Teleport(Rigidbody2D body, Vector2 position)
        {
            body.position = position;
            body.linearVelocity = Vector2.zero;
            body.transform.position = position;
            Physics2D.SyncTransforms();
        }

        private static void TeleportMarch(Vector2 position)
        {
            Teleport(_march.Body, position);
        }

        private static bool PlayerFree()
        {
            return _march.CurrentState == _march.IdleState || _march.CurrentState == _march.MoveState;
        }

        private static void PlaceAttacker(Vector2 offset)
        {
            Rigidbody2D body = _attacker.GetComponent<Rigidbody2D>();
            Teleport(body, (Vector2)_march.transform.position + offset);
        }

        // ------------------------------------------------------------------ Secuencia

        private static IEnumerator Sequence()
        {
            yield return null;
            yield return null;

            _session = AssetDatabase.LoadAssetAtPath<RunSession>(DevSetup.RunSessionAssetPath);
            _loopData = AssetDatabase.LoadAssetAtPath<CampLoopData>(DevSetup.CampLoopAssetPath);
            _moodData = AssetDatabase.LoadAssetAtPath<CampfireMoodData>(DevSetup.CampfireMoodAssetPath);
            FindCampRefs();

            bool present = _session != null && _loopData != null && _moodData != null && _march != null
                && _kip != null && _campfire != null && _arrival != null && _morality != null && _morality.Meter != null;
            Check("Camp cargado: sesión, datos, March, Kip, hoguera y llegada presentes", present);
            if (!present)
            {
                yield break;
            }

            // El Acto I no forma parte de estas pruebas: se cierra para que ni la visión de Tessa ni el enrutado
            // hacia Act1_Raid interfieran con el bucle de la Tarea 2.
            // El Acto II y el III tampoco: cerrados, la salida vuelve a TestLighting.
            _session.AdvanceAct1(Act1Step.Closed);
            _session.AdvanceAct2(Act2Step.Closed);
            _session.AdvanceAct3(Act3Step.Closed);

            yield return CaseOpening();
            yield return CaseKipFollows();
            yield return CaseCampfireLevels();

            // Sesión limpia: la salida a la incursión se prueba desde una apertura nueva.
            ResetSession();
            yield return LoadScene(CampSceneName);
            FindCampRefs();
            yield return CaseExitToRaid();
            yield return CaseRaidCombatAndKip();
            yield return CaseDeathLoop();
            yield return CaseAliveExit();
        }

        /// <summary>Sesión limpia con el Acto I cerrado (ver Sequence).</summary>
        private static void ResetSession()
        {
            _session.ResetForTest();
            _session.AdvanceAct1(Act1Step.Closed);
            _session.AdvanceAct2(Act2Step.Closed);
            _session.AdvanceAct3(Act3Step.Closed);
        }

        // a) Sesión nueva: March tendido en el refugio y Kip en su sitio; se levanta tras la duración.
        private static IEnumerator CaseOpening()
        {
            Transform rest = FindPoint(DevSetup.CampRestPointName);
            Transform kipRest = FindPoint(DevSetup.CampKipRestPointName);
            Check("refugio con restPoint y kipRestPoint", rest != null && kipRest != null);

            Check("sesión nueva: se muestra la imagen de apertura", _arrival.LastArrivalWasOpening && !_arrival.ArrivedByRescue);
            Check("apertura: March tendido", _march.IsDowned);
            Check("apertura: no se reproduce la pesadilla (expresión Neutral, sin secuencia)",
                _march.CurrentExpression == MarchExpression.Neutral && !_march.DownedState.NightmareSequenceActive);
            Check("apertura: March en el restPoint",
                Vector2.Distance(_march.transform.position, rest.position) < 0.2f);
            Check("apertura: Kip en el kipRestPoint",
                Vector2.Distance(_kip.transform.position, kipRest.position) < 0.5f);

            SpriteRenderer marchSprite = _march.GetComponent<SpriteRenderer>();
            Check("apertura: visual girado 90 grados",
                Mathf.Abs(Mathf.DeltaAngle(marchSprite.transform.localEulerAngles.z, 90f)) < 1f);
            Check("tendido: sin velocidad", _march.Body.linearVelocity.sqrMagnitude < 0.0001f);
            Check("tendido: ataque, parry, Resplandor, remate y perdón bloqueados",
                !_march.TryStartAttack() && !_march.TryStartParry() && !_march.TryUseRadiance(1f)
                && !_march.TryExecute() && !_march.TrySpare());
            Check("tendido: los golpes se ignoran",
                _march.ReceiveHit(new HitInfo(_march.transform, 5f, Vector2.right)) == HitResult.Ignored
                && _march.IsDowned);

            _downedRecovered = 0;
            _march.RecoveredFromDowned += () => _downedRecovered++;
            float start = Time.time;
            yield return WaitFor(() => !_march.IsDowned, _loopData.WakeUpDuration + 3f);
            float elapsed = Time.time - start;
            Check("March se levanta al vencer la duración", _ok && elapsed <= _loopData.WakeUpDuration + 0.5f);
            Check("RecoveredFromDowned se emite una vez", _downedRecovered == 1);
            Check("al levantarse el visual se restaura",
                Mathf.Abs(Mathf.DeltaAngle(marchSprite.transform.localEulerAngles.z, 0f)) < 1f);
            Check("al levantarse vuelve a locomoción", PlayerFree());
        }

        // b) Kip sigue a March a FollowDistance con tolerancia y no ataca.
        private static IEnumerator CaseKipFollows()
        {
            KipData data = AssetDatabase.LoadAssetAtPath<KipData>(DevSetup.KipAssetPath);
            Check("KipData cargado", data != null);
            if (data == null)
            {
                yield break;
            }

            Vector2 startPos = _march.transform.position;
            float end = Time.time + 1.5f;
            while (Time.time < end)
            {
                _march.Body.linearVelocity = Vector2.right * 4f;
                yield return null;
            }

            yield return Wait(3.5f);
            float moved = Vector2.Distance(startPos, _march.transform.position);
            float distance = Vector2.Distance(_kip.transform.position, _march.transform.position);
            Check("March se desplazó", moved > 2f);
            Check($"Kip sigue a March a FollowDistance con tolerancia (dist={distance:F2}, moved={moved:F2}, estado={_kip.State})",
                distance >= data.FollowDistance - data.FollowTolerance
                && distance <= data.FollowDistance + data.FollowTolerance + 0.15f);
            Check("Kip en estado Follow", _kip.State == KipState.Follow);
            Check("Kip no ataca ni daña: March con vida completa",
                Mathf.Approximately(_march.Health.Current, _march.Health.Max));
            Check("Kip no es dañable", _kip.GetComponentsInChildren<IDamageable>(true).Length == 0);
        }

        // c) La hoguera refleja el nivel moral al cargar Camp con cada valor, y en vivo.
        private static IEnumerator CaseCampfireLevels()
        {
            int[] values = { -80, -40, 0, 40, 80 };
            MoralLevel[] levels =
            {
                MoralLevel.WhiteLight, MoralLevel.RustedIron, MoralLevel.WarmAsh, MoralLevel.SereneEmber, MoralLevel.DawnVigil
            };

            ResetSession();
            yield return LoadScene(CampSceneName);
            FindCampRefs();

            for (int i = 0; i < values.Length; i++)
            {
                _morality.SetValueForDebug(values[i]);
                yield return LoadScene(CampSceneName);
                FindCampRefs();

                CampfireMood expected = _moodData.Get(levels[i]);
                string label = $"nivel {(int)levels[i]}";
                Check($"{label}: la moral persiste al recargar Camp", _morality.Value == values[i] && _morality.Level == levels[i]);
                Check($"{label}: la hoguera lee el nivel", _campfire.CurrentLevel == levels[i]);
                Check($"{label}: escala de llama", Mathf.Abs(_campfire.CurrentFlameScale - expected.flameScale) < 0.001f);
                Check($"{label}: intensidad de luz", Mathf.Abs(_campfire.CurrentLightIntensity - expected.lightIntensity) < 0.001f);
                Check($"{label}: chispas pálidas {(levels[i] == MoralLevel.WhiteLight ? "activas" : "apagadas")}",
                    _campfire.PaleSparksActive == (levels[i] == MoralLevel.WhiteLight));

                if (levels[i] == MoralLevel.WhiteLight)
                {
                    yield return WaitFor(() => _campfire.ActiveSparkCount > 0, expected.paleSparkInterval + 2f);
                    Check("nivel 1: aparece alguna chispa pálida puntual", _ok);
                }
                else if (levels[i] == MoralLevel.DawnVigil)
                {
                    yield return Wait(1f);
                    Check("nivel 5: sin chispas", _campfire.ActiveSparkCount == 0);
                }
            }

            // Cambio en vivo 5 -> 1 con transición.
            _morality.SetValueForDebug(-80);
            yield return Wait(_moodData.TransitionDuration + 0.5f);
            CampfireMood low = _moodData.Get(MoralLevel.WhiteLight);
            Check("transición en vivo hasta el nivel 1",
                _campfire.CurrentLevel == MoralLevel.WhiteLight
                && Mathf.Abs(_campfire.CurrentFlameScale - low.flameScale) < 0.001f
                && _campfire.PaleSparksActive);
        }

        // d) Salida del campamento a la incursión: carga TestLighting y llama a BeginRaid.
        private static IEnumerator CaseExitToRaid()
        {
            yield return WaitFor(() => !_march.IsDowned, 6f);
            Check("antes de salir: sin incursión activa", !_session.RaidActive);

            SceneExit exit = FindNamed<SceneExit>(DevSetup.CampRaidExitName);
            Check("Camp_RaidExit presente", exit != null);
            if (exit == null)
            {
                yield break;
            }

            TeleportMarch(exit.transform.position);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == RaidSceneName, 8f);
            Check("Camp_RaidExit carga la incursión", _ok);
            yield return Wait(0.3f);
            FindRaidRefs();
            Check("la incursión empieza con BeginRaid", _session.RaidActive && _session.RaidScrap == 0);
        }

        // e) Kip en la incursión: se esconde, reacciona a rematar y perdonar, y recoge chatarra.
        private static IEnumerator CaseRaidCombatAndKip()
        {
            bool present = _march != null && _kip != null && _attacker != null && _deathLoop != null
                && Pickups.Count >= 3 && _march.MercyData != null && _morality != null;
            Check("TestLighting: March, Kip, enemigo, bucle de muerte, chatarra y piedad presentes", present);
            if (!present)
            {
                yield break;
            }

            _attacker.AutoAttack = false;
            Reactions.Clear();
            _kip.Reacted += (decision, weight) => Reactions.Add(decision);
            _morality.SetValueForDebug(0);
            _morality.BeginRaid();

            // Lejos de las pickups, para que Kip termine en Follow y no en Scavenge.
            TeleportMarch(new Vector2(-3f, 3f));
            _kip.PlaceAt(new Vector2(-2f, 2f));
            yield return Wait(2.2f);
            Check($"sin combate, Kip está en Follow (estado={_kip.State})", _kip.State == KipState.Follow);

            // Execute.
            yield return PrepareFight();
            yield return Stun();
            yield return WaitFor(() => _kip.State == KipState.Hide, 3f);
            Check("enemigo enganchado: Kip se esconde", _ok && _kip.IsHidden);

            bool executed = _march.TryExecute();
            Check("TryExecute", executed);
            Check("Kip presencia el remate (evento) y agacha la cabeza",
                Reactions.Count == 1 && Reactions[0] == MercyDecision.Execute && _kip.IsHeadBowed && !_kip.IsStoneRaised);
            yield return WaitUnscaled(0.8f);
            Check("tras el remate la piedra baja y la cabeza sigue gacha",
                _kip.StoneProgress < 0.01f && _kip.IsHeadBowed && _kip.BowAmount > 0.5f);
            yield return WaitFor(() => !_kip.IsHeadBowed && _kip.BowAmount <= 0.01f, 8f);
            Check("pasados unos segundos Kip vuelve a erguirse", _ok);
            yield return WaitFor(() => _kip.State == KipState.Follow, 8f);
            Check("terminado el combate, Kip vuelve a Follow", _ok);

            // Spare.
            _attacker.ResetForTest();
            yield return PrepareFight();
            yield return Stun();
            yield return WaitFor(() => _kip.State == KipState.Hide, 3f);
            Check("segundo combate: Kip se esconde de nuevo", _ok);
            bool spared = _march.TrySpare();
            Check("TrySpare", spared);
            Check("Kip presencia el perdón (evento), baja la piedra y no agacha la cabeza",
                Reactions.Count == 2 && Reactions[1] == MercyDecision.Spare && !_kip.IsStoneRaised && !_kip.IsHeadBowed);
            yield return WaitUnscaled(0.8f);
            Check("tras perdonar la piedra vuelve a reposo", _kip.StoneProgress < 0.01f && _kip.BowAmount <= 0.01f);
            yield return WaitFor(() => _kip.State == KipState.Follow, 8f);
            Check("tras perdonar, Kip vuelve a Follow", _ok);

            // Chatarra.
            _session.BeginRaid();
            int before = _session.RaidScrap;
            TeleportMarch(new Vector2(2f, -1f));
            yield return WaitFor(() => _session.RaidScrap > before, 10f);
            Check($"Kip recoge chatarra y RaidScrap sube (estado={_kip.State}, kip={(Vector2)_kip.transform.position}, march={(Vector2)_march.transform.position}, scrap={_session.RaidScrap}, atacante={_attacker.CurrentPhase})", _ok && _session.RaidScrap > before);
            int collected = 0;
            foreach (ScrapPickup pickup in Pickups)
            {
                if (!pickup.IsAvailable) collected++;
            }

            Check("alguna pickup queda recogida", collected >= 1);
        }

        private static IEnumerator PrepareFight()
        {
            yield return WaitFor(() => PlayerFree() && !_march.Health.IsInvulnerable, 4f);
            PlaceAttacker(Vector2.left * 1.4f);
            _march.SetFacingDirection(Vector2.left);
        }

        /// <summary>Parry perfecto: deja al enemigo aturdido (enganchado y vulnerable).</summary>
        private static IEnumerator Stun()
        {
            yield return WaitFor(PlayerFree, 3f);
            PlaceAttacker(Vector2.left * 1.4f);
            _march.SetFacingDirection(Vector2.left);
            bool parry = _march.TryStartParry();
            if (!parry)
            {
                yield return Wait(0.6f);
                parry = _march.TryStartParry();
            }

            _attacker.StrikeNow();
            Check("parry perfecto aturde al enemigo", parry && _attacker.IsVulnerable && _attacker.IsEngaged);

            // Abre el Veredicto: se espera su bloqueo de entrada (tiempo sin escalar) para poder decidir.
            Check("el parry perfecto abre el Veredicto", _march.IsInVerdict);
            yield return WaitUnscaled(_march.MercyData.VerdictInputLock + 0.05f);
            Check("Kip alza la piedra durante el Veredicto", _kip.IsStoneRaised && _kip.StoneProgress > 0f && !_kip.IsHeadBowed);
        }

        // f) Muerte: Kip arrastra, fundido, vuelta al campamento con pérdida de chatarra.
        private static IEnumerator CaseDeathLoop()
        {
            if (_deathLoop == null || _march == null)
            {
                yield break;
            }

            yield return WaitFor(PlayerFree, 3f);
            _morality.SetValueForDebug(40);
            _session.BeginRaid();
            _session.AddRaidScrap(7);
            int stashBefore = _session.CampStash;
            int expectedLoss = Mathf.CeilToInt(7 * _loopData.DeathLossFraction);
            _rescueStarted = 0;
            _deathLoop.RescueStarted += () => _rescueStarted++;

            _march.Health.Kill();
            Check("March muere", _march.IsDead);
            yield return WaitFor(() => _rescueStarted > 0, _loopData.DeathDelay + 4f);
            Check("RescueStarted tras deathDelay", _ok && _deathLoop.IsRunning);
            Check("Kip en estado Rescue", _kip.State == KipState.Rescue);
            yield return WaitFor(() => _kip.IsDraggingMarch, 10f);
            Check($"Kip arrastra a March (ok={_ok}, carried={_march.IsCarried}, estado={_kip.State}, kip={(Vector2)_kip.transform.position}, march={(Vector2)_march.transform.position}, escena={SceneManager.GetActiveScene().name})", _ok && _march.IsCarried);

            yield return WaitFor(() => SceneManager.GetActiveScene().name == CampSceneName,
                _loopData.DragDuration + _loopData.FadeDuration + 8f);
            Check("tras el fundido la escena activa es Camp", _ok);
            yield return Wait(0.3f);
            FindCampRefs();

            Transform rest = FindPoint(DevSetup.CampRestPointName);
            Transform kipRest = FindPoint(DevSetup.CampKipRestPointName);
            Check("llegada por rescate", _arrival.ArrivedByRescue && !_arrival.LastArrivalWasOpening);
            Check("March tendido en el restPoint",
                _march.IsDowned && Vector2.Distance(_march.transform.position, rest.position) < 0.3f);
            Check("Kip cerca de March", Vector2.Distance(_kip.transform.position, kipRest.position) < 0.8f);
            Check("la moral se conserva", _morality.Value == 40);
            Check("pérdida de chatarra correcta (7 con la fracción de datos)",
                _session.LastDeathLoss == expectedLoss && expectedLoss > 0);
            Check("el resto se guarda en el campamento", _session.CampStash == stashBefore + 7 - expectedLoss);
            Check("el rescate queda consumido y la incursión cerrada",
                !_session.PendingRescue && !_session.RaidActive && _session.RaidScrap == 0);
            Check("la pérdida por defecto es 4 de 7 (fracción 0.5)",
                !Mathf.Approximately(_loopData.DeathLossFraction, 0.5f) || expectedLoss == 4);

            yield return CaseNightmareWake();
        }

        // f2) Despertar asustado tras el rescate: sobresalto, respiración, entrada bloqueada y expresiones.
        private static IEnumerator CaseNightmareWake()
        {
            PlayerDownedState downed = _march.DownedState;
            float total = _loopData.NightmareSequenceDuration;
            Check("rescate: despierta asustado (tendido, expresión Frightened, secuencia activa)",
                _march.IsDowned && _march.CurrentExpression == MarchExpression.Frightened && downed.NightmareSequenceActive);
            Check("rescate: la entrada sigue bloqueada durante la secuencia", !downed.InputWakeEnabled);

            List<MarchExpression> expressions = new List<MarchExpression>();
            _march.ExpressionRequested += expressions.Add;

            // Respiración agitada: la escala del visual oscila durante la secuencia.
            Transform visual = _march.GetComponent<SpriteRenderer>().transform;
            float minScale = visual.localScale.x;
            float maxScale = minScale;
            while (downed.NightmareSequenceActive && _march.IsDowned)
            {
                minScale = Mathf.Min(minScale, visual.localScale.x);
                maxScale = Mathf.Max(maxScale, visual.localScale.x);
                yield return null;
            }

            Check($"rescate: pulsos de escala visibles ({minScale:F3}..{maxScale:F3})",
                maxScale / Mathf.Max(0.0001f, minScale) > 1f + _loopData.NightmareBreathScale * 0.5f);

            yield return WaitFor(() => downed.InputWakeEnabled || !_march.IsDowned, total + 1f);
            yield return null;
            Check("rescate: tras la secuencia se habilita la entrada y se emite Worried",
                _ok && downed.InputWakeEnabled && expressions.Contains(MarchExpression.Worried));

            yield return WaitFor(() => !_march.IsDowned, _loopData.WakeUpDuration + 3f);
            Check("rescate: se levanta tras la secuencia", _ok);
            yield return WaitFor(() => _march.CurrentExpression == MarchExpression.Neutral,
                _loopData.NightmareWorriedLinger + 1f);
            Check("rescate: la expresión vuelve a Neutral al recuperar el control", _ok);
            Check("rescate: orden de expresiones Worried -> Neutral",
                expressions.Count >= 2 && expressions[0] == MarchExpression.Worried
                && expressions[expressions.Count - 1] == MarchExpression.Neutral);
            // minScale es la escala base: se muestrea también la pausa final, donde no hay pulso.
            Check("rescate: el visual se restaura (giro y escala base)",
                Mathf.Abs(Mathf.DeltaAngle(visual.localEulerAngles.z, 0f)) < 1f
                && Mathf.Abs(visual.localScale.x - minScale) < 0.001f);
        }

        // g) Salida viva: Raid_CampReturn guarda todo y no deja a March tendido; Camp_RaidExit reinicia el botín.
        private static IEnumerator CaseAliveExit()
        {
            if (_march == null)
            {
                yield break;
            }

            yield return WaitFor(() => !_march.IsDowned, 6f);
            SceneExit toRaid = FindNamed<SceneExit>(DevSetup.CampRaidExitName);
            if (toRaid == null)
            {
                Check("Camp_RaidExit presente (segunda vez)", false);
                yield break;
            }

            TeleportMarch(toRaid.transform.position);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == RaidSceneName, 8f);
            Check("segunda salida a la incursión", _ok);
            yield return Wait(0.3f);
            FindRaidRefs();
            Check("segunda incursión: botín a 0 y activa", _session.RaidActive && _session.RaidScrap == 0);

            SceneExit back = FindNamed<SceneExit>(DevSetup.RaidCampReturnName);
            Check("Raid_CampReturn presente", back != null);
            if (back == null)
            {
                yield break;
            }

            _session.AddRaidScrap(5);
            int stashBefore = _session.CampStash;
            int moral = _morality.Value;
            TeleportMarch(back.transform.position);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == CampSceneName, 8f);
            Check("Raid_CampReturn carga Camp", _ok);
            yield return Wait(0.3f);
            FindCampRefs();
            Check("salida viva: no llega por rescate ni por apertura",
                !_arrival.ArrivedByRescue && !_arrival.LastArrivalWasOpening);
            Check("salida viva: March no está tendido", !_march.IsDowned && PlayerFree());
            Check("EndRaidAlive: todo el botín pasa al campamento",
                _session.CampStash == stashBefore + 5 && _session.RaidScrap == 0 && !_session.RaidActive);
            Check("la moral se conserva tras la salida viva", _morality.Value == moral);
        }
    }
}
