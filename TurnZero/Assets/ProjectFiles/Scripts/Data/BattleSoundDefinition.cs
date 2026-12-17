using System;
using UnityEngine;

namespace TurnZero
{
    [Serializable]
    public sealed class BattleSoundDefinition
    {
        public BattleSoundId Id;
        public BattleSoundGroup Group;
        public AudioClip[] Clips;
        [Range(0, 1)]
        public float Volume = 0.35f;
        public float MinimumInterval = 0.1f;
    }
}
