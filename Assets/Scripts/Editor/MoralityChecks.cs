using DarkFantasyGD.Combat;
using DarkFantasyGD.Morality;
using DarkFantasyGD.Player;
using UnityEditor;
using UnityEngine;

namespace DarkFantasyGD.EditorTools
{
    /// <summary>
    /// Verificaciones de lógica pura de la moralidad (sin escena ni assets).
    /// Ejecutable con -executeMethod DarkFantasyGD.EditorTools.MoralityChecks.RunMoralityChecks.
    /// </summary>
    public static class MoralityChecks
    {
        private static int _failures;

        [MenuItem("DarkFantasyGD/Checks/Morality")]
        public static void RunMoralityChecks()
        {
            _failures = 0;

            MoralityData data = ScriptableObject.CreateInstance<MoralityData>();
            MoralStyleData style = ScriptableObject.CreateInstance<MoralStyleData>();

            CheckLevels(data);
            CheckCommon(data);
            CheckWeighty(data);
            CheckEvents(data);
            CheckStyles(style);
            CheckPlayerMoralityWithoutData();
            CheckVerdictData();

            Object.DestroyImmediate(data);
            Object.DestroyImmediate(style);

            Debug.Log($"[MoralityChecks] Fallos: {_failures}");
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(_failures > 0 ? 1 : 0);
            }
        }

        /// <summary>Prueba en Play Mode de la moralidad (la lógica vive en <see cref="MoralityPlaymodeChecks"/>).</summary>
        [MenuItem("DarkFantasyGD/Checks/Morality (Play Mode)")]
        public static void RunMoralityPlaymodeChecks()
        {
            MoralityPlaymodeChecks.Begin();
        }

        private static void CheckLevels(MoralityData data)
        {
            MoralityMeter meter = new MoralityMeter(data);
            Check("inicio en 0", meter.Value == 0);
            Check("inicio -> nivel 3 (WarmAsh)", meter.Level == MoralLevel.WarmAsh);

            int[] values = { 100, 60, 59, 20, 19, -19, -20, -59, -60, -100 };
            MoralLevel[] expected =
            {
                MoralLevel.DawnVigil, MoralLevel.DawnVigil, MoralLevel.SereneEmber, MoralLevel.SereneEmber,
                MoralLevel.WarmAsh, MoralLevel.WarmAsh, MoralLevel.RustedIron, MoralLevel.RustedIron,
                MoralLevel.WhiteLight, MoralLevel.WhiteLight
            };
            for (int i = 0; i < values.Length; i++)
            {
                Check($"LevelFor({values[i]}) = {expected[i]}", MoralityMeter.LevelFor(values[i], data) == expected[i]);
            }

            meter.SetValue(500);
            Check("SetValue(500) clampa a 100", meter.Value == 100 && meter.Level == MoralLevel.DawnVigil);
            meter.SetValue(-500);
            Check("SetValue(-500) clampa a -100", meter.Value == -100 && meter.Level == MoralLevel.WhiteLight);
        }

        private static void CheckCommon(MoralityData data)
        {
            MoralityMeter meter = new MoralityMeter(data);
            Check("comun: perdonar +1", meter.ApplyDecision(MercyDecision.Spare, EnemyWeight.Common) == 1);
            meter.SetValue(0);
            meter.BeginRaid();
            Check("comun: rematar -1", meter.ApplyDecision(MercyDecision.Execute, EnemyWeight.Common) == -1);

            meter.SetValue(0);
            meter.BeginRaid();
            int[] deltas = new int[7];
            for (int i = 0; i < 7; i++) deltas[i] = meter.ApplyDecision(MercyDecision.Spare, EnemyWeight.Common);
            Check("comun: 7 perdones dejan +5", meter.Value == 5 && meter.RaidCommonNet == 5);
            Check("comun: 6o y 7o perdon devuelven 0", deltas[5] == 0 && deltas[6] == 0 && deltas[4] == 1);

            Check("comun: rematar baja el neto a +4", meter.ApplyDecision(MercyDecision.Execute, EnemyWeight.Common) == -1 && meter.RaidCommonNet == 4);
            Check("comun: se puede volver a +5", meter.ApplyDecision(MercyDecision.Spare, EnemyWeight.Common) == 1 && meter.RaidCommonNet == 5);

            meter.SetValue(0);
            meter.BeginRaid();
            int total = 0;
            for (int i = 0; i < 8; i++) total += meter.ApplyDecision(MercyDecision.Execute, EnemyWeight.Common);
            Check("comun: -5 es el tope hacia abajo", total == -5 && meter.RaidCommonNet == -5 && meter.Value == -5);

            meter.BeginRaid();
            Check("BeginRaid reinicia el neto", meter.RaidCommonNet == 0);
            Check("BeginRaid permite volver a restar", meter.ApplyDecision(MercyDecision.Execute, EnemyWeight.Common) == -1);
        }

