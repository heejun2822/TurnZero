using System;
using UnityEngine;

namespace TurnZero
{
    [Serializable]
    public sealed class FieldAppearance
    {
        public Mesh Deck;
        public Mesh NeutralDeck;
        public Material DeckMaterial;
        public bool ContinuousGround;
        public GameObject Wall;
        public GameObject LowObstacle;
        public GameObject Backdrop;
        public bool UsePaintedModels = true;
        public GameObject BaseModel;
        public GameObject Item;
        public GameObject PortalEntrance;
        public GameObject PortalExit;
        public GameObject Beacon;
        public GameObject PortalEntranceEffect;
        public GameObject PortalExitEffect;
    }
}
