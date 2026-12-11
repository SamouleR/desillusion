using System;
using UnityEngine;

/// <summary>Weathered ochre animal and hand marks on the rear rock wall.</summary>
public class PrehistoireMural : MonoBehaviour
{
    const int Width = 768;
    const int Height = 384;
    Texture2D painting;
    Material pigment;
    Color32[] pixels;
    System.Random random;

    void Start()
    {
        pixels = new Color32[Width * Height];
        random = new System.Random(42951);
        Bison(360, 178, 1f);
        Bison(585, 240, .45f);
        Hand(119, 180, 1f);
        Hand(668, 145, .72f);
        painting = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
        painting.name = "Pigments ocre sur roche";
        painting.SetPixels32(pixels);
        painting.Apply(false, true);
        painting.wrapMode = TextureWrapMode.Clamp;

        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) return;
        pigment = new Material(shader) { name = "Peinture pariétale - runtime" };
        pigment.SetTexture("_BaseMap", painting);
        pigment.SetColor("_BaseColor", Color.white);
        pigment.SetFloat("_Surface", 1f);
        pigment.SetFloat("_Blend", 0f);
        pigment.SetFloat("_SrcBlend", 5f);
        pigment.SetFloat("_DstBlend", 10f);
        pigment.SetFloat("_ZWrite", 0f);
        pigment.SetFloat("_Cull", 0f);
        pigment.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        pigment.renderQueue = 3000;
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "Bisons et mains peints à l'ocre";
        quad.transform.SetParent(transform);
        quad.transform.position = new Vector3(.1f, 1.73f, 6.05f);
        quad.transform.localScale = new Vector3(4.5f, 2.25f, 1f);
        quad.GetComponent<Renderer>().sharedMaterial = pigment;
        quad.GetComponent<Collider>().enabled = false;
    }

    void Bison(int x, int y, float scale)
    {
        Ellipse(x, y, 132f * scale, 55f * scale);
        Ellipse(x - (int)(28 * scale), y + (int)(37 * scale), 65f * scale, 48f * scale);
        Ellipse(x + (int)(115 * scale), y + (int)(14 * scale), 46f * scale, 40f * scale);
        for (int i = 0; i < 4; i++)
        {
            int legX = x + (int)((i - 1.5f) * 55f * scale);
            Stroke(legX, y - (int)(30 * scale), legX - (int)(6 * scale), y - (int)(110 * scale), 11f * scale);
        }
        Stroke(x + (int)(127 * scale), y + (int)(41 * scale),
            x + (int)(145 * scale), y + (int)(80 * scale), 9f * scale);
        Stroke(x + (int)(140 * scale), y + (int)(45 * scale),
            x + (int)(168 * scale), y + (int)(74 * scale), 7f * scale);
        Stroke(x - (int)(128 * scale), y + (int)(4 * scale),
            x - (int)(160 * scale), y - (int)(34 * scale), 7f * scale);
    }

    void Hand(int x, int y, float scale)
    {
        Ellipse(x, y, 24f * scale, 35f * scale);
        for (int i = 0; i < 5; i++)
        {
            float spread = i - 2f;
            int baseX = x + (int)(spread * 10f * scale);
            Stroke(baseX, y + (int)(23 * scale), baseX + (int)(spread * 7f * scale),
                y + (int)((74f - Mathf.Abs(spread) * 8f) * scale), 6f * scale);
        }
    }

    void Stroke(int x0, int y0, int x1, int y1, float radius)
    {
        int steps = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)) / 2f);
        for (int i = 0; i <= steps; i++)
        {
            float t = steps == 0 ? 0f : (float)i / steps;
            Ellipse(Mathf.RoundToInt(Mathf.Lerp(x0, x1, t)),
                Mathf.RoundToInt(Mathf.Lerp(y0, y1, t)), radius, radius);
        }
    }

    void Ellipse(int x, int y, float rx, float ry)
    {
        if (rx < 1f || ry < 1f) return;
        for (int py = Mathf.Max(0, Mathf.FloorToInt(y - ry)); py <= Mathf.Min(Height - 1, y + ry); py++)
            for (int px = Mathf.Max(0, Mathf.FloorToInt(x - rx)); px <= Mathf.Min(Width - 1, x + rx); px++)
            {
                float nx = (px - x) / rx, ny = (py - y) / ry;
                if (nx * nx + ny * ny > 1f || random.NextDouble() < .18) continue;
                byte alpha = (byte)random.Next(105, 178);
                pixels[py * Width + px] = new Color32((byte)random.Next(113, 157),
                    (byte)random.Next(45, 70), (byte)random.Next(20, 33), alpha);
            }
    }

    void OnDestroy()
    {
        if (pigment != null) Destroy(pigment);
        if (painting != null) Destroy(painting);
    }
}
