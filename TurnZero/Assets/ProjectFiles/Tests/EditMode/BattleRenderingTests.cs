using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TurnZero.Tests
{
    public sealed class BattleRenderingTests
    {
        [Test]
        public void CyberpunkDeckRetainsTheSourcePackedSurfaceAndNormalMaps()
        {
            BattleConfiguration configuration = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath);
            Material deck = configuration.Fields[0].Appearance.DeckMaterial;
            Material source = AssetDatabase.LoadAssetAtPath<Material>(
                GameDefinitions.CyberpunkArtRoot + "URPSource/Materials/Instances/M_Concrete_02.mat");

            Assert.That(deck.GetTexture("_ArmMap"), Is.Not.Null);
            Assert.That(deck.GetTexture("_ArmMap"), Is.EqualTo(source.GetTexture("_ARM")));
            Assert.That(deck.GetTexture("_BumpMap"), Is.EqualTo(source.GetTexture("_NormalMap")));
            Assert.That(deck.IsKeywordEnabled("_ARM_MAP"), Is.True);
            Assert.That(deck.GetFloat("_Roughness"), Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void StudioReflectionHasFinitePixelsAndCompleteMipLevels()
        {
            Cubemap reflection = AssetDatabase.LoadAssetAtPath<Cubemap>(
                GameDefinitions.AssetRoot + "Settings/BattleStudioReflection.asset");
            Assert.That(reflection, Is.Not.Null);
            Assert.That(reflection.mipmapCount, Is.EqualTo(Mathf.FloorToInt(Mathf.Log(reflection.width, 2)) + 1));

            for (int face = 0; face < 6; face++)
            {
                foreach (Color pixel in reflection.GetPixels((CubemapFace)face))
                {
                    Assert.That(float.IsNaN(pixel.r) || float.IsInfinity(pixel.r), Is.False);
                    Assert.That(float.IsNaN(pixel.g) || float.IsInfinity(pixel.g), Is.False);
                    Assert.That(float.IsNaN(pixel.b) || float.IsInfinity(pixel.b), Is.False);
                }
            }
        }
    }
}
