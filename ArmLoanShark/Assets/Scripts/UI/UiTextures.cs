using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Texturas simples geradas por código pra UI de efeito (sem precisar de asset):
/// vinheta, gota redonda e respingo de sangue.
/// </summary>
public static class UiTextures
{
    private static Texture2D _vignette;
    private static Texture2D _dot;
    private static Texture2D[] _splats;
    private static Texture2D _hand;
    private static Texture2D _dirt;

    /// <summary>Branca nas bordas e transparente no meio (pinte com a cor da Image/RawImage).</summary>
    public static Texture2D Vignette
    {
        get
        {
            if (_vignette != null) return _vignette;
            const int size = 256;
            _vignette = New("Vignette", size);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx * 0.8f + dy * dy * 1.1f);
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1.15f, d));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            _vignette.SetPixels32(pixels);
            _vignette.Apply();
            return _vignette;
        }
    }

    /// <summary>Círculo com borda suave (gotas).</summary>
    public static Texture2D Dot
    {
        get
        {
            if (_dot != null) return _dot;
            const int size = 64;
            _dot = New("Dot", size);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float a = Mathf.Clamp01((1f - Mathf.Sqrt(dx * dx + dy * dy)) * 6f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            _dot.SetPixels32(pixels);
            _dot.Apply();
            return _dot;
        }
    }

    /// <summary>Respingo de sangue (mancha central + lóbulos + gotinhas em volta), já em vermelho.</summary>
    public static Texture2D Splat(int index)
    {
        if (_splats == null) _splats = new Texture2D[6];
        index = Mathf.Abs(index) % _splats.Length;
        if (_splats[index] != null) return _splats[index];

        const int size = 256;
        var rng = new System.Random(911 + index * 37);
        float R() => (float)rng.NextDouble();

        // Metaballs: (x, y, raio)
        var balls = new System.Collections.Generic.List<Vector3> { new Vector3(0f, 0f, 0.26f) };
        int lobes = 7 + rng.Next(6);
        for (int i = 0; i < lobes; i++)
        {
            float angle = R() * Mathf.PI * 2f, distance = 0.15f + R() * 0.22f;
            balls.Add(new Vector3(Mathf.Cos(angle) * distance, Mathf.Sin(angle) * distance, 0.05f + R() * 0.1f));
        }
        int drops = 12 + rng.Next(14);
        for (int i = 0; i < drops; i++)
        {
            float angle = R() * Mathf.PI * 2f, distance = 0.4f + R() * 0.5f;
            balls.Add(new Vector3(Mathf.Cos(angle) * distance, Mathf.Sin(angle) * distance, 0.012f + R() * 0.035f));
        }

        var texture = New("Splat_" + index, size);
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float px = (x + 0.5f) / size * 2f - 1f;
            float py = (y + 0.5f) / size * 2f - 1f;
            float field = 0f;
            foreach (var b in balls)
            {
                float dx = px - b.x, dy = py - b.y;
                field += b.z * b.z / (dx * dx + dy * dy + 0.0001f);
            }
            float a = Mathf.Clamp01((field - 0.85f) * 4f);
            // Mais escuro e grosso no meio, mais vivo nas bordas.
            float core = Mathf.Clamp01((field - 1f) * 0.25f);
            byte r = (byte)Mathf.Lerp(150f, 70f, core);
            pixels[y * size + x] = new Color32(r, 4, 4, (byte)(a * 235f));
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        _splats[index] = texture;
        return texture;
    }

    /// <summary>
    /// Mão pálida e suja de terra, dedos compridos apontando pra cima, punho na borda de baixo.
    /// Já vem colorida; escureça pela cor da RawImage.
    /// </summary>
    public static Texture2D Hand
    {
        get
        {
            if (_hand != null) return _hand;
            const int size = 256;
            var rng = new System.Random(13);
            // Dedos: base (x, y), ângulo (graus, 90 = pra cima), comprimento das duas falanges e quanto a ponta entorta.
            // Compridos, finos e meio tortos: mão de defunto, não de luva.
            var fingers = new[]
            {
                new[] { 0.38f, 0.44f, 101f, 0.21f, 0.22f, 16f },  // indicador
                new[] { 0.47f, 0.47f, 92f, 0.23f, 0.24f, 9f },    // médio
                new[] { 0.56f, 0.46f, 83f, 0.22f, 0.21f, -10f },  // anelar
                new[] { 0.63f, 0.42f, 72f, 0.17f, 0.17f, -20f },  // mindinho
                new[] { 0.36f, 0.29f, 148f, 0.13f, 0.13f, -24f }, // polegar
            };
            var segments = new List<Vector4>();
            var radii = new List<Vector2>(); // raio no começo e no fim do segmento
            segments.Add(new Vector4(0.5f, -0.05f, 0.5f, 0.26f));
            radii.Add(new Vector2(0.09f, 0.1f));
            foreach (var f in fingers)
            {
                float a1 = f[2] * Mathf.Deg2Rad, a2 = (f[2] + f[5]) * Mathf.Deg2Rad;
                var basePoint = new Vector2(f[0], f[1]);
                var joint = basePoint + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * f[3];
                var tip = joint + new Vector2(Mathf.Cos(a2), Mathf.Sin(a2)) * f[4];
                segments.Add(new Vector4(basePoint.x, basePoint.y, joint.x, joint.y));
                radii.Add(new Vector2(0.03f, 0.025f));
                segments.Add(new Vector4(joint.x, joint.y, tip.x, tip.y));
                radii.Add(new Vector2(0.024f, 0.013f));
            }

            _hand = New("Hand", size);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2((x + 0.5f) / size, (y + 0.5f) / size);
                Vector2 q = p - new Vector2(0.5f, 0.33f);
                float d = (Mathf.Sqrt(q.x * q.x / (0.15f * 0.15f) + q.y * q.y / (0.14f * 0.14f)) - 1f) * 0.14f; // palma
                for (int b = 0; b < segments.Count; b++)
                    d = Mathf.Min(d, TaperedCapsule(p, new Vector2(segments[b].x, segments[b].y), new Vector2(segments[b].z, segments[b].w), radii[b].x, radii[b].y));

                float a = Mathf.Clamp01(0.5f - d * size * 0.6f);
                if (a <= 0f) { pixels[y * size + x] = new Color32(0, 0, 0, 0); continue; }

                // Pálida, mais escura embaixo e nas bordas, com manchas de terra.
                float grime = Mathf.PerlinNoise(x * 0.06f, y * 0.06f) * 0.6f + (float)rng.NextDouble() * 0.15f;
                float shade = Mathf.Lerp(0.45f, 1f, p.y) * Mathf.Lerp(0.7f, 1f, Mathf.Clamp01(-d * size * 0.08f));
                float r = Mathf.Lerp(0.58f, 0.24f, grime) * shade;
                float g = Mathf.Lerp(0.57f, 0.21f, grime) * shade;
                float bl = Mathf.Lerp(0.52f, 0.15f, grime) * shade;
                pixels[y * size + x] = new Color32((byte)(r * 255f), (byte)(g * 255f), (byte)(bl * 255f), (byte)(a * 255f));
            }
            _hand.SetPixels32(pixels);
            _hand.Apply();
            return _hand;
        }
    }

    /// <summary>Terra escura com torrões (repete nas bordas: use uvRect pra ladrilhar).</summary>
    public static Texture2D Dirt
    {
        get
        {
            if (_dirt != null) return _dirt;
            const int size = 256;
            var rng = new System.Random(7);
            _dirt = New("Dirt", size);
            _dirt.wrapMode = TextureWrapMode.Repeat;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (float)x / size, v = (float)y / size;
                float n = Tile(u, v, 6f) * 0.6f + Tile(u, v, 18f) * 0.3f + (float)rng.NextDouble() * 0.25f;
                float k = Mathf.Lerp(0.04f, 0.2f, n);
                pixels[y * size + x] = new Color32((byte)(k * 255f * 1.15f), (byte)(k * 255f * 0.8f), (byte)(k * 255f * 0.5f), 255);
            }
            _dirt.SetPixels32(pixels);
            _dirt.Apply();
            return _dirt;
        }
    }

    // Perlin que ladrilha (mistura das quatro cópias deslocadas).
    private static float Tile(float u, float v, float scale)
    {
        float a = Mathf.PerlinNoise(u * scale, v * scale);
        float b = Mathf.PerlinNoise((u - 1f) * scale, v * scale);
        float c = Mathf.PerlinNoise(u * scale, (v - 1f) * scale);
        float d = Mathf.PerlinNoise((u - 1f) * scale, (v - 1f) * scale);
        return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
    }

    // Distância até uma cápsula que afina (segmento a-b, raio ra no começo e rb no fim).
    private static float TaperedCapsule(Vector2 p, Vector2 a, Vector2 b, float ra, float rb)
    {
        Vector2 pa = p - a, ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
        return (pa - ba * h).magnitude - Mathf.Lerp(ra, rb, h);
    }

    private static Texture2D New(string name, int size)
    {
        return new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = name,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.DontSave
        };
    }
}