        private static void CheckWeighty(MoralityData data)
        {
            MoralityMeter meter = new MoralityMeter(data);
            meter.BeginRaid();
            for (int i = 0; i < 10; i++) meter.ApplyDecision(MercyDecision.Spare, EnemyWeight.Common);
            Check("peso: tope comun agotado", meter.RemainingCommonBudgetUp == 0);

            int before = meter.Value;
            Check("peso: perdonar +8 con tope comun agotado", meter.ApplyDecision(MercyDecision.Spare, EnemyWeight.Weighty) == 8 && meter.Value == before + 8);
            Check("peso: no altera el neto comun", meter.RaidCommonNet == 5);
            Check("peso: rematar -15", meter.ApplyDecision(MercyDecision.Execute, EnemyWeight.Weighty) == -15);
        }

        private static void CheckEvents(MoralityData data)
        {
            MoralityMeter meter = new MoralityMeter(data);
            meter.SetValue(19);

            int levelEvents = 0;
            MoralLevel from = MoralLevel.WarmAsh;
            MoralLevel to = MoralLevel.WarmAsh;
            int valueEvents = 0;
            int decisionEvents = 0;
            int lastDecisionDelta = -999;

            meter.LevelChanged += (a, b) => { levelEvents++; from = a; to = b; };
            meter.ValueChanged += (a, b) => valueEvents++;
            meter.DecisionApplied += (d, w, delta) => { decisionEvents++; lastDecisionDelta = delta; };

            meter.ApplyDecision(MercyDecision.Spare, EnemyWeight.Common);
            Check("LevelChanged se dispara una vez al cruzar 19 -> 20",
                levelEvents == 1 && from == MoralLevel.WarmAsh && to == MoralLevel.SereneEmber);

            meter.ApplyDecision(MercyDecision.Spare, EnemyWeight.Common);
            Check("LevelChanged no se dispara sin cambio de nivel", levelEvents == 1);

            // Agota el tope y comprueba que un delta 0 no emite ValueChanged pero sí DecisionApplied.
            for (int i = 0; i < 10; i++) meter.ApplyDecision(MercyDecision.Spare, EnemyWeight.Common);
            int valueBefore = valueEvents;
            int decisionBefore = decisionEvents;
            meter.ApplyDecision(MercyDecision.Spare, EnemyWeight.Common);
            Check("ValueChanged no se dispara con delta 0", valueEvents == valueBefore);
            Check("DecisionApplied se dispara con delta 0", decisionEvents == decisionBefore + 1 && lastDecisionDelta == 0);
        }

        private static void CheckStyles(MoralStyleData style)
        {
            MoralStyleProfile p1 = style.GetProfile(MoralLevel.WhiteLight);
            MoralStyleProfile p2 = style.GetProfile(MoralLevel.RustedIron);
            MoralStyleProfile p3 = style.GetProfile(MoralLevel.WarmAsh);
            MoralStyleProfile p4 = style.GetProfile(MoralLevel.SereneEmber);
            MoralStyleProfile p5 = style.GetProfile(MoralLevel.DawnVigil);

            Check("nivel 3 neutral en dano/recibido/dash",
                Mathf.Approximately(p3.DamageMultiplier, 1f) && Mathf.Approximately(p3.DamageTakenMultiplier, 1f)
                && Mathf.Approximately(p3.DashDurationMultiplier, 1f) && p3.DashRamDamage == 0f
                && p3.DashExtraInvulnerability == 0f && p3.RadianceSelfDamage == 0f);
            Check("solo el nivel 3 modula el Resplandor",
                p3.RadianceModulates && !p1.RadianceModulates && !p2.RadianceModulates && !p4.RadianceModulates && !p5.RadianceModulates);
            Check("nivel 3 modulacion 0.4 / 1.2",
                Mathf.Approximately(p3.RadianceModulationMin, 0.4f) && Mathf.Approximately(p3.RadianceModulationMax, 1.2f));
            Check("niveles 1-2: dano > 1 y autodano > 0",
                p1.DamageMultiplier > 1f && p2.DamageMultiplier > 1f && p1.RadianceSelfDamage > 0f && p2.RadianceSelfDamage > 0f);
            Check("niveles 4-5: dano < 1, recibido < 1, sin autodano",
                p4.DamageMultiplier < 1f && p5.DamageMultiplier < 1f
                && p4.DamageTakenMultiplier < 1f && p5.DamageTakenMultiplier < 1f
                && p4.RadianceSelfDamage == 0f && p5.RadianceSelfDamage == 0f);
            Check("dash: duracion < 1 en 1-2 y > 1 en 4-5",
                p1.DashDurationMultiplier < 1f && p2.DashDurationMultiplier < 1f
                && p4.DashDurationMultiplier > 1f && p5.DashDurationMultiplier > 1f);
            Check("embestida solo en 1-2, i-frames extra solo en 4-5",
                p1.DashRamDamage > 0f && p2.DashRamDamage > 0f && p4.DashRamDamage == 0f && p5.DashRamDamage == 0f
                && p4.DashExtraInvulnerability > 0f && p5.DashExtraInvulnerability > 0f);
        }

