using System.Collections.Generic;
using UnityEngine;

namespace TurnZero
{
    // Plays bounded 2D voices without touching simulation randomness or listener volume.
    [DefaultExecutionOrder(-100)]
    public sealed class LocalSoundPlayer : MonoBehaviour
    {
        [SerializeField]
        private BattleAudioLibrary library;
        private readonly List<AudioSource> voices = new List<AudioSource>();
        private readonly List<BattleSoundGroup> groups = new List<BattleSoundGroup>();
        private readonly List<float> ends = new List<float>();
        private readonly List<float> gains = new List<float>();
        private readonly Dictionary<BattleSoundId, float> lastPlayed = new Dictionary<BattleSoundId, float>();
        private readonly Dictionary<BattleSoundId, int> variants = new Dictionary<BattleSoundId, int>();
        private float lastMovement = float.NegativeInfinity;
        private float duckUntil;
        private int meaningfulUiFrame = -1;
        private bool pendingClick;

        public BattleAudioLibrary Library => library;

        private void Awake()
        {
            for (int index = 0; index < 10; index++)
            {
                GameObject voice = new GameObject("SFX voice " + (index + 1));
                voice.transform.SetParent(transform, false);
                AudioSource source = voice.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0;
                source.dopplerLevel = 0;
                source.loop = false;
                voices.Add(source);
                groups.Add(BattleSoundGroup.UI);
                ends.Add(0);
                gains.Add(0);
            }
        }

        public void RequestClick()
        {
            pendingClick = true;
        }

        private void LateUpdate()
        {
            if (pendingClick && meaningfulUiFrame != Time.frameCount)
            {
                Play(BattleSoundId.Click);
            }

            pendingClick = false;
            for (int index = 0; index < voices.Count; index++)
            {
                voices[index].volume = gains[index] *
                    (Time.unscaledTime < duckUntil && groups[index] != BattleSoundGroup.UI &&
                    groups[index] != BattleSoundGroup.System ? 0.55f : 1);
                if (ends[index] <= Time.unscaledTime && voices[index].clip != null)
                {
                    voices[index].Stop();
                    voices[index].clip = null;
                }
            }
        }

        public bool Play(BattleSoundId id, float pan = 0)
        {
            BattleSoundDefinition sound = library == null ? null : library.Find(id);
            if (!isActiveAndEnabled || sound == null || sound.Clips == null || sound.Clips.Length == 0)
            {
                return false;
            }

            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(id, out float last) && now - last < sound.MinimumInterval)
            {
                return false;
            }

            if (sound.Group == BattleSoundGroup.Movement && now - lastMovement < 0.12f)
            {
                return false;
            }

            int active = 0;
            int free = -1;
            int replace = -1;
            for (int index = 0; index < voices.Count; index++)
            {
                if (ends[index] <= now)
                {
                    if (free < 0)
                    {
                        free = index;
                    }
                }
                else if (groups[index] == sound.Group)
                {
                    active++;
                    replace = index;
                }
            }

            int cap = sound.Group == BattleSoundGroup.Action ? 3 :
                sound.Group == BattleSoundGroup.UI || sound.Group == BattleSoundGroup.Impact ? 2 : 1;
            if (sound.Group == BattleSoundGroup.System && active >= cap)
            {
                free = replace;
                active = 0;
                voices[free].Stop();
            }

            if (active >= cap || free < 0)
            {
                return false;
            }

            variants.TryGetValue(id, out int variant);
            AudioClip clip = sound.Clips[variant % sound.Clips.Length];
            if (clip == null)
            {
                return false;
            }

            variants[id] = variant + 1;
            lastPlayed[id] = now;
            if (sound.Group == BattleSoundGroup.Movement)
            {
                lastMovement = now;
            }

            if (sound.Group == BattleSoundGroup.UI || sound.Group == BattleSoundGroup.System)
            {
                meaningfulUiFrame = Time.frameCount;
            }

            if (sound.Group == BattleSoundGroup.System)
            {
                duckUntil = now + 0.45f;
            }

            AudioSource source = voices[free];
            source.clip = clip;
            source.pitch = sound.Group == BattleSoundGroup.Movement || sound.Group == BattleSoundGroup.Action
                ? 0.98f + variant % 3 * 0.02f : 1;
            source.panStereo = Mathf.Clamp(pan, -0.25f, 0.25f);
            gains[free] = sound.Volume * 0.7f;
            source.volume = sound.Volume * 0.7f *
                (now < duckUntil && sound.Group != BattleSoundGroup.UI && sound.Group != BattleSoundGroup.System ? 0.55f : 1);
            source.priority = sound.Group == BattleSoundGroup.System ? 32 :
                sound.Group == BattleSoundGroup.UI ? 48 : sound.Group == BattleSoundGroup.Movement ? 180 : 96;
            groups[free] = sound.Group;
            ends[free] = now + clip.length / source.pitch;
            source.Play();
            return true;
        }

        public void StopAll()
        {
            for (int index = 0; index < voices.Count; index++)
            {
                voices[index].Stop();
                voices[index].clip = null;
                ends[index] = 0;
            }

            pendingClick = false;
            lastPlayed.Clear();
            lastMovement = float.NegativeInfinity;
            duckUntil = 0;
        }

        private void OnDisable()
        {
            StopAll();
        }
    }
}
