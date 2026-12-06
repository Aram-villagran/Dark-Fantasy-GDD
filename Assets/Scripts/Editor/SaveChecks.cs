using System;
using System.Collections.Generic;
using System.IO;
using DarkFantasyGD.Core;
using DarkFantasyGD.Inventory;
using DarkFantasyGD.Save;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DarkFantasyGD.EditorTools
{
    /// <summary>
    /// Checks estáticos del guardado y el inventario de chatarra: round-trip del snapshot, disco con ruta temporal,
    /// archivos corruptos, LoseFraction frente a la fórmula antigua, assets y supresión. Nunca toca el guardado real:
    /// todo va por el override de pruebas de SaveService. La prueba de Play Mode vive en <see cref="SavePlaymodeChecks"/>.
    /// Ejecutable con -executeMethod DarkFantasyGD.EditorTools.SaveChecks.RunSaveChecks (-quit).
    /// </summary>
    public static class SaveChecks
    {
        private static int _failures;
        private static string _tempDir;

        [MenuItem("DarkFantasyGD/Checks/Save")]
        public static void RunSaveChecks()
        {
            _failures = 0;
            _tempDir = Path.Combine(Path.GetTempPath(), "dfgd_savecheck_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);

            try
            {
                CheckAssets();
                CheckInventory();
                CheckLoseFraction();
                CheckSnapshotRoundTrip();
                CheckDiskRoundTrip();
                CheckCorruptFiles();
                CheckSuppression();
                CheckProgressAssumed();
            }
            catch (Exception exception)
            {
                Check("excepción en los checks: " + exception, false);
            }
            finally
            {
                SaveService.ClearTestOverride();
                try { Directory.Delete(_tempDir, true); } catch (Exception) { }
            }

            Debug.Log($"[SaveChecks] Fallos: {_failures}");
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(_failures > 0 ? 1 : 0);
            }
        }

        /// <summary>Prueba en Play Mode (la lógica vive en <see cref="SavePlaymodeChecks"/>).</summary>
        [MenuItem("DarkFantasyGD/Checks/Save (Play Mode)")]
        public static void RunSavePlaymodeChecks()
        {
            SavePlaymodeChecks.Begin();
        }

        // ------------------------------------------------------------------ Utilidades

        private static SaveConfig NewConfig()
        {
            return ScriptableObject.CreateInstance<SaveConfig>();
        }

        private static RunSession NewSession(SaveConfig config)
        {
            RunSession session = ScriptableObject.CreateInstance<RunSession>();
            SerializedObject so = new SerializedObject(session);
            so.FindProperty("saveConfig").objectReferenceValue = config;
            so.ApplyModifiedPropertiesWithoutUndo();
            session.ResetForTest();
            return session;
        }

        private static void FillProgress(RunSession session)
        {
            session.MarkStarted();
            session.StoreMorality(-17);
            session.AdvanceAct1(Act1Step.WeightyDecided);
            session.RecordFirstWeightyOutcome(Act1WeightyOutcome.Spared);
            session.AdvanceAct2(Act2Step.GrietaDecided);
            session.AdvanceAct3(Act3Step.KipDecided);
            session.RecordKipTruthChoice(KipTruthChoice.Told);
            session.RecordKipReaction((KipFinalReaction)1);
            session.RecordMalenOutcome((Act3MalenOutcome)1, 4);
            session.RecordWeightyDecision(true);
            session.RecordWeightyDecision(true);
            session.RecordWeightyDecision(false);
            session.BeginRaid();
            session.AddRaidScrap("scrap_iron", 3);
            session.AddRaidScrap("scrap_copper", 2);
            session.EndRaidAlive();
            session.BeginRaid();
            session.AddRaidScrap("scrap_gear", 4);
        }

        private static bool SameSnapshot(SaveData a, SaveData b)
        {
            return JsonUtility.ToJson(a) == JsonUtility.ToJson(b);
        }

        private static string TempFile(string name)
        {
            return Path.Combine(_tempDir, name);
        }

        // ------------------------------------------------------------------ Assets

        private static void CheckAssets()
        {
            ScrapCatalog catalog = AssetDatabase.LoadAssetAtPath<ScrapCatalog>(DevSetup.ScrapCatalogAssetPath);
            ScrapType iron = AssetDatabase.LoadAssetAtPath<ScrapType>(DevSetup.ScrapIronAssetPath);
            ScrapType copper = AssetDatabase.LoadAssetAtPath<ScrapType>(DevSetup.ScrapCopperAssetPath);
            ScrapType gear = AssetDatabase.LoadAssetAtPath<ScrapType>(DevSetup.ScrapGearAssetPath);
            SaveConfig config = AssetDatabase.LoadAssetAtPath<SaveConfig>(DevSetup.SaveConfigAssetPath);
            RunSession session = AssetDatabase.LoadAssetAtPath<RunSession>(DevSetup.RunSessionAssetPath);

            Check("assets: catálogo, tres tipos y SaveConfig existen",
                catalog != null && iron != null && copper != null && gear != null && config != null);
            if (catalog == null || iron == null || copper == null || gear == null || config == null || session == null)
            {
                return;
            }

            Check("catálogo: ids estables y tipo por defecto Hierro",
                iron.Id == "scrap_iron" && copper.Id == "scrap_copper" && gear.Id == "scrap_gear"
                && catalog.DefaultType == iron && catalog.DefaultTypeId == "scrap_iron");
            Check("catálogo: Find por id", catalog.Find("scrap_gear") == gear && catalog.Find("nope") == null && catalog.Find(null) == null);
            Check("catálogo: tres tipos con nombre", catalog.Types.Count == 3 && iron.DisplayName.Length > 0);
            Check("SaveConfig: valores por defecto",
                config.FileName == "darkfantasy_save.json" && config.Version >= 1 && !string.IsNullOrEmpty(config.BackupSuffix) && config.Enabled);
            Check("RunSession.asset tiene catalog y saveConfig asignados", session.Catalog == catalog && session.SaveConfig == config);
        }

        // ------------------------------------------------------------------ Inventario

        private static void CheckInventory()
        {
            ScrapInventory inv = new ScrapInventory();
            Check("inventario vacío: total 0", inv.Total == 0 && inv.Entries.Count == 0);
            inv.Add("a", 3);
            inv.Add("b", 2);
            inv.Add("a", 1);
            inv.Add("", 5);
            inv.Add("c", 0);
            inv.Add("c", -2);
            Check("Add suma por tipo e ignora inválidos", inv.Count("a") == 4 && inv.Count("b") == 2 && inv.Total == 6 && inv.Entries.Count == 2);
            Check("TryRemove falla si no hay suficiente y no cambia", !inv.TryRemove("a", 5) && inv.Count("a") == 4);
            Check("TryRemove quita y elimina pilas vacías", inv.TryRemove("b", 2) && inv.Count("b") == 0 && inv.Entries.Count == 1);

            ScrapInventory other = new ScrapInventory();
            other.Add("a", 1);
            inv.MoveAllTo(other);
            Check("MoveAllTo pasa todo y vacía el origen", inv.Total == 0 && other.Count("a") == 5);
            other.Clear();
            Check("Clear vacía", other.Total == 0);
        }

        private static void CheckLoseFraction()
        {
            float[] fractions = { 0f, 0.1f, 0.25f, 0.33f, 0.5f, 0.75f, 1f, 2f, -1f };
            bool sameTotal = true;
            bool noNegatives = true;
            bool conserved = true;
            for (int total = 0; total <= 20; total++)
            {
                for (int split = 0; split < 4; split++)
                {
                    foreach (float fraction in fractions)
                    {
                        ScrapInventory inv = Distribute(total, split);
                        int expected = Mathf.Min(total, Mathf.CeilToInt(total * Mathf.Clamp01(fraction)));
                        int lost = inv.LoseFraction(fraction);
                        sameTotal &= lost == expected;
                        conserved &= inv.Total == total - expected;
                        foreach (ScrapStack stack in inv.Entries)
                        {
                            noNegatives &= stack.Count > 0;
                        }
                    }
                }
            }

            Check("LoseFraction pierde lo mismo que la fórmula antigua (0..20, varios repartos y fracciones)", sameTotal);
            Check("LoseFraction conserva el resto y no deja pilas negativas ni vacías", conserved && noNegatives);

            ScrapInventory mixed = new ScrapInventory();
            mixed.Add("iron", 6);
            mixed.Add("copper", 3);
            mixed.Add("gear", 1);
            int lostMixed = mixed.LoseFraction(0.5f);
            Check("reparto mixto 6/3/1 al 50%: pierde 5 (3/1/0 proporcional + resto al mayor)",
                lostMixed == 5 && mixed.Count("iron") == 2 && mixed.Count("copper") == 2 && mixed.Count("gear") == 1);

            ScrapInventory ones = new ScrapInventory();
            ones.Add("x", 1);
            ones.Add("y", 1);
            ones.Add("z", 1);
            Check("1/1/1 al 50% pierde 2 (el resto se reparte de una en una)", ones.LoseFraction(0.5f) == 2 && ones.Total == 1);
        }

        private static ScrapInventory Distribute(int total, int split)
        {
            ScrapInventory inv = new ScrapInventory();
            switch (split)
            {
                case 0:
                    inv.Add("iron", total);
                    break;
                case 1:
                    inv.Add("iron", total / 2);
                    inv.Add("copper", total - total / 2);
                    break;
                case 2:
                    inv.Add("iron", total / 3);
                    inv.Add("copper", total / 3);
                    inv.Add("gear", total - 2 * (total / 3));
                    break;
                default:
                    for (int i = 0; i < total; i++)
                    {
                        inv.Add("t" + (i % 5), 1);
                    }

                    break;
            }

            return inv;
        }

        // ------------------------------------------------------------------ Snapshot

        private static void CheckSnapshotRoundTrip()
        {
            SaveConfig config = NewConfig();
            RunSession source = NewSession(config);
            FillProgress(source);
            SaveData snapshot = source.CaptureSnapshot();

            RunSession target = NewSession(config);
            target.ApplySnapshot(snapshot);
            SaveData again = target.CaptureSnapshot();
            Check("round-trip CaptureSnapshot/ApplySnapshot idéntico", SameSnapshot(snapshot, again));
            Check("round-trip: campos de gameplay",
                target.HasStarted && target.TryGetMorality(out int morality) && morality == -17
                && target.Act1Step == Act1Step.WeightyDecided && target.Act2Step == Act2Step.GrietaDecided
                && target.Act3Step == Act3Step.KipDecided && target.KipTruthChoice == KipTruthChoice.Told
                && target.KipReaction == (KipFinalReaction)1 && target.MalenOutcome == (Act3MalenOutcome)1
                && target.FinalMoralLevel == 4 && target.FirstWeightyOutcome == Act1WeightyOutcome.Spared
                && target.RaidsBegun == 2 && target.WeightySpared == 2 && target.WeightyExecuted == 1);
            Check("round-trip: chatarra por tipos",
                target.RaidScrapOf("scrap_gear") == 4 && target.CampStashOf("scrap_iron") == 3
                && target.CampStashOf("scrap_copper") == 2 && target.RaidScrap == 4 && target.CampStash == 5 && target.RaidActive);
            Check("ApplySnapshot fija la época: un acceso posterior no lo borra", target.CampStash == 5 && target.Act1Step == Act1Step.WeightyDecided);

            Object.DestroyImmediate(source);
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(config);
        }

        // ------------------------------------------------------------------ Disco

        private static void CheckDiskRoundTrip()
        {
            SaveConfig config = NewConfig();
            string path = TempFile("roundtrip.json");
            SaveService.SetTestOverride(path, false);

            RunSession writer = NewSession(config);
            FillProgress(writer);
            Check("autoguardado: el archivo existe tras los cambios", File.Exists(path));
            Check("escritura atómica: no queda .tmp", !File.Exists(path + ".tmp"));
            SaveData written = writer.CaptureSnapshot();

            RunSession reader = NewSession(config);
            reader.ReloadFromDiskForTest();
            Check("LoadOutcome = Loaded", reader.LoadOutcome == SaveLoadOutcome.Loaded);
            SaveData read = reader.CaptureSnapshot();
            Check("lo cargado coincide con lo guardado salvo la incursión a medias",
                read.act1Step == written.act1Step && read.morality == written.morality && read.weightySpared == written.weightySpared
                && read.raidsBegun == written.raidsBegun);
            Check("incursión a medias: su chatarra pasa al alijo y raidActive=false",
                !reader.RaidActive && reader.RaidScrap == 0 && reader.CampStashOf("scrap_gear") == 4 && reader.CampStash == 9);

            // Segunda lectura: el archivo se reescribió tras la migración y ya no hay incursión activa.
            RunSession second = NewSession(config);
            second.ReloadFromDiskForTest();
            Check("la migración se guardó (segunda carga sin incursión)", second.LoadOutcome == SaveLoadOutcome.Loaded && !second.RaidActive && second.CampStash == 9);

            SaveService.ClearTestOverride();
            SaveService.SetTestOverride(TempFile("missing.json"), false);
            RunSession none = NewSession(config);
            none.ReloadFromDiskForTest();
            Check("sin archivo: NoSave y estado limpio", none.LoadOutcome == SaveLoadOutcome.NoSave && !none.HasStarted && none.CampStash == 0);

            SaveService.ClearTestOverride();
            SaveService.SetTestOverride(TempFile("suppressed.json"), true);
            RunSession suppressed = NewSession(config);
            suppressed.MarkStarted();
            suppressed.ReloadFromDiskForTest();
            Check("suprimido: no escribe y LoadOutcome = Suppressed",
                !File.Exists(TempFile("suppressed.json")) && suppressed.LoadOutcome == SaveLoadOutcome.Suppressed);

            SaveService.ClearTestOverride();
            Object.DestroyImmediate(writer);
            Object.DestroyImmediate(reader);
            Object.DestroyImmediate(second);
            Object.DestroyImmediate(none);
            Object.DestroyImmediate(suppressed);
            Object.DestroyImmediate(config);
        }

        // ------------------------------------------------------------------ Corruptos

        private static void CheckCorruptFiles()
        {
            SaveConfig config = NewConfig();
            RunSession source = NewSession(config);
            FillProgress(source);
            SaveData valid = source.CaptureSnapshot();
            valid.version = config.Version;
            string validJson = JsonUtility.ToJson(valid);

            SaveData negative = JsonUtility.FromJson<SaveData>(validJson);
            negative.campStash = new List<ScrapStack> { new ScrapStack("scrap_iron", -5) };

            CorruptCase(config, "vacío", "");
            CorruptCase(config, "solo espacios", "   \n  ");
            CorruptCase(config, "basura", "esto no es json");
            CorruptCase(config, "JSON truncado", validJson.Substring(0, validJson.Length / 2));
            CorruptCase(config, "versión distinta", validJson.Replace("\"version\":" + config.Version, "\"version\":" + (config.Version + 7)));
            CorruptCase(config, "enum fuera de rango", validJson.Replace("\"act1Step\":" + (int)Act1Step.WeightyDecided, "\"act1Step\":99"));
            CorruptCase(config, "cantidad negativa", JsonUtility.ToJson(negative));
            CorruptCase(config, "objeto vacío", "{}");

            // Una copia de seguridad previa se sobrescribe.
            string path = TempFile("overwrite.json");
            SaveService.SetTestOverride(path, false);
            File.WriteAllText(path + config.BackupSuffix, "viejo");
            File.WriteAllText(path, "basura");
            SaveLoadOutcome outcome = SaveService.TryLoad(config, out SaveData _);
            Check("backup previo sobrescrito", outcome == SaveLoadOutcome.Corrupt && File.ReadAllText(path + config.BackupSuffix) == "basura");

            // El archivo válido sigue cargando bien con el mismo método.
            string okPath = TempFile("valid.json");
            SaveService.SetTestOverride(okPath, false);
            File.WriteAllText(okPath, validJson);
            Check("archivo válido: Loaded", SaveService.TryLoad(config, out SaveData loaded) == SaveLoadOutcome.Loaded && loaded != null && loaded.act3Step == (int)Act3Step.KipDecided);

            SaveService.ClearTestOverride();
            Object.DestroyImmediate(source);
            Object.DestroyImmediate(config);
        }

        private static void CorruptCase(SaveConfig config, string label, string content)
        {
            string path = TempFile("corrupt_" + Guid.NewGuid().ToString("N") + ".json");
            SaveService.SetTestOverride(path, false);
            File.WriteAllText(path, content);

            SaveLoadOutcome outcome = SaveLoadOutcome.NotAttempted;
            bool threw = false;
            SaveData data = null;
            try
            {
                outcome = SaveService.TryLoad(config, out data);
            }
            catch (Exception)
            {
                threw = true;
            }

            Check($"corrupto ({label}): devuelve Corrupt sin lanzar", !threw && outcome == SaveLoadOutcome.Corrupt && data == null);
            Check($"corrupto ({label}): se crea la copia de seguridad y desaparece el original",
                File.Exists(path + config.BackupSuffix) && !File.Exists(path));

            // Una sesión que arranca con este archivo queda limpia y lo reconoce.
            File.WriteAllText(path, content);
            RunSession session = NewSession(config);
            session.ReloadFromDiskForTest();
            Check($"corrupto ({label}): la sesión arranca limpia con LoadOutcome = Corrupt",
                session.LoadOutcome == SaveLoadOutcome.Corrupt && !session.HasStarted && session.Act1Step == Act1Step.NotStarted && session.CampStash == 0);
            Object.DestroyImmediate(session);
        }

        // ------------------------------------------------------------------ Supresión

        private static void CheckSuppression()
        {
            SaveConfig config = NewConfig();
            SaveService.ClearTestOverride();
            Check("sin configuración: suprimido", SaveService.IsSuppressed(null));
            Check("en modo edición (sin Play) el guardado está suprimido", SaveService.IsSuppressed(config));

            bool previous = SessionState.GetBool(SaveService.EditorSuspendedKey, false);
            SessionState.SetBool(SaveService.EditorSuspendedKey, true);
            Check("con los checks de Play Mode en curso (SessionState) está suprimido", SaveService.IsSuppressed(config));
            SessionState.SetBool(SaveService.EditorSuspendedKey, previous);

            SaveService.SetTestOverride(TempFile("o.json"), false);
            Check("override sin supresión: activo", !SaveService.IsSuppressed(config) && SaveService.GetPath(config) == TempFile("o.json"));
            SaveService.SetTestOverride(TempFile("o.json"), true);
            Check("override con supresión: suprimido", SaveService.IsSuppressed(config));
            SaveService.ClearTestOverride();
            Check("ClearTestOverride restaura el comportamiento", SaveService.IsSuppressed(config)
                && SaveService.GetPath(config) == Path.Combine(Application.persistentDataPath, config.FileName));
            Object.DestroyImmediate(config);
        }

        // ------------------------------------------------------------------ Progreso supuesto (T-001)

        private static void CheckProgressAssumed()
        {
            SaveConfig config = NewConfig();
            RunSession marked = null;
            RunSession unmarked = null;
            try
            {
                // (a) Con la marca puesta no se crea ni se modifica el archivo.
                string pathA = TempFile("assumed_a.json");
                SaveService.SetTestOverride(pathA, false);
                marked = NewSession(config);
                marked.MarkProgressAssumed();
                marked.AdvanceAct1(Act1Step.Closed);
                marked.BeginRaid();
                marked.AddRaidScrap("scrap_iron", 2);
                Check("progreso supuesto: con la marca no se crea el archivo", marked.PersistenceDisabled && !File.Exists(pathA));

                string pathA2 = TempFile("assumed_a2.json");
                SaveService.ClearTestOverride();
                SaveService.SetTestOverride(pathA2, false);
                File.WriteAllText(pathA2, "contenido previo");
                marked.AdvanceAct2(Act2Step.GrietaDecided);
                Check("progreso supuesto: con la marca no se modifica un archivo existente", File.ReadAllText(pathA2) == "contenido previo");

                // (b) Sin la marca sí se escribe.
                string pathB = TempFile("assumed_b.json");
                SaveService.ClearTestOverride();
                SaveService.SetTestOverride(pathB, false);
                unmarked = NewSession(config);
                unmarked.AdvanceAct1(Act1Step.Closed);
                Check("progreso supuesto: sin la marca se escribe", !unmarked.PersistenceDisabled && File.Exists(pathB));

                // (c) La marca se limpia al cambiar de época (misma ruta que Sync al empezar un Play nuevo).
                System.Reflection.MethodInfo advance = typeof(RunSession).GetMethod(
                    "AdvanceEpoch", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
                bool hasHook = advance != null;
                Check("progreso supuesto: existe el avance de época (reflexión)", hasHook);
                if (hasHook)
                {
                    string pathC = TempFile("assumed_c.json");
                    SaveService.ClearTestOverride();
                    SaveService.SetTestOverride(pathC, false);
                    advance.Invoke(null, null);
                    Check("progreso supuesto: la marca se limpia al cambiar de época", !marked.PersistenceDisabled);
                    marked.StoreMorality(1);
                    Check("progreso supuesto: tras limpiar la marca vuelve a escribir", File.Exists(pathC));
                }
            }
            finally
            {
                SaveService.ClearTestOverride();
                if (marked != null) Object.DestroyImmediate(marked);
                if (unmarked != null) Object.DestroyImmediate(unmarked);
                Object.DestroyImmediate(config);
            }
        }

        private static void Check(string name, bool passed)
        {
            if (!passed) _failures++;
            Debug.Log($"[SaveChecks] {(passed ? "PASS" : "FAIL")} {name}");
        }
    }
}
