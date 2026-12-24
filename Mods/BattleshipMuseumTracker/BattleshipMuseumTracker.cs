using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using HarmonyLib;

namespace BattleshipMuseumTracker
{
    public class Init : IModApi
    {
        public void InitMod(Mod _modInstance)
        {
            var harmony = new Harmony("com.battleshipmuseum.tracker");
            harmony.PatchAll(Assembly.GetExecutingAssembly());

            // Updated V1.0+ ModEvents delegate signatures
            ModEvents.GameStartDone.RegisterHandler(TrackerManager.OnGameStartDone);
            ModEvents.GameShutdown.RegisterHandler(TrackerManager.OnGameShutdown);

            Log.Out("[BattleshipMuseumTracker] Harmony patches and save/load handlers applied.");
        }
    }

    public static class TrackerManager
    {
        private static readonly Dictionary<string, int> ZombieKillsByClass = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private static readonly List<string> CompletedQuests = new List<string>();
        private static bool isLoaded = false;

        private static string GetSaveDirectory()
        {
            string saveDir = GameIO.GetSaveGameDir();
            if (string.IsNullOrEmpty(saveDir))
            {
                saveDir = GameIO.GetApplicationPath();
            }
            return saveDir;
        }

        private static string GetReportFilePath() => Path.Combine(GetSaveDirectory(), "BattleshipMuseum_Report.txt");
        private static string GetDataFilePath() => Path.Combine(GetSaveDirectory(), "BattleshipMuseum_TrackerData.dat");

        public static void OnGameStartDone(ref ModEvents.SGameStartDoneData _data)
        {
            LoadData();
            WriteReport();
        }

        public static void OnGameShutdown(ref ModEvents.SGameShutdownData _data)
        {
            SaveData();
            ZombieKillsByClass.Clear();
            CompletedQuests.Clear();
            isLoaded = false;
        }

        public static void LoadData()
        {
            ZombieKillsByClass.Clear();
            CompletedQuests.Clear();
            isLoaded = true;

            try
            {
                string dataPath = GetDataFilePath();
                if (!File.Exists(dataPath))
                {
                    Log.Out("[BattleshipMuseumTracker] No existing tracker save found; starting fresh for this world.");
                    return;
                }

                string[] lines = File.ReadAllLines(dataPath, Encoding.UTF8);
                foreach (string rawLine in lines)
                {
                    if (string.IsNullOrWhiteSpace(rawLine)) continue;

                    if (rawLine.StartsWith("KILL|", StringComparison.Ordinal))
                    {
                        string[] parts = rawLine.Split(new[] { '|' }, 3);
                        if (parts.Length == 3 && int.TryParse(parts[2], out int count))
                        {
                            ZombieKillsByClass[parts[1]] = count;
                        }
                    }
                    else if (rawLine.StartsWith("QUEST|", StringComparison.Ordinal))
                    {
                        string questEntry = rawLine.Substring("QUEST|".Length);
                        CompletedQuests.Add(questEntry);
                    }
                }

                Log.Out($"[BattleshipMuseumTracker] Loaded {ZombieKillsByClass.Values.Sum()} zombie kills and {CompletedQuests.Count} quests from save.");
            }
            catch (Exception ex)
            {
                Log.Warning($"[BattleshipMuseumTracker] Failed to load tracker data: {ex.Message}");
            }
        }

        public static void SaveData()
        {
            try
            {
                string dataPath = GetDataFilePath();
                var sb = new StringBuilder();

                foreach (var kvp in ZombieKillsByClass)
                {
                    sb.AppendLine($"KILL|{kvp.Key}|{kvp.Value}");
                }

                foreach (string q in CompletedQuests)
                {
                    sb.AppendLine($"QUEST|{q}");
                }

                File.WriteAllText(dataPath, sb.ToString(), Encoding.UTF8);
            }
            catch (Exception ex)
            {
                Log.Warning($"[BattleshipMuseumTracker] Failed to save tracker data: {ex.Message}");
            }
        }

        public static void RecordZombieKill(EntityAlive victim)
        {
            if (victim == null) return;
            if (!isLoaded) LoadData();

            string className = EntityClass.list[victim.entityClass]?.entityClassName;
            if (string.IsNullOrEmpty(className))
            {
                className = victim.GetType().Name;
            }

            if (ZombieKillsByClass.ContainsKey(className))
            {
                ZombieKillsByClass[className]++;
            }
            else
            {
                ZombieKillsByClass[className] = 1;
            }

            SaveData();
            WriteReport();
        }

        public static void RecordQuestCompleted(string questId)
        {
            if (string.IsNullOrEmpty(questId)) return;
            if (!isLoaded) LoadData();

            CompletedQuests.Add($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - {questId}");
            SaveData();
            WriteReport();
        }

        public static void WriteReport()
        {
            try
            {
                string path = GetReportFilePath();
                int totalKills = ZombieKillsByClass.Values.Sum();

                var sb = new StringBuilder();
                sb.AppendLine("==================================================");
                sb.AppendLine("        BATTLESHIP MUSEUM CHALLENGE REPORT        ");
                sb.AppendLine("==================================================");
                sb.AppendLine($"Last Updated:      {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                sb.AppendLine($"Total Zombies:     {totalKills}");
                sb.AppendLine($"Quests Completed:  {CompletedQuests.Count}");
                sb.AppendLine();

                sb.AppendLine("--- COMPLETED QUESTS ---");
                if (CompletedQuests.Count == 0)
                {
                    sb.AppendLine("  (None yet)");
                }
                else
                {
                    foreach (string q in CompletedQuests)
                    {
                        sb.AppendLine($"  * {q}");
                    }
                }
                sb.AppendLine();

                sb.AppendLine("--- ZOMBIE KILLS BY TYPE ---");
                if (ZombieKillsByClass.Count == 0)
                {
                    sb.AppendLine("  (No kills recorded yet)");
                }
                else
                {
                    foreach (var kvp in ZombieKillsByClass.OrderByDescending(x => x.Value).ThenBy(x => x.Key))
                    {
                        string localizedName = Localization.Get(kvp.Key);
                        string display = (!string.IsNullOrEmpty(localizedName) && localizedName != kvp.Key)
                            ? $"{localizedName} ({kvp.Key})"
                            : kvp.Key;

                        sb.AppendLine($"  {display,-45} : {kvp.Value}");
                    }
                }
                sb.AppendLine("==================================================");

                File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
            }
            catch (Exception ex)
            {
                Log.Warning($"[BattleshipMuseumTracker] Failed to write report: {ex.Message}");
            }
        }
    }

    // 1. Track every zombie killed by a player
    [HarmonyPatch(typeof(EntityAlive), nameof(EntityAlive.OnEntityDeath))]
    public static class Patch_EntityAlive_OnEntityDeath
    {
        public static void Prefix(EntityAlive __instance)
        {
            if (!(__instance is EntityZombie) && !(__instance is EntityEnemy))
            {
                return;
            }

            if (__instance.entityThatKilledMe is EntityPlayer)
            {
                TrackerManager.RecordZombieKill(__instance);
            }
        }
    }

    // 2. Track Battleship Museum quest completions
    [HarmonyPatch(typeof(Quest), nameof(Quest.CloseQuest))]
    public static class Patch_Quest_CloseQuest
    {
        public static void Postfix(Quest __instance, Quest.QuestState _state)
        {
            if (_state != Quest.QuestState.Completed)
            {
                return;
            }

            if (__instance.ID != null && __instance.ID.IndexOf("BattleshipMuseum", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                TrackerManager.RecordQuestCompleted(__instance.ID);
            }
        }
    }
}
