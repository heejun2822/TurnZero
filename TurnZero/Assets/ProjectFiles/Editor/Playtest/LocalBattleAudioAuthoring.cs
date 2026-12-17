using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TurnZero.Editor
{
    // Imports the curated sound manifest and wires scene-owned players into both UI roots.
    public static class LocalBattleAudioAuthoring
    {
        [Serializable]
        private sealed class Manifest
        {
            public Entry[] Entries;
        }

        [Serializable]
        private sealed class Entry
        {
            public string Id;
            public string Group;
            public float Volume;
            public float MinimumInterval;
            public string[] Paths;
        }

        [MenuItem("TurnZero/Local Playtest/Apply battle and UI sounds")]
        public static void Apply()
        {
            BuildLibrary();
            foreach (string name in new[] { "LocalBattleSession", "LocalLobby" })
            {
                string path = GameDefinitions.AssetRoot + "Prefabs/" + name + ".prefab";
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    Configure(root);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            AssetDatabase.SaveAssets();
        }

        internal static void Configure(GameObject root)
        {
            BattleAudioLibrary library = AssetDatabase.LoadAssetAtPath<BattleAudioLibrary>(GameDefinitions.BattleAudioPath);
            if (library == null)
            {
                BuildLibrary();
                library = AssetDatabase.LoadAssetAtPath<BattleAudioLibrary>(GameDefinitions.BattleAudioPath);
            }

            LocalSoundPlayer player = root.GetComponentInChildren<LocalSoundPlayer>(true);
            if (player == null)
            {
                GameObject sound = new GameObject("Sound player", typeof(LocalSoundPlayer));
                sound.transform.SetParent(root.transform, false);
                player = sound.GetComponent<LocalSoundPlayer>();
            }

            LocalPlaytestBuilder.Wire(player, ("library", library));
            BattleAudio battle = root.GetComponentInChildren<BattleAudio>(true);
            if (battle != null)
            {
                LocalPlaytestBuilder.Wire(battle, ("player", player));
                AudioSource legacy = battle.GetComponent<AudioSource>();
                if (legacy != null)
                {
                    Object.DestroyImmediate(legacy);
                }
            }

            foreach (Button button in root.GetComponentsInChildren<Button>(true))
            {
                LocalUiSoundButton sound = button.GetComponent<LocalUiSoundButton>();
                if (sound == null)
                {
                    sound = button.gameObject.AddComponent<LocalUiSoundButton>();
                }

                LocalPlaytestBuilder.Wire(sound, ("player", player));
            }

            Camera camera = root.GetComponentInChildren<Camera>(true);
            if (camera != null && root.GetComponentInChildren<AudioListener>(true) == null)
            {
                camera.gameObject.AddComponent<AudioListener>();
            }
        }

        private static void BuildLibrary()
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Tools/Audio/SfxManifest.json"));
            Manifest manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(path));
            BattleAudioLibrary library = AssetDatabase.LoadAssetAtPath<BattleAudioLibrary>(GameDefinitions.BattleAudioPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<BattleAudioLibrary>();
                AssetDatabase.CreateAsset(library, GameDefinitions.BattleAudioPath);
            }

            library.Sounds = manifest.Entries.Select(entry => new BattleSoundDefinition
            {
                Id = Enum.Parse<BattleSoundId>(entry.Id),
                Group = Enum.Parse<BattleSoundGroup>(entry.Group),
                Volume = entry.Volume,
                MinimumInterval = entry.MinimumInterval,
                Clips = entry.Paths.Select(ImportClip).ToArray()
            }).ToArray();
            EditorUtility.SetDirty(library);
        }

        private static AudioClip ImportClip(string path)
        {
            AssetDatabase.ImportAsset(path);
            AudioImporter importer = (AudioImporter)AssetImporter.GetAtPath(path);
            importer.forceToMono = true;
            importer.loadInBackground = false;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.preloadAudioData = true;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.PCM;
            settings.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate;
            settings.sampleRateOverride = 44100;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
    }
}
