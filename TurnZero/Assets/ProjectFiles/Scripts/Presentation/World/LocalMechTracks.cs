using System.Collections.Generic;
using UnityEngine;

namespace TurnZero
{
    public sealed class LocalMechTracks : MonoBehaviour
    {
        private LocalActorAnimation motion;
        private Renderer[] tracks;
        private MaterialPropertyBlock block;
        private Vector3 previous;
        private float offset;

        private void Awake()
        {
            motion = GetComponent<LocalActorAnimation>();
            block = new MaterialPropertyBlock();
            previous = transform.position;
            List<Renderer> found = new List<Renderer>();
            foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.sharedMaterial != null && renderer.sharedMaterial.name.Contains("Tracks"))
                {
                    found.Add(renderer);
                }
            }

            tracks = found.ToArray();
        }

        private void LateUpdate()
        {
            float distance = Vector3.Distance(previous, transform.position);
            previous = transform.position;
            if (motion.IsMoving && !motion.IsFrozen && !motion.IsDying)
            {
                offset = (offset + distance * 0.7f) % 1;
            }

            foreach (Renderer renderer in tracks)
            {
                renderer.GetPropertyBlock(block);
                block.SetVector("_BaseMap_ST", new Vector4(1, 1, 0, offset));
                renderer.SetPropertyBlock(block);
            }
        }
    }
}
