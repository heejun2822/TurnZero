using TMPro;
using UnityEngine;

namespace TurnZero
{
    public sealed class LocalWorldMarkerView : MonoBehaviour
    {
        [SerializeField]
        private TMP_Text label;
        [SerializeField]
        private Renderer[] shells;
        [SerializeField]
        private Renderer[] signals;
        [SerializeField]
        private GameObject readyEffect;
        [SerializeField]
        private Renderer contactShadow;
        private MaterialPropertyBlock block;
        private Color[] colors;
        private Color[] emissions;

        public void Render(string text, Color color, bool ready, bool observed, Camera camera)
        {
            if (block == null)
            {
                block = new MaterialPropertyBlock();
                colors = new Color[shells.Length];
                emissions = new Color[shells.Length];
                for (int i = 0; i < shells.Length; i++)
                {
                    Material material = shells[i].sharedMaterial;
                    colors[i] = material.GetColor("_BaseColor");
                    emissions[i] = material.HasProperty("_EmissionColor") ? material.GetColor("_EmissionColor") : Color.black;
                }
            }

            label.text = text;
            label.transform.rotation = camera.transform.rotation;
            label.color = observed ? Color.white : new Color(0.55f, 0.62f, 0.67f);
            for (int i = 0; i < shells.Length; i++)
            {
                block.Clear();
                block.SetColor("_BaseColor", observed ? colors[i] : colors[i] * 0.42f);
                block.SetColor("_EmissionColor", observed ? emissions[i] : Color.black);
                block.SetFloat("_Readability", observed ? 1 : 0);
                shells[i].SetPropertyBlock(block);
            }

            foreach (Renderer signal in signals)
            {
                Color tint = observed ? color * (ready ? 1 : 0.35f) : new Color(0.22f, 0.27f, 0.31f);
                tint.a = signal.sharedMaterial.GetColor("_BaseColor").a;
                block.Clear();
                block.SetColor("_BaseColor", tint);
                signal.SetPropertyBlock(block);
            }

            readyEffect.SetActive(ready && observed);
            if (contactShadow != null)
            {
                contactShadow.gameObject.SetActive(observed);
            }
        }
    }
}
