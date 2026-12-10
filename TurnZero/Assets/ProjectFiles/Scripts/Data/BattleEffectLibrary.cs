using UnityEngine;

namespace TurnZero
{
    [CreateAssetMenu(menuName = "TurnZero/Battle effects")]
    public sealed class BattleEffectLibrary : ScriptableObject
    {
        public CharacterBattleEffects[] Characters;
        public GameObject GenericImpact;
        public GameObject MetalHit;
        public GameObject FireTile;
        public GameObject FirePulse;
        public GameObject RootPending;
        public GameObject RootActive;
        public GameObject Stealth;
        public GameObject PortalBuilding;
        public GameObject PortalEntrance;
        public GameObject PortalExit;
        public GameObject StructureComplete;
        public GameObject StructureDeath;
        public GameObject TeleportDeparture;
        public GameObject TeleportArrival;
        public GameObject Beacon;
        public GameObject BaseIdle;
        public GameObject BaseDeath;
        public GameObject ItemIdle;
        public GameObject ItemSpawn;
        public GameObject ItemPickup;
        public GameObject EquipmentCraft;
    }
}
