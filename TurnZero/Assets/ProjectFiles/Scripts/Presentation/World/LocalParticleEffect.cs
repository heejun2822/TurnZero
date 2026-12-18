using System.Collections.Generic;
using UnityEngine;

namespace TurnZero
{
    // Owns one cosmetic instance, including its lifetime and tile visibility mask.
    public sealed class LocalParticleEffect : MonoBehaviour
    {
        private ParticleSystem[] systems;
        private HashSet<GridCell> cells;
        private LocalFieldMap map;
        private BattleSession session;
        private Transform follow;
        private Vector3 offset;
        private float remaining;
        private Texture2D mask;
        private MaterialPropertyBlock properties;

        public static LocalParticleEffect Spawn(
            GameObject prefab, Transform parent, Vector3 position, LocalFieldMap map,
            BattleSession session, IEnumerable<GridCell> visibleCells, float seconds)
        {
            if (prefab == null)
            {
                return null;
            }

            GameObject instance = Instantiate(prefab, position, Quaternion.identity, parent);
            return Attach(instance, map, session, visibleCells, seconds);
        }

        internal static LocalParticleEffect Attach(
            GameObject instance, LocalFieldMap map, BattleSession session,
            IEnumerable<GridCell> visibleCells, float seconds)
        {
            LocalParticleEffect effect = instance.AddComponent<LocalParticleEffect>();
            effect.systems = instance.GetComponentsInChildren<ParticleSystem>(true);
            effect.map = map;
            effect.session = session;
            effect.remaining = seconds < 0 ? -1 : Time.unscaledTime + seconds;
            effect.SetCells(visibleCells);

            foreach (ParticleSystem system in effect.systems)
            {
                if (!system.gameObject.activeInHierarchy)
                {
                    continue;
                }

                ParticleSystem.MainModule main = system.main;
                main.useUnscaledTime = true;
                system.Play(false);
            }

            return effect;
        }

        public void SetCells(IEnumerable<GridCell> visibleCells)
        {
            HashSet<GridCell> next = visibleCells == null ? null : new HashSet<GridCell>(visibleCells);
            if (cells != null && next != null && cells.SetEquals(next))
            {
                return;
            }

            cells = next;
            if (map == null || session == null || cells == null)
            {
                return;
            }

            int width = session.Rules.Width;
            int height = session.Rules.Height;
            if (mask == null)
            {
                mask = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
                mask.name = "Effect cell visibility";
                mask.filterMode = FilterMode.Point;
                mask.wrapMode = TextureWrapMode.Clamp;
                properties = new MaterialPropertyBlock();
            }

            Color32[] pixels = new Color32[width * height];
            foreach (GridCell cell in cells)
            {
                if (session.Rules.Contains(cell))
                {
                    pixels[cell.Y * width + cell.X] = new Color32(255, 255, 255, 255);
                }
            }

            // Clip actual pixels without erasing visible fragments of particles centred outside the mask.
            mask.SetPixels32(pixels);
            mask.Apply(false, false);
            Vector3 origin = map.Position(new GridCell(0, 0)) - new Vector3(map.Spacing, 0, map.Spacing) * 0.5f;
            foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
            {
                renderer.GetPropertyBlock(properties);
                properties.SetTexture("_VisibilityMask", mask);
                properties.SetFloat("_MaskEnabled", 1);
                properties.SetVector("_MaskOriginSize", new Vector4(origin.x, origin.z, width * map.Spacing, height * map.Spacing));
                renderer.SetPropertyBlock(properties);
            }
        }

        public void Follow(Transform target, Vector3 localOffset)
        {
            follow = target;
            offset = localOffset;
        }

        public void Remove()
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        internal void ExpireAfter(float seconds)
        {
            remaining = Time.unscaledTime + seconds;
        }

        private void LateUpdate()
        {
            if (session != null && session.IsFastForwarding && remaining >= 0)
            {
                Remove();
                return;
            }

            if (follow != null)
            {
                transform.position = follow.position + offset;
            }

            if (remaining >= 0)
            {
                if (Time.unscaledTime >= remaining)
                {
                    Remove();
                    return;
                }
            }
        }

        private void OnDestroy()
        {
            if (mask != null)
            {
                Destroy(mask);
            }
        }
    }
}
