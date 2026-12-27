using System;
using System.IO;
using UnityEngine;
using SevenEmbers.Core;

namespace SevenEmbers.Unity
{
    public static class UnitySaveManager
    {
        private const string SaveFileName = "seven_embers_save.json";

        public static string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);

        public static PersistentSaveData Load()
        {
            try
            {
                if (!File.Exists(SavePath)) return new PersistentSaveData();
                string json = File.ReadAllText(SavePath);
                return SaveSystem.Deserialize(json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SevenEmbers] Save load failed, starting fresh: " + ex.Message);
                return new PersistentSaveData();
            }
        }

        public static void Save(PersistentSaveData data)
        {
            try
            {
                string json = SaveSystem.Serialize(data);
                File.WriteAllText(SavePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SevenEmbers] Save write failed: " + ex.Message);
            }
        }
    }
}
