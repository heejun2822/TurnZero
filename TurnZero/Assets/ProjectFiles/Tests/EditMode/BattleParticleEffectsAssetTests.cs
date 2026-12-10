using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TurnZero.Tests
{
    public sealed class BattleParticleEffectsAssetTests
    {
        [Test]
        public void FiveMechProfilesUseAuthoredSyntyEffectsAndOnlyShadeHasNoSkillProjectile()
        {
            BattleConfiguration configuration = AssetDatabase.LoadAssetAtPath<BattleConfiguration>(GameDefinitions.BattleConfigurationPath);
            BattleEffectLibrary library = configuration.Effects;
            Assert.That(library, Is.Not.Null);
            Assert.That(library.Characters.Length, Is.EqualTo(GameDefinitions.CharactersPerTeam));
            for (int slot = 0; slot < library.Characters.Length; slot++)
            {
                CharacterBattleEffects profile = library.Characters[slot];
                Assert.That(profile.Movement, Is.Not.Null);
                Assert.That(profile.Muzzle, Is.Not.Null);
                Assert.That(profile.Projectile, Is.Not.Null);
                TrailRenderer trail = profile.Projectile.GetComponent<TrailRenderer>();
                Assert.That(trail, Is.Not.Null);
                Assert.That(trail.sharedMaterial.shader.name, Is.EqualTo("TurnZero/Observed Particle"));
                Assert.That(profile.Impact, Is.Not.Null);
                Assert.That(profile.SkillImpact, Is.Not.Null);
                Assert.That(profile.SkillProjectile == null, Is.EqualTo(slot == 1));
                Assert.That(profile.Death, Is.Not.Null);
                Assert.That(profile.Revive, Is.Not.Null);
            }

            Assert.That(library.Characters.Select(profile => profile.Projectile).Distinct().Count(), Is.EqualTo(5));
        }

        [Test]
        public void AuthoredParticlesHaveSupportedMaskedMaterialsAndBoundedLifetimesWithoutPhysicsOrLights()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { GameDefinitions.AssetRoot + "Prefabs/Effects" }))
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                ParticleSystem[] particles = prefab.GetComponentsInChildren<ParticleSystem>(true);
                Assert.That(particles.Length, Is.GreaterThan(0), prefab.name);
                foreach (ParticleSystem system in particles.Where(particle => particle.gameObject.activeSelf))
                {
                    Assert.That(system.main.useUnscaledTime, Is.True, prefab.name);
                    Assert.That(system.main.maxParticles, Is.LessThanOrEqualTo(256), prefab.name);
                    Assert.That(system.collision.enabled, Is.False, prefab.name);
                    Assert.That(system.subEmitters.enabled, Is.False, prefab.name);
                    ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();
                    if (renderer.renderMode == ParticleSystemRenderMode.None)
                    {
                        continue;
                    }

                    Assert.That(renderer.sharedMaterial, Is.Not.Null, prefab.name + "/" + system.name);
                    foreach (Material material in renderer.sharedMaterials.Where(material => material != null))
                    {
                        Assert.That(material.shader.name, Is.EqualTo("TurnZero/Observed Particle"), prefab.name);
                        Assert.That(material.shader.isSupported, Is.True, material.name);
                    }
                }

                Assert.That(prefab.GetComponentsInChildren<Light>(true).All(light => !light.enabled), Is.True, prefab.name);
            }

            Assert.That(ShaderUtil.ShaderHasError(Shader.Find("TurnZero/Observed Particle")), Is.False);
            Assert.That(ShaderUtil.ShaderHasError(Shader.Find("TurnZero/Readable Object")), Is.False);
        }
    }
}
