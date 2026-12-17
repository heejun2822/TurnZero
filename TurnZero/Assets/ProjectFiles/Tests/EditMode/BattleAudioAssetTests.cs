using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TurnZero.Tests
{
    public sealed class BattleAudioAssetTests
    {
        [Test]
        public void EverySoundHasShortMonoGameCopiesAndBoundedLevels()
        {
            BattleAudioLibrary library = AssetDatabase.LoadAssetAtPath<BattleAudioLibrary>(GameDefinitions.BattleAudioPath);
            Assert.That(library, Is.Not.Null);
            Assert.That(library.Sounds.Select(sound => sound.Id), Is.EquivalentTo(Enum.GetValues(typeof(BattleSoundId))));
            foreach (BattleSoundDefinition sound in library.Sounds)
            {
                Assert.That(sound.Clips, Is.Not.Empty);
                Assert.That(sound.Volume, Is.InRange(0.01f, 0.5f));
                foreach (AudioClip clip in sound.Clips)
                {
                    Assert.That(clip, Is.Not.Null);
                    Assert.That(AssetDatabase.GetAssetPath(clip), Does.StartWith(GameDefinitions.AssetRoot + "Art/Audio/Sfx/"));
                    Assert.That(clip.channels, Is.EqualTo(1));
                    Assert.That(clip.length, Is.InRange(0.03f, 1.61f));
                    AudioImporter importer = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip));
                    Assert.That(importer.defaultSampleSettings.loadType, Is.EqualTo(AudioClipLoadType.DecompressOnLoad));
                    Assert.That(importer.defaultSampleSettings.compressionFormat, Is.EqualTo(AudioCompressionFormat.PCM));
                    float[] samples = new float[clip.samples];
                    Assert.That(clip.GetData(samples, 0), Is.True);
                    Assert.That(samples.All(sample => !float.IsNaN(sample) && !float.IsInfinity(sample) && Mathf.Abs(sample) <= 0.73f), Is.True);
                }
            }
        }

        [Test]
        public void BothRootsHaveOnePlayerListenerAndEveryButtonUsesItsOwnScenePlayer()
        {
            foreach (string name in new[] { "LocalLobby", "LocalBattleSession" })
            {
                GameObject root = AssetDatabase.LoadAssetAtPath<GameObject>(GameDefinitions.AssetRoot + "Prefabs/" + name + ".prefab");
                LocalSoundPlayer[] players = root.GetComponentsInChildren<LocalSoundPlayer>(true);
                Assert.That(players.Length, Is.EqualTo(1));
                Assert.That(players[0].Library, Is.Not.Null);
                Assert.That(root.GetComponentsInChildren<AudioListener>(true).Length, Is.EqualTo(1));
                foreach (Button button in root.GetComponentsInChildren<Button>(true))
                {
                    LocalUiSoundButton sound = button.GetComponent<LocalUiSoundButton>();
                    Assert.That(sound, Is.Not.Null, button.name);
                    Assert.That(new SerializedObject(sound).FindProperty("player").objectReferenceValue, Is.SameAs(players[0]));
                }
            }
        }
    }
}
