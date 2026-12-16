using System;
using TMPro;
using UnityEngine;

namespace TurnZero
{
    [CreateAssetMenu(menuName = "TurnZero/Battle configuration")]
    public sealed class BattleConfiguration : ScriptableObject
    {
        [Header("Content — order defines the five roster slots")]
        public CharacterDefinition[] Characters;
        public EquipmentDefinition[] Equipment;
        public FieldDefinition[] Fields;
        public GameObject BaseModel;
        public BattleEffectLibrary Effects;
        [Header("Match")]
        public int BaseHealth = 30;
        [Header("Match")]
        public int BaseVision = 3;
        [Header("Match")]
        public int CharacterVision = 2;
        public int TurnIncome = 10;
        public int MaximumAP = 25;
        public int KillReward = 4;
        public int ReviveCost = 15;
        public int MinimumReviveCost = 10;
        public int InitialCraftMaterials = 2;
        public float TurnStartSeconds = 2;
        public float PlanningSeconds = 30;
        public int RandomSeed = 2471;
        public LocalBattleMode DefaultMode = LocalBattleMode.TwoPlayers;
        [Header("Presentation and camera")]
        public TMP_FontAsset DamageNumberFont;
        public float MoveSeconds = 0.45f;
        public float MoveStepGapSeconds = 0.2f;
        public float ActionSeconds = 1.6f;
        public float PhaseIntroSeconds = 1.1f;
        public float ActionLeadSeconds = 0.5f;
        public float ResultHoldSeconds = 0.9f;
        public float HitShakeSeconds = 0.25f;
        public float HitShakeStrength = 0.18f;
        public float CameraPitch = 56;
        public float MinimumZoom = 0.18f;
        public float MaximumZoom = 0.36f;
        public float InitialZoom = 0.36f;
        public float ZoomSensitivity = 2.4f;
        public float MovementCameraMaximumDistanceRatio = 0.72f;
        [TextArea(6, 16)]
        public string LocalProfileNotes;

        public GameRules CreateRules(int mapIndex = 0)
        {
            if (Fields == null || mapIndex < 0 || mapIndex >= Fields.Length || Fields[mapIndex] == null)
            {
                throw new InvalidOperationException("Assign a battlefield definition.");
            }

            FieldDefinition field = Fields[mapIndex];
            GameRules rules = new GameRules
            {
                Width = field.Width,
                HomeHeight = field.HomeHeight,
                NeutralHeight = field.NeutralHeight,
                BaseHealth = BaseHealth,
                BaseVision = BaseVision,
                UnitVision = CharacterVision,
                TurnIncome = TurnIncome,
                MaximumAP = MaximumAP,
                KillReward = KillReward,
                ReviveCost = ReviveCost,
                MinimumReviveCost = MinimumReviveCost,
                InitialMaterials = InitialCraftMaterials,
                TurnStartSeconds = TurnStartSeconds,
                PlanningSeconds = PlanningSeconds,
                Seed = RandomSeed,
                Characters = Array.ConvertAll(Characters ?? Array.Empty<CharacterDefinition>(), c => c == null ? null : c.Values?.Copy()),
                Equipment = Array.ConvertAll(Equipment ?? Array.Empty<EquipmentDefinition>(), e => e == null ? null : e.Values?.Copy())
            };

            field.ApplyTerrain(rules);
            rules.Validate();

            foreach (FieldDefinition preset in Fields)
            {
                if (preset == null ||
                    preset.Width != rules.Width ||
                    preset.HomeHeight != rules.HomeHeight ||
                    preset.NeutralHeight != rules.NeutralHeight ||
                    preset.TileSpacing <= 0 || !Mathf.Approximately(preset.TileSpacing, field.TileSpacing))
                {
                    throw new InvalidOperationException("Field presets must share valid board dimensions and tile spacing.");
                }
            }

            if (MoveSeconds < 0 ||
                MoveStepGapSeconds < 0 ||
                ActionSeconds < 0 ||
                PhaseIntroSeconds < 0 ||
                ActionLeadSeconds < 0 ||
                ResultHoldSeconds < 0 ||
                HitShakeSeconds < 0 ||
                HitShakeStrength < 0 ||
                MinimumZoom <= 0 ||
                MaximumZoom < MinimumZoom ||
                InitialZoom < MinimumZoom ||
                InitialZoom > MaximumZoom ||
                ZoomSensitivity <= 0 ||
                !(MovementCameraMaximumDistanceRatio >= 0.45f && MovementCameraMaximumDistanceRatio <= 1) ||
                CameraPitch < 20 ||
                CameraPitch > 85)
            {
                throw new InvalidOperationException("Invalid battle presentation settings.");
            }

            return rules;
        }

    }
}
