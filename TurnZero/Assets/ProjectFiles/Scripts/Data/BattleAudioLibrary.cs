using UnityEngine;

namespace TurnZero
{
    [CreateAssetMenu(menuName = "TurnZero/Battle audio")]
    public sealed class BattleAudioLibrary : ScriptableObject
    {
        public BattleSoundDefinition[] Sounds;

        public BattleSoundDefinition Find(BattleSoundId id)
        {
            foreach (BattleSoundDefinition sound in Sounds)
            {
                if (sound.Id == id)
                {
                    return sound;
                }
            }

            return null;
        }
    }
}