        private static void CheckPlayerMoralityWithoutData()
        {
            GameObject go = new GameObject("MoralityCheckTemp");
            bool noThrow = true;
            bool neutral = false;
            try
            {
                PlayerMorality morality = go.AddComponent<PlayerMorality>();
                MoralStyleProfile profile = morality.CurrentProfile;
                int delta = morality.ApplyDecision(MercyDecision.Spare, EnemyWeight.Common);
                morality.BeginRaid();
                morality.SetValueForDebug(50);
                neutral = Mathf.Approximately(profile.DamageMultiplier, 1f) && profile.DashRamDamage == 0f
                    && delta == 0 && morality.Level == MoralLevel.WarmAsh && morality.Meter == null;
            }
            catch (System.Exception)
            {
                noThrow = false;
            }
            finally
            {
                Object.DestroyImmediate(go);
            }

            Check("PlayerMorality sin data no lanza excepciones", noThrow);
            Check("PlayerMorality sin data devuelve perfil neutral", neutral);
        }

        /// <summary>Datos del Veredicto (valores por defecto y asset), consciente por defecto y enum de resultados.</summary>
        private static void CheckVerdictData()
        {
            PlayerMercyData fresh = ScriptableObject.CreateInstance<PlayerMercyData>();
            Check("Veredicto: duración por defecto 1.2 s y bloqueo de entrada 0.15 s",
                Mathf.Approximately(fresh.VerdictDuration, 1.2f) && Mathf.Approximately(fresh.VerdictInputLock, 0.15f)
                && fresh.VerdictInputLock < fresh.VerdictDuration);
            Check("Veredicto: cámara lenta 0.3 (nunca pausa) y guardia baja al perdonar 0.3 s",
                Mathf.Approximately(fresh.VerdictTimeScale, 0.3f) && fresh.VerdictTimeScale > 0f
                && Mathf.Approximately(fresh.SpareGuardDelay, 0.3f));
            Check("Veredicto: remate da scrap_iron, chatarra y vida positivas",
                fresh.ExecuteScrapTypeId == "scrap_iron" && fresh.ExecuteScrapAmount > 0 && fresh.ExecuteHealAmount > 0f);
            Object.DestroyImmediate(fresh);

            PlayerMercyData asset = AssetDatabase.LoadAssetAtPath<PlayerMercyData>(DevSetup.PlayerDataFolder + "/DefaultPlayerMercy.asset");
            Check("Veredicto: el asset DefaultPlayerMercy tiene los datos en rango",
                asset != null && Mathf.Approximately(asset.VerdictDuration, 1.2f)
                && Mathf.Approximately(asset.VerdictInputLock, 0.15f) && Mathf.Approximately(asset.VerdictTimeScale, 0.3f)
                && Mathf.Approximately(asset.SpareGuardDelay, 0.3f));

            TrainingAttackerData attacker = ScriptableObject.CreateInstance<TrainingAttackerData>();
            Check("enemigo: consciente por defecto", attacker.Conscious);
            attacker.SetConscious(false);
            Check("enemigo: SetConscious(false) lo marca como bestia", !attacker.Conscious);
            Object.DestroyImmediate(attacker);

            Check("VerdictOutcome tiene Executed, Spared, Lapsed e Interrupted",
                System.Enum.GetValues(typeof(VerdictOutcome)).Length == 4);
        }

        private static void Check(string name, bool passed)
        {
            if (!passed) _failures++;
            Debug.Log($"[MoralityChecks] {(passed ? "PASS" : "FAIL")} {name}");
        }
    }
}
