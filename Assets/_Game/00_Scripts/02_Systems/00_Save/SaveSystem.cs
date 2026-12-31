using System;
using System.Collections;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;
using Newtonsoft.Json;
using Slafurry.Core.Abstract;

namespace Slafurry.Systems.Save
{
    public static class Save
    {
        // Null-safe: systems may save in OnApplicationQuit, when SaveSystem is already gone.
        public static void To<T>(T data, string fileName) => SaveSystem.Instance?.Save(data, fileName);
        public static T From<T>(string fileName, T fallback = default) => SaveSystem.Instance != null ? SaveSystem.Instance.Load(fileName, fallback) : fallback;
        public static bool Exists(string fileName) => SaveSystem.Instance != null && SaveSystem.Instance.HasSave(fileName);
    }
    
    public class SaveSystem : GameSystem<SaveSystem>
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void PersistentStorage_Sync();
#endif

        private string _saveFolder;

        /// <summary>Folder holding the save files.</summary>
        public string SaveFolder => _saveFolder ??= ResolveSaveFolder();

        // WebGL: Application.persistentDataPath is "/idbfs/<hash of the page URL>",
        // and every itch.io upload gets a new URL, so each deploy would start from
        // an empty save. Use a fixed folder under /idbfs instead. It is named after
        // the company and product because games on itch.io can share one storage:
        // set both in Player Settings before release and keep them.
        private static string ResolveSaveFolder()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            string legacy = Application.persistentDataPath;
            string root = Path.GetDirectoryName(legacy.TrimEnd('/'));
            if (string.IsNullOrEmpty(root)) return legacy;

            string name = $"{Application.companyName}_{Application.productName}".Replace('/', '_').Replace(' ', '_');
            string folder = root.Replace('\\', '/') + "/" + name;

            try
            {
                Directory.CreateDirectory(folder);
                MigrateLegacySaves(legacy, folder);
                return folder;
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] Can't use '{folder}', falling back to '{legacy}': {e}");
                return legacy;
            }
#else
            return Application.persistentDataPath;
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        // Copies saves from the old URL-hashed folder, the first time only.
        private static void MigrateLegacySaves(string from, string to)
        {
            if (from == to || !Directory.Exists(from) || Directory.GetFiles(to, "*.json").Length > 0)
                return;

            foreach (string file in Directory.GetFiles(from, "*.json"))
                File.Copy(file, Path.Combine(to, Path.GetFileName(file)), true);

            Flush();
        }
#endif

        /// <summary>
        /// Writes pending file changes to the browser's storage. On WebGL a file
        /// write only changes memory until this runs. Does nothing elsewhere.
        /// </summary>
        public static void Flush()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            PersistentStorage_Sync();
#endif
        }

        public event Action<string> OnSaved;
        public event Action<string> OnLoaded;

        public override IEnumerator Initialize() { yield return null; }
        public override void PostInitialize() { }

        protected override void OnSingletonAwake()
        {
            base.OnSingletonAwake();
        }

        public void Save<T>(T data, string fileName)
        {
            try
            {
                string path = GetPath(fileName);
                string json = JsonConvert.SerializeObject(data, Formatting.Indented);
                File.WriteAllText(path, json);
                Flush();
                OnSaved?.Invoke(fileName);
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] Failed to save '{fileName}': {e}");
            }
        }

        public T Load<T>(string fileName, T fallback = default)
        {
            try
            {
                string path = GetPath(fileName);
                if (!File.Exists(path)) return fallback;

                string json = File.ReadAllText(path);
                T result = JsonConvert.DeserializeObject<T>(json);
                OnLoaded?.Invoke(fileName);
                return result;
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] Failed to load '{fileName}': {e}");
                return fallback;
            }
        }

        public bool HasSave(string fileName) => File.Exists(GetPath(fileName));

        public void DeleteSave(string fileName)
        {
            string path = GetPath(fileName);
            if (!File.Exists(path)) return;

            File.Delete(path);
            Flush();
        }

        private string GetPath(string fileName) => Path.Combine(SaveFolder, $"{fileName}.json");
    }
}