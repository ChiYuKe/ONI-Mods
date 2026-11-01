using UnityEngine;

namespace StorageNetwork.UI
{
    // Own the nine-slice background instead of depending on Unity UI sprites
    // happening to be loaded by another screen and present in the game's catalog.
    internal static class StorageNetworkOrderCardSprites
    {
        private static Sprite roundedPanel;
        private static Texture2D roundedTexture;

        internal static Sprite GetRoundedPanel()
        {
            if (roundedPanel != null) return roundedPanel;

            const int size = 32;
            const float radius = 4f;
            const float halfSize = size * 0.5f;
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // One transparent pixel of padding keeps the sliced corners
                    // smooth with bilinear filtering; the center remains opaque.
                    float qx = Mathf.Abs(x + 0.5f - halfSize) - (halfSize - 1f - radius);
                    float qy = Mathf.Abs(y + 0.5f - halfSize) - (halfSize - 1f - radius);
                    float dx = Mathf.Max(qx, 0f);
                    float dy = Mathf.Max(qy, 0f);
                    float distance = Mathf.Sqrt(dx * dx + dy * dy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                    float alpha = Mathf.Clamp01(0.5f - distance);
                    float shade = Mathf.Lerp(1f, 0.72f, Mathf.Clamp01(distance + 1.5f));
                    pixels[y * size + x] = new Color(shade, shade, shade, alpha);
                }
            }

            roundedTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "StorageNetworkOrderRoundedTexture",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            roundedTexture.SetPixels32(pixels);
            roundedTexture.Apply(false, true);
            roundedPanel = Sprite.Create(roundedTexture, new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f), 100f, 0U, SpriteMeshType.FullRect, new Vector4(6f, 6f, 6f, 6f));
            roundedPanel.name = "StorageNetworkOrderRoundedPanel";
            roundedPanel.hideFlags = HideFlags.HideAndDontSave;
            return roundedPanel;
        }

        internal static void Reset()
        {
            if (roundedPanel != null) Object.Destroy(roundedPanel);
            if (roundedTexture != null) Object.Destroy(roundedTexture);
            roundedPanel = null;
            roundedTexture = null;
        }
    }
}
