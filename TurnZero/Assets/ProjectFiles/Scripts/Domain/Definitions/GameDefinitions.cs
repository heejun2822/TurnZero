namespace TurnZero
{
    public static class GameDefinitions
    {
        public const string LanguagePreference = "TurnZero.Language";
        public const int PlanningWarningSeconds = 10;
        // Fixed match structure; editable balance values remain in GameRules and data assets.
        public const int PlayerCount = 2;
        public const int CharactersPerTeam = 5;
        public const int EquipmentDeckSlots = 5;
        public const int CooldownActionCount = 4;
        public const int FirstBaseId = 101;
        public const int FirstDynamicEntityId = 201;
        public const int DefaultFieldWidth = 20;
        public const int DefaultHomeHeight = 12;
        public const int DefaultNeutralHeight = 6;

        public const int RevivePhase = 0;
        public const int FirstActionPhase = 1;
        public const int LastActionPhase = 4;
        public const int TurnWrapPhase = LastActionPhase + 1;
        public const int CraftMaterialSpawnPeriod = 5;
        public const string BotVersion = "local-bot-2";
        public const string ActorIdleState = "Idle";
        public const string ActorMoveState = "Move";
        public const string ActorAttackState = "Attack";
        public const string ActorDeathState = "Death";
        public const string ActorReviveState = "Revive";

        // Shared immutable status definitions.
        public static readonly StatusEffectDefinition Stealth = new StatusEffectDefinition(StatusEffectKind.Stealth, "SE-01", 0, 2);
        public static readonly StatusEffectDefinition Root = new StatusEffectDefinition(StatusEffectKind.Root, "SE-02", 1, 1);

        // Project asset identifiers are strings and have no Unity API dependency.
        public const string AssetRoot = "Assets/ProjectFiles/";
        public const string LocalBattleScenePath = AssetRoot + "Scenes/LocalBattle.unity";
        public const string LocalLobbyScenePath = AssetRoot + "Scenes/LocalLobby.unity";
        public const string BattleConfigurationPath = AssetRoot + "Data/LocalBattleConfiguration.asset";
        public const string CyberpunkFieldPath = AssetRoot + "Data/Fields/Field-Cyberpunk.asset";
        public const string CyberpunkArtRoot = AssetRoot + "Art/CyberpunkCity/";
        public const string FoundryFieldPath = AssetRoot + "Data/Fields/Field-RelayFoundry.asset";
        public const string FoundryArtRoot = AssetRoot + "Art/RelayFoundry/";
        public const string FoundryPalettePath = FoundryArtRoot + "FoundryPalette.prefab";
        public const string MechWorldArtRoot = AssetRoot + "Art/MechWorld/";
        public const string MechWorldDataRoot = AssetRoot + "Data/MechWorld/";
        public const string FieldPalettePath = AssetRoot + "Prefabs/World/FieldPalette.prefab";
        public const string FieldBrushPath = AssetRoot + "Data/GameObjectBrush.asset";
        public const string ItemPrefabPath = AssetRoot + "Prefabs/World/Craftmaterial.prefab";
        public const string PortalEntrancePrefabPath = AssetRoot + "Prefabs/World/PortalEntrance.prefab";
        public const string PortalExitPrefabPath = AssetRoot + "Prefabs/World/PortalExit.prefab";
        public const string BeaconPrefabPath = AssetRoot + "Prefabs/World/VisionBeacon.prefab";
        public const string ProjectilePrefabPath = AssetRoot + "Prefabs/World/Projectile.prefab";
        public const string BattleEffectsPath = AssetRoot + "Data/BattleEffects.asset";
        public const string BattleAudioPath = AssetRoot + "Data/BattleAudio.asset";
        public const string FieldIndicatorMaterialPath = AssetRoot + "Art/Materials/Field indicators.mat";
        public const string FieldIndicatorQuadPath = AssetRoot + "Art/Meshes/Field indicator quad.asset";
        public const string SyntyEffectsPrefabRoot = "Assets/External/Synty/PolygonParticleFX/Prefabs/";
        public const string SyntyCityPrefabRoot = "Assets/External/Synty/PolygonSciFiCity/Prefabs/";
        public const string MechSpiderPrefabRoot = "Assets/External/Mech_Constructor_Spiders/Prefabs/";
    }

    // Explicit values preserve existing serialized enums and action indexes.
    public enum BattlePhase
    {
        Setup = 0,
        BasePlacement = 1,
        UnitPlacement = 2,
        TurnStart = 3,
        Planning = 4,
        Resolving = 5,
        Finished = 6
    }
    public enum HudIcon
    {
        AP,
        Phase,
        Cooldown,
        Damage,
        Range,
        Area,
        Move,
        Attack,
        Skill,
        Equipment,
        Craft,
        Wait,
        Material,
        Base,
        Health,
        Close
    }

    public enum LocalBattleMode
    {
        TwoPlayers = 0,
        HumanVsBot = 1
    }
    public enum BattleAction
    {
        Move = 0,
        Attack = 1,
        Skill = 2,
        Equipment = 3,
        Wait = 4,
        Revive = 5
    }
    public enum BattleWinner
    {
        None = 0,
        PlayerOne = 1,
        PlayerTwo = 2,
        Draw = 3
    }
    public enum SkillEffect
    {
        Damage = 0,
        StealthMove = 1,
        BurningGround = 2,
        RootDamage = 3,
        Precision = 4
    }
    public enum EquipmentEffect
    {
        Portal = 0,
        Swap = 1,
        Beacon = 2
    }
    public enum StructureKind
    {
        PortalEntrance = 0,
        PortalExit = 1,
        Beacon = 2
    }
    public enum TerrainKind
    {
        Ground,
        LowObstacle,
        Wall
    }

    // Values match the procedural field-indicator shader modes.
    public enum FieldIndicatorKind
    {
        Range = 0,
        Effect = 1,
        Placement = 2,
        Reserved = 3,
        Selected = 4,
        Target = 5,
        Track = 6,
        Stroke = 7
    }

    public enum Sight
    {
        Unknown = 0,
        Explored = 1,
        Visible = 2
    }
    public enum CueKind
    {
        Move = 0,
        Attack = 1,
        Skill = 2,
        Structure = 3,
        Revive = 4,
        Portal = 5,
        Swap = 6,
        Reward = 7
    }
    public enum StatusEffectKind
    {
        Stealth = 0,
        Root = 1
    }

    public enum BattleSoundGroup
    {
        UI,
        System,
        Movement,
        Action,
        Impact
    }

    public enum BattleSoundId
    {
        Click, Select, Confirm, Cancel, Error,
        TurnStart, PhaseStart, Warning, Victory, Defeat,
        Pickup, Craft, Deploy, Complete, Destroy, Revive, Portal, Swap, Impact, FireImpact,
        VanguardMove, ShadeMove, PyreMove, BinderMove, DeadeyeMove,
        VanguardAttack, ShadeAttack, PyreAttack, BinderAttack, DeadeyeAttack,
        VanguardSkill, ShadeSkill, PyreSkill, BinderSkill, DeadeyeSkill,
        Countdown
    }
}
