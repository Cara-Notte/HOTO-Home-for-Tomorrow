using System;
using System.IO;
using UnityEngine;

namespace Hoto
{
    // Only this game's own files are ever touched. A tombstone prevents backup resurrection.
    public static class SaveStore
    {
        public static string DirectoryOverride;
        static string Folder => DirectoryOverride ?? Path.Combine(Application.persistentDataPath, "Hoto");
        static string FilePath => Path.Combine(Folder, "campaign-v1.json");
        static string Backup => FilePath + ".bak";
        static string Tombstone => Path.Combine(Folder, "ended-campaign.txt");
        public static string LastError { get; private set; } = "";
        public static bool Save(GameState state)
        {
            if (state == null || state.terminal || state.childHealth <= 0 || state.momHealth <= 0 || !state.Valid() || state.BagSlotsUsed > GameState.BagSlots) return false;
            try
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                if (SaverBridge.HotoWrite(JsonUtility.ToJson(state)) == 0) throw new IOException("Browser storage unavailable");
#else
                Directory.CreateDirectory(Folder);
                string temp = FilePath + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(state, true));
                GameState verify = JsonUtility.FromJson<GameState>(File.ReadAllText(temp));
                if (verify == null || !verify.Valid()) throw new IOException("Save validation failed.");
                if (File.Exists(FilePath)) File.Replace(temp, FilePath, Backup);
                else File.Move(temp, FilePath);
                // Clear a previous run's tombstone only after the new campaign save succeeds.
                if (File.Exists(Tombstone)) File.Delete(Tombstone);
#endif
                LastError = ""; return true;
            }
            catch (Exception e) { LastError = e.Message; Debug.LogWarning("HOTO save failed: " + e.Message); return false; }
        }
        public static bool TryLoad(out GameState state)
        {
            state = null;
            try
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                for (int slot = 0; slot < 2; slot++)
                {
                    var json = SaverBridge.HotoRead(slot);
                    if (string.IsNullOrEmpty(json)) continue;
                    try
                    {
                        GameState candidate = JsonUtility.FromJson<GameState>(json);
#else
                if (File.Exists(Tombstone)) return false;
                foreach (string path in new[] { FilePath, Backup })
                {
                    if (!File.Exists(path)) continue;
                    try
                    {
                        GameState candidate = JsonUtility.FromJson<GameState>(File.ReadAllText(path));
#endif
                        if (candidate != null && candidate.Valid() && !candidate.terminal && candidate.childHealth > 0 && candidate.momHealth > 0 && candidate.FitBagToCapacity())
                        { state = candidate; return true; }
                    }
                    catch (Exception) { /* Try the previous valid replacement. */ }
                }
            }
            catch (Exception e) { LastError = e.Message; }
            return false;
        }
        public static bool Invalidate()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return SaverBridge.HotoWrite("") != 0;
#else
            try
            {
                Directory.CreateDirectory(Folder);
                File.WriteAllText(Tombstone, "Campaign ended. Begin a new game.");
                foreach (string path in new[] { FilePath, Backup, FilePath + ".tmp" }) if (File.Exists(path)) File.Delete(path);
                return true;
            }
            catch (Exception e) { LastError = e.Message; Debug.LogError("Could not invalidate HOTO save: " + e.Message); return false; }
#endif
        }
    }
}
