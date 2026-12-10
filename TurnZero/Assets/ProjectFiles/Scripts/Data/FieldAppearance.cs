using System;
using UnityEngine;

namespace TurnZero
{
    [Serializable]
    public sealed class FieldAppearance
    {
        public Mesh Deck;
        public Mesh NeutralDeck;
        public GameObject Wall;
        public GameObject LowObstacle;
        public GameObject Backdrop;
        public GameObject PortalEntranceEffect;
        public GameObject PortalExitEffect;
    }
}
