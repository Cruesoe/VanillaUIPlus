using UnityEngine;
using Verse;

namespace VanillaUIPlus;

// Marked so the lazily built textures' type initializes on the main thread.
[StaticConstructorOnStartup]
public static class DialTextures
{
    private static Texture2D? disc;
    private static Texture2D? rim;
    private static Texture2D? line;
    private static Texture2D? glow;

    /// <summary>A filled circle with a soft edge, tinted with GUI.color.</summary>
    public static Texture2D Disc => disc ??= Circle(256, 0f, 2f, 0f);

    /// <summary>The outline of a button-sized circle.</summary>
    public static Texture2D Rim => rim ??= Circle(256, 8f, 2f, 0f);

    /// <summary>A thin outline for the large ring guides.</summary>
    public static Texture2D Line => line ??= Circle(1024, 3f, 1.5f, 0f);

    /// <summary>A filled circle with a wide soft edge and a lighter middle, for the backdrop.</summary>
    public static Texture2D Glow => glow ??= Circle(512, 0f, 24f, 0.3f);

    // ring is the outline's width in pixels (0 fills it); centerFade dims the middle by that share.
    private static Texture2D Circle(int size, float ring, float feather, float centerFade)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.ARGB32, mipChain: true)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
#if RIMWORLD_1_6
        // 1.7 stubs hideFlags.
        texture.hideFlags = HideFlags.HideAndDontSave;
#endif
        float half = size / 2f;
        float outer = half - 1f;
        float inner = ring > 0f ? outer - ring : -1f;
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half));
                float alpha = Mathf.Clamp01((outer - distance) / feather);
                if (inner >= 0f)
                {
                    alpha *= Mathf.Clamp01((distance - inner) / Mathf.Min(feather, ring / 2f));
                }
                else if (centerFade > 0f)
                {
                    alpha *= 1f - centerFade * (1f - distance / outer);
                }

                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(updateMipmaps: true, makeNoLongerReadable: true);
        return texture;
    }
}
