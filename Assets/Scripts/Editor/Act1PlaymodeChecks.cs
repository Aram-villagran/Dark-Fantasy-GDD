using System;
using System.Collections;
using System.Collections.Generic;
using DarkFantasyGD.Camp;
using DarkFantasyGD.Companion;
using DarkFantasyGD.Core;
using DarkFantasyGD.Player;
using DarkFantasyGD.Raid;
using DarkFantasyGD.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace DarkFantasyGD.EditorTools
{
    /// <summary>
    /// Prueba en Play Mode del Acto I (Encargo 1): apertura jugando como Kip, llegada a Camp, primera visión de
    /// Tessa y enrutado de la salida. El teclado se simula con un dispositivo virtual del Input System.
    /// Misma infraestructura que <see cref="CampPlaymodeChecks"/>.
    /// </summary>
    public static class Act1PlaymodeChecks
    {
        private const string ArmedKey = "DarkFantasyGD.Act1Play.Armed";
        private const string ExitCodeKey = "DarkFantasyGD.Act1Play.ExitCode";
        private const string PendingEnterKey = "DarkFantasyGD.Act1Play.PendingEnter";
        private const double TimeoutSeconds = 300.0;
        private const double SettleSeconds = 10.0;
        private const string CampSceneName = "Camp";
        private const string RaidSceneName = "TestLighting";

        private static readonly Stack<IEnumerator> RoutineStack = new Stack<IEnumerator>();
        private static double _enterDeadline;
        private static double _deadline;
        private static int _failures;
        private static int _errors;
        private static bool _running;
        private static bool _ok;

        private static Keyboard _keyboard;
        private static InputSettings.EditorInputBehaviorInPlayMode _savedEditorBehavior;
        private static InputSettings.BackgroundBehavior _savedBackground;
        private static bool _settingsSaved;

        private static RunSession _session;
        private static CampLoopData _loopData;
        private static Act1Data _data;
        private static KipPlayerController _kip;
        private static OpeningMarchFigure _marchFigure;
        private static Act1OpeningDirector _director;
        private static Transform _shelter;
        private static readonly List<ScrapPickup> Pickups = new List<ScrapPickup>();

        private static PlayerController _march;
        private static KipCompanion _campKip;
        private static CampArrival _arrival;
        private static FirstVision _vision;
        private static Act1CampRouter _router;
        private static SceneExit _exit;

        private static int _doubtStarted;
        private static int _doubtEnded;
        private static int _visionStarted;
        private static int _visionEnded;
        private static float _visionStartTime;
        private static float _visionStartStill;

        public static void Begin()
        {
            SessionState.SetBool(ArmedKey, true);
            SessionState.SetInt(ExitCodeKey, -1);
            SessionState.SetBool(PendingEnterKey, true);
            EditorSceneManager.OpenScene(DevSetup.Act1OpeningScenePath, OpenSceneMode.Single);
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
                Check("excepción en la prueba: " + exception.Message + " " + exception.StackTrace, false);
                Finish();
            }
        }

        private static void Finish()
        {
            _running = false;
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            TeardownKeyboard();

            Check("0 errores en consola", _errors == 0);
            Debug.Log($"[Act1Checks] Fallos (act1 playmode): {_failures}");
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
            Debug.Log($"[Act1Checks] {(passed ? "PASS" : "FAIL")} {name}");
        }

        // ------------------------------------------------------------------ Teclado virtual

        private static void SetupKeyboard()
        {
            InputSettings settings = InputSystem.settings;
            _savedEditorBehavior = settings.editorInputBehaviorInPlayMode;
            _savedBackground = settings.backgroundBehavior;
            _settingsSaved = true;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;

            _keyboard = InputSystem.AddDevice<Keyboard>("Act1TestKeyboard");
        }

        private static void TeardownKeyboard()
        {
            if (_keyboard != null)
            {
                InputSystem.RemoveDevice(_keyboard);
                _keyboard = null;
            }

            if (_settingsSaved)
            {
                InputSettings settings = InputSystem.settings;
                settings.editorInputBehaviorInPlayMode = _savedEditorBehavior;
                settings.backgroundBehavior = _savedBackground;
                _settingsSaved = false;
            }
        }

        /// <summary>Deja exactamente estas teclas pulsadas (ninguna = soltar todo). Surte efecto en el siguiente frame.</summary>
        private static void Hold(params Key[] keys)
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(keys));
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

        private static Transform FindRoot(string name)
        {
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.name == name)
                {
                    return root.transform;
                }
            }

            return null;
        }

        private static Transform FindPoint(string refugeChild)
        {
            Transform refuge = FindRoot(DevSetup.CampRefugeName);
            return refuge != null ? refuge.Find(refugeChild) : null;
        }

        private static void FindOpeningRefs()
        {
            _kip = Find<KipPlayerController>();
            _marchFigure = Find<OpeningMarchFigure>();
            _director = Find<Act1OpeningDirector>();
            _shelter = FindRoot(DevSetup.OpeningShelterName);
            Pickups.Clear();
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                Pickups.AddRange(root.GetComponentsInChildren<ScrapPickup>(true));
            }
        }

        private static void FindCampRefs()
        {
            _march = Find<PlayerController>();
            _campKip = Find<KipCompanion>();
            _arrival = Find<CampArrival>();
            _vision = Find<FirstVision>();
            _router = Find<Act1CampRouter>();
            _exit = Find<SceneExit>();
        }

        private static void TeleportKip(Vector2 position)
        {
            _kip.PlaceAt(position);
            Physics2D.SyncTransforms();
        }

        private static void PlaceMarchFigure(Vector2 position)
        {
            _marchFigure.transform.position = new Vector3(position.x, position.y, 0f);
        }

        private static Vector2 MarchFigurePos => _marchFigure.transform.position;

        // ------------------------------------------------------------------ Secuencia

        private static IEnumerator Sequence()
        {
            yield return null;
            yield return null;

            SetupKeyboard();
            _session = AssetDatabase.LoadAssetAtPath<RunSession>(DevSetup.RunSessionAssetPath);
            _loopData = AssetDatabase.LoadAssetAtPath<CampLoopData>(DevSetup.CampLoopAssetPath);
            _data = AssetDatabase.LoadAssetAtPath<Act1Data>(DevSetup.Act1DataAssetPath);
            FindOpeningRefs();

            bool present = _session != null && _loopData != null && _data != null && _kip != null
                && _marchFigure != null && _director != null && _shelter != null && Pickups.Count >= 3 && _keyboard != null;
            Check("Act1_Opening cargado: sesión, datos, Kip, March, director, refugio, chatarra y teclado virtual", present);
            if (!present)
            {
                yield break;
            }

            _session.ResetForTest();
            Hold();
            yield return null;

            yield return CaseKipMoves();
            yield return CaseKipHasNoDash();
            yield return CaseScrap();
            yield return CaseDoubt();
            yield return CaseGrabAndDrag();
            yield return CaseDelivery();
            yield return CaseArrivalInCamp();
            yield return CaseVision();
            yield return CaseExitRouting();
            yield return CaseDirectCamp();
            yield return CaseNoVisionAfterRaid();
        }

        // a) Kip se mueve con el mismo esquema que March.
        private static IEnumerator CaseKipMoves()
        {
            Check("Kip empieza con control libre", !_kip.ControlLocked && _director.Phase == OpeningPhase.Exploring);
            Vector2 start = _kip.Position;
            Hold(Key.D);
            yield return Wait(0.5f);
            Vector2 moved = _kip.Position - start;
            float speed = _kip.Velocity.magnitude;
            Hold();
            Check($"Kip se mueve con D (dx={moved.x:F2})", moved.x > 0.8f);
            Check($"Kip alcanza la velocidad de datos (v={speed:F2})", Mathf.Abs(speed - _data.KipMoveSpeed) < 0.3f);

            yield return Wait(0.4f);
            Check("Kip se detiene al soltar", _kip.Velocity.magnitude < 0.2f);

            Vector2 before = _kip.Position;
            Hold(Key.S);
            yield return Wait(0.4f);
            Hold();
            Check("Kip se mueve con S", _kip.Position.y < before.y - 0.5f);
            yield return Wait(0.3f);
        }

        // b) Kip no tiene dash: pulsar el dash no hace nada y moviéndose no supera la velocidad normal.
        private static IEnumerator CaseKipHasNoDash()
        {
            Vector2 start = _kip.Position;
            Hold(Key.Space);
            yield return Wait(0.5f);
            float drift = (_kip.Position - start).magnitude;
            Hold();
            Check($"el dash no mueve a Kip (deriva={drift:F3})", drift < 0.05f);

            float maxSpeed = 0f;
            Hold(Key.Space, Key.D);
            float end = Time.time + 0.5f;
            while (Time.time < end)
            {
                maxSpeed = Mathf.Max(maxSpeed, _kip.Velocity.magnitude);
                yield return null;
            }

            Hold();
            Check($"con dash pulsado Kip no supera su velocidad normal (vmax={maxSpeed:F2})",
                maxSpeed <= _data.KipMoveSpeed + 0.1f);

            yield return Wait(0.4f);
            Hold(Key.LeftShift);
            Vector2 shiftStart = _kip.Position;
            yield return Wait(0.4f);
            Hold();
            Check("Shift (dash alternativo) tampoco mueve a Kip", (_kip.Position - shiftStart).magnitude < 0.05f);
            yield return Wait(0.3f);
        }

        // c) Recoger chatarra al tocarla.
        private static IEnumerator CaseScrap()
        {
            int before = _session.RaidScrap;
            for (int i = 0; i < Pickups.Count; i++)
            {
                TeleportKip(Pickups[i].Position);
                yield return Wait(0.25f);
            }

            int collected = 0;
            foreach (ScrapPickup pickup in Pickups)
            {
                if (!pickup.IsAvailable) collected++;
            }

            Check($"Kip recoge toda la chatarra al tocarla ({collected}/{Pickups.Count})", collected == Pickups.Count);
            Check($"RaidScrap sube con lo recogido (+{_session.RaidScrap - before})", _session.RaidScrap - before == Pickups.Count);
        }

        // d) Duda: retrocede, se queda quieto, se acerca; control bloqueado; no se repite.
        private static IEnumerator CaseDoubt()
        {
            _doubtStarted = 0;
            _doubtEnded = 0;
            _director.DoubtStarted += () => _doubtStarted++;
            _director.DoubtEnded += () => _doubtEnded++;

            Check("antes de acercarse no hay duda", !_director.DoubtDone && _director.Phase == OpeningPhase.Exploring);

            float startDistance = _data.DoubtTriggerDistance - 0.25f;
            Vector2 march = MarchFigurePos;
            TeleportKip(march + Vector2.left * startDistance);
            float t0 = Time.time;
            yield return null;
            yield return null;

            Check("al acercarse empieza la duda y se bloquea el control",
                _director.Phase == OpeningPhase.DoubtRetreat && _kip.ControlLocked && _doubtStarted == 1);

            // Durante la duda el input no manda: D (hacia March) no frena el retroceso.
            Hold(Key.D);
            yield return WaitFor(() => _director.Phase == OpeningPhase.DoubtPause, _data.DoubtRetreatDuration + 1f);
            float retreated = Vector2.Distance(_kip.Position, march) - startDistance;
            Check($"Kip retrocede un poco (+{retreated:F2})", _ok && retreated > 0.5f);

            Vector2 pausePos = _kip.Position;
            Hold(Key.A);
            yield return Wait(Mathf.Min(0.3f, _data.DoubtPauseDuration * 0.6f));
            Check("en la pausa Kip está quieto aunque se pulse una dirección",
                _director.Phase == OpeningPhase.DoubtPause && (_kip.Position - pausePos).magnitude < 0.05f);
            Hold();

            yield return WaitFor(() => _director.Phase == OpeningPhase.Ready, _data.DoubtReapproachDuration + _data.DoubtPauseDuration + 1f);
            float duration = Time.time - t0;
            float minDuration = _data.DoubtRetreatDuration + _data.DoubtPauseDuration;
            float maxDuration = minDuration + _data.DoubtReapproachDuration + 0.4f;
            Check($"la duda dura unos segundos según los datos ({duration:F2}s en [{minDuration:F1}, {maxDuration:F1}])",
                _ok && duration >= minDuration && duration <= maxDuration);
            Check("al acabar la duda el control vuelve y Kip está al alcance de March",
                !_kip.ControlLocked && _director.DoubtDone && _doubtEnded == 1
                && Vector2.Distance(_kip.Position, march) <= _data.GrabRange);

            // No se repite.
            TeleportKip(march + Vector2.left * (_data.DoubtTriggerDistance + 2f));
            yield return Wait(0.3f);
            TeleportKip(march + Vector2.left * (_data.DoubtTriggerDistance - 0.3f));
            yield return Wait(0.4f);
            Check("la duda no se repite", _doubtStarted == 1 && !_kip.ControlLocked && _director.Phase == OpeningPhase.Ready);
        }

        // e) Agarrar manteniendo E y arrastrar más lento; soltar.
        private static IEnumerator CaseGrabAndDrag()
        {
            float freeSpeed = _data.KipMoveSpeed;
            // Kip a la izquierda de March (el lado del que llega y hacia el que está el refugio).
            TeleportKip(MarchFigurePos + Vector2.left * 1.2f);
            yield return Wait(0.3f);
            Check("sin pulsar E no se agarra", _director.Phase == OpeningPhase.Ready && !_director.IsDragging);

            Hold(Key.E);
            yield return Wait(Mathf.Max(0.1f, _data.GrabHoldDuration * 0.4f));
            Check("agarrar requiere mantener la tecla (no es instantáneo)",
                _director.Phase == OpeningPhase.Ready && _director.GrabProgress01 > 0f && _director.GrabProgress01 < 1f);

            yield return WaitFor(() => _director.IsDragging, _data.GrabHoldDuration + 1f);
            Check("mantener E el tiempo de datos agarra a March", _ok);
            Check("Kip arrastra más lento (multiplicador de datos)",
                Mathf.Approximately(_kip.SpeedMultiplier, _data.DragSpeedMultiplier));

            // Arrastre hacia la izquierda (hacia el refugio) con E mantenida.
            Vector2 marchStart = MarchFigurePos;
            Vector2 kipStart = _kip.Position;
            Hold(Key.E, Key.A);
            float maxSpeed = 0f;
            float end = Time.time + 1.2f;
            while (Time.time < end)
            {
                maxSpeed = Mathf.Max(maxSpeed, _kip.Velocity.magnitude);
                yield return null;
            }

            Vector2 marchMoved = MarchFigurePos - marchStart;
            Vector2 kipMoved = _kip.Position - kipStart;
            float gap = Vector2.Distance(MarchFigurePos, _kip.Position);
            Check($"al arrastrar, March se mueve con Kip (dx={marchMoved.x:F2})", marchMoved.x < -1f && kipMoved.x < -1f);
            Check($"Kip va más lento arrastrando (vmax={maxSpeed:F2} <= {freeSpeed * _data.DragSpeedMultiplier + 0.15f:F2})",
                maxSpeed <= freeSpeed * _data.DragSpeedMultiplier + 0.15f && maxSpeed < freeSpeed * 0.8f);
            Check($"March queda detrás de Kip a la distancia de datos (gap={gap:F2})",
                Mathf.Abs(gap - _data.DragHoldDistance) < 0.5f);

            // Soltar E: March se queda donde está.
            Hold();
            yield return Wait(0.2f);
            Check("soltar E suelta a March", _director.Phase == OpeningPhase.Ready && !_director.IsDragging
                && Mathf.Approximately(_kip.SpeedMultiplier, 1f));
            Vector2 dropped = MarchFigurePos;
            yield return Wait(0.5f);
            Check("March suelto se queda quieto", (MarchFigurePos - dropped).magnitude < 0.05f);
        }

        // f) Llevarlo a la zona del refugio: fundido y carga de Camp.
        private static IEnumerator CaseDelivery()
        {
            int scrap = _session.RaidScrap;
            Vector2 shelter = _shelter.position;
            PlaceMarchFigure(shelter + Vector2.right * (_data.ShelterRadius + 1.4f));
            TeleportKip(MarchFigurePos + Vector2.left * 1.0f);
            yield return Wait(0.3f);
            Check("fuera de la zona del refugio no se completa", _director.Phase == OpeningPhase.Ready);

            Hold(Key.E);
            yield return WaitFor(() => _director.IsDragging, _data.GrabHoldDuration + 1f);
            Check("agarra a March junto al refugio", _ok);

            Hold(Key.E, Key.A);
            yield return WaitFor(() => _director.Phase == OpeningPhase.Delivering, 8f);
            Hold();
            Check("al llegar a la zona del refugio empieza la entrega", _ok);
            Check("la entrega bloquea a Kip y cierra la apertura en la sesión",
                _kip.ControlLocked && _session.Act1Step == Act1Step.OpeningDone && _session.PendingOpeningArrival);
            Check($"la chatarra recogida pasa al alijo ({scrap})",
                scrap > 0 && _session.CampStash == scrap && _session.RaidScrap == 0);

            yield return WaitFor(() => SceneManager.GetActiveScene().name == CampSceneName, _loopData.FadeDuration + 8f);
            Check("tras el fundido se carga Camp", _ok);
        }

        // g) Llegada a Camp tras la apertura: tendido, Kip al lado, sin mensaje ni pérdida; control a March.
        private static IEnumerator CaseArrivalInCamp()
        {
            yield return Wait(0.3f);
            FindCampRefs();
            float campStart = Time.time;
            _visionStarted = 0;
            _visionEnded = 0;
            _vision.VisionStarted += () =>
            {
                _visionStarted++;
                _visionStartTime = Time.time;
                _visionStartStill = _vision.StillTimer;
            };
            _vision.VisionEnded += () => _visionEnded++;

            Transform rest = FindPoint(DevSetup.CampRestPointName);
            Transform kipRest = FindPoint(DevSetup.CampKipRestPointName);
            Check("Camp tras la apertura: llegada por apertura del Acto I, no por rescate",
                _arrival.ArrivedAfterAct1Opening && !_arrival.ArrivedByRescue);
            Check("March tendido en el refugio", _march.IsDowned && Vector2.Distance(_march.transform.position, rest.position) < 0.3f);
            Check("Kip al lado de March", Vector2.Distance(_campKip.transform.position, kipRest.position) < 0.8f);
            Check("sin mensaje de chatarra perdida", string.IsNullOrEmpty(_arrival.CurrentMessage) && _session.LastDeathLoss == 0);
            Check("el alijo conserva la chatarra de la apertura", _session.CampStash == Pickups.Count);
            Check("la apertura queda consumida y el Acto I en OpeningDone",
                !_session.PendingOpeningArrival && !_session.PendingRescue && _session.Act1Step == Act1Step.OpeningDone);

            yield return WaitFor(() => !_march.IsDowned, _loopData.WakeUpDuration + 3f);
            Check("March se levanta y el control pasa a March",
                _ok && (_march.CurrentState == _march.IdleState || _march.CurrentState == _march.MoveState)
                && _march.Input.enabled);

            // Moverse reinscribe el contador de quietud.
            Vector2 before = _march.transform.position;
            Hold(Key.D);
            yield return Wait(0.4f);
            float stillWhileMoving = _vision.StillTimer;
            Hold();
            Check("March se mueve con el input y se resetea la quietud",
                ((Vector2)_march.transform.position - before).x > 0.5f && stillWhileMoving < 0.1f);
            Check("la visión no aparece nada más levantarse", !_vision.IsPlaying && _visionStarted == 0
                && Time.time - campStart < _data.CalmDelay);

            _campStartTime = campStart;
        }

        private static float _campStartTime;

        // h) Primera visión: tras calma, bloquea input, dura lo configurado, no se repite.
        private static IEnumerator CaseVision()
        {
            yield return WaitFor(() => _vision.IsPlaying, _data.CalmDelay + _data.StillTime + 6f);
            Check("la visión se dispara en un momento tranquilo", _ok && _visionStarted == 1);
            float sinceCamp = _visionStartTime - _campStartTime;
            Check($"respeta la espera de calma ({sinceCamp:F1}s >= {_data.CalmDelay:F1}s)", sinceCamp >= _data.CalmDelay - 0.7f);
            Check($"respeta el tiempo quieto ({_visionStartStill:F1}s >= {_data.StillTime:F1}s)",
                _visionStartStill >= _data.StillTime - 0.1f);
            Check("al empezar la visión el Acto I pasa a VisionSeen", _session.Act1Step == Act1Step.VisionSeen);

            // Input de March bloqueado.
            Vector2 start = _march.transform.position;
            Hold(Key.D);
            yield return Wait(_data.VisionDuration * 0.5f);
            float envelopeMid = _vision.OverlayAlpha;
            Check("durante la visión March no se mueve ni recibe input",
                !_march.Input.enabled && _march.MoveInput.sqrMagnitude < 0.0001f
                && ((Vector2)_march.transform.position - start).magnitude < 0.05f);
            Check($"el overlay cálido es visible a mitad ({envelopeMid:F2})", envelopeMid > _data.VisionOverlayAlpha * 0.8f);
            Check("sin daño durante la visión", Mathf.Approximately(_march.Health.Current, _march.Health.Max));
            Hold();

            yield return WaitFor(() => _visionEnded == 1, _data.VisionDuration + 1f);
            float duration = _vision.LastDuration;
            Check($"la visión dura lo configurado ({duration:F2}s ~ {_data.VisionDuration:F2}s)",
                _ok && Mathf.Abs(duration - _data.VisionDuration) < 0.25f);
            Check("al acabar, el overlay desaparece y el input vuelve",
                _march.Input.enabled && _vision.OverlayAlpha < 0.01f && _vision.HasPlayed);

            Vector2 afterStart = _march.transform.position;
            Hold(Key.D);
            yield return Wait(0.4f);
            Hold();
            Check("tras la visión March vuelve a moverse", ((Vector2)_march.transform.position - afterStart).x > 0.5f);

            // No se repite: quieto el tiempo suficiente no vuelve a aparecer.
            yield return Wait(_data.StillTime + 2f);
            Check("la visión no se repite", _visionStarted == 1 && !_vision.IsPlaying);
        }

        // i) Enrutado de la salida del Camp.
        private static IEnumerator CaseExitRouting()
        {
            Check("antes de cerrar el acto la salida lleva a Act1_Raid",
                _router.TargetSceneName == _data.RaidSceneName && _exit.CurrentTargetSceneName == _data.RaidSceneName);
            Check("Act1_Raid no es TestLighting", _data.RaidSceneName != _loopData.RaidSceneName);

            Check("AdvanceAct1(Closed) cierra el acto", _session.AdvanceAct1(Act1Step.Closed));
            // Cambio intencionado: con el Acto I cerrado la salida lleva ahora al Acto II (Act2CampRouter).
            Act2Data act2Data = AssetDatabase.LoadAssetAtPath<Act2Data>(DevSetup.Act2DataAssetPath);
            Check("con el Acto I cerrado la salida lleva a Act2_Grieta",
                act2Data != null && _exit.CurrentTargetSceneName == act2Data.GrietaSceneName);
            Check("AdvanceAct2(Closed) cierra el Acto II", _session.AdvanceAct2(Act2Step.Closed));
            // Cambio intencionado: con el Acto II cerrado la salida lleva al último fuego (Act3CampRouter).
            Act3Data act3Data = AssetDatabase.LoadAssetAtPath<Act3Data>(DevSetup.Act3DataAssetPath);
            Check("con el Acto II cerrado la salida lleva a Act3_LastFire",
                act3Data != null && _exit.CurrentTargetSceneName == act3Data.LastFireSceneName);
            Check("AdvanceAct3(Closed) cierra el Acto III", _session.AdvanceAct3(Act3Step.Closed));
            Check("con los tres actos cerrados la salida vuelve a la escena de CampLoopData",
                _exit.CurrentTargetSceneName == _loopData.RaidSceneName && _router.TargetSceneName == _loopData.RaidSceneName);

            Vector2 exitPos = _exit.transform.position;
            _march.Body.position = exitPos;
            _march.transform.position = exitPos;
            Physics2D.SyncTransforms();
            yield return WaitFor(() => SceneManager.GetActiveScene().name == RaidSceneName, _loopData.FadeDuration + 8f);
            Check("con el acto cerrado la salida carga TestLighting", _ok);
            yield return Wait(0.3f);
        }

        // j) Camp abierto directo (sesión nueva): como en la Tarea 2, y la visión puede dispararse.
        private static IEnumerator CaseDirectCamp()
        {
            _session.ResetForTest();
            yield return LoadScene(CampSceneName);
            float campStart = Time.time;
            FindCampRefs();
            _visionStarted = 0;
            _visionEnded = 0;
            _vision.VisionStarted += () => _visionStarted++;
            _vision.VisionEnded += () => _visionEnded++;

            Check("Camp directo: imagen de apertura como en la Tarea 2",
                _arrival.LastArrivalWasOpening && !_arrival.ArrivedAfterAct1Opening && !_arrival.ArrivedByRescue && _march.IsDowned);
            Check("Camp directo: Acto I sin empezar y salida hacia Act1_Raid",
                _session.Act1Step == Act1Step.NotStarted && _exit.CurrentTargetSceneName == _data.RaidSceneName);
            Check("Camp directo: la visión es elegible", FirstVision.IsEligible(_session));

            yield return WaitFor(() => _vision.IsPlaying, _loopData.WakeUpDuration + _data.CalmDelay + _data.StillTime + 6f);
            Check($"Camp directo: la visión se dispara ({Time.time - campStart:F1}s)", _ok && _visionStarted == 1);
            Check("Camp directo: el paso pasa a VisionSeen", _session.Act1Step == Act1Step.VisionSeen);
            yield return WaitFor(() => _visionEnded == 1, _data.VisionDuration + 1f);
            Check("Camp directo: la visión termina", _ok && _march.Input.enabled);
        }

        // k) Tras la primera incursión la visión ya no aparece.
        private static IEnumerator CaseNoVisionAfterRaid()
        {
            _session.ResetForTest();
            _session.BeginRaid();
            _session.EndRaidAlive();
            yield return LoadScene(CampSceneName);
            FindCampRefs();
            Check("tras una incursión la visión no es elegible", !FirstVision.IsEligible(_session));
            Check("tras una incursión la visión queda descartada", _vision.Phase == VisionPhase.Done && !_vision.IsPlaying);
        }
    }
}
