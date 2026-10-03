using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sons gerados por código (o projeto não tem áudios de passo nem de respiração). Cada um tem
/// algumas variações pra não repetir igual. Se um AudioClip de verdade for colocado no Inspector
/// do script que usa, ele tem prioridade sobre estes.
/// </summary>
public static class ProceduralSounds
{
    private const int Rate = 44100;

    private static AudioClip[] _playerSteps;
    private static AudioClip[] _monsterSteps;
    private static AudioClip _monsterBreath;

    public static AudioClip PlayerStep() => Pick(ref _playerSteps, 6, i => Footstep(i, heavy: false));
    public static AudioClip MonsterStep() => Pick(ref _monsterSteps, 5, i => Footstep(100 + i, heavy: true));
    public static AudioClip MonsterBreath() => _monsterBreath != null ? _monsterBreath : (_monsterBreath = Breath());

    private static AudioClip Pick(ref AudioClip[] cache, int count, System.Func<int, AudioClip> make)
    {
        if (cache == null || cache[0] == null)
        {
            cache = new AudioClip[count];
            for (int i = 0; i < count; i++) cache[i] = make(i);
        }
        return cache[Random.Range(0, cache.Length)];
    }

    // ── Passo ────────────────────────────────────────────────────────────────

    // Pancada grave do calcanhar + raspado de terra/cascalho (ruído filtrado com estalinhos).
    // O do monstro é mais pesado e tem um "tapa" úmido da mão, já que ele anda de quatro.
    private static AudioClip Footstep(int seed, bool heavy)
    {
        var random = new System.Random(seed * 7919 + 13);
        float duration = heavy ? 0.55f : 0.26f;
        int length = (int)(Rate * duration);
        var data = new float[length];

        float thumpFreq = heavy ? Range(random, 42f, 55f) : Range(random, 70f, 95f);
        float thumpDecay = heavy ? 11f : 30f;
        float crunchDecay = heavy ? 16f : 26f;
        float slapAt = heavy ? Range(random, 0.05f, 0.11f) : -1f;

        float low = 0f, high = 0f, body = 0f;
        for (int i = 0; i < length; i++)
        {
            float t = (float)i / Rate;
            float noise = (float)(random.NextDouble() * 2.0 - 1.0);

            // Ruído "de passa-banda": tira o grave e o agudo demais.
            low += (noise - low) * (heavy ? 0.12f : 0.22f);
            high += (low - high) * 0.04f;
            float band = low - high;
            body += (noise - body) * 0.02f;

            float attack = Mathf.Clamp01(t / 0.004f);
            float thump = Mathf.Sin(2f * Mathf.PI * thumpFreq * t) * Mathf.Exp(-t * thumpDecay) * (heavy ? 1.1f : 0.7f);
            float crunch = band * Mathf.Exp(-t * crunchDecay) * (heavy ? 1.4f : 1.8f);
            float crackle = random.NextDouble() < (heavy ? 0.004 : 0.008) ? (float)(random.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 18f) * 0.8f : 0f;
            float drag = heavy ? body * Mathf.Exp(-t * 5f) * 2.5f : 0f;

            float slap = 0f;
            if (slapAt > 0f && t > slapAt)
            {
                float ts = t - slapAt;
                slap = (noise - low) * Mathf.Exp(-ts * 70f) * 0.9f + Mathf.Sin(2f * Mathf.PI * 160f * ts) * Mathf.Exp(-ts * 40f) * 0.3f;
            }

            data[i] = (thump + crunch + crackle + drag + slap) * attack;
        }

        return Build(heavy ? $"MonsterStep_{seed}" : $"PlayerStep_{seed}", data, heavy ? 0.9f : 0.75f, fadeOut: 0.03f);
    }

    // ── Respiração do monstro ────────────────────────────────────────────────

    // Loop de ~7 s: inspira chiando, solta o ar com um rosnado grave que trepida, um engasgo no meio
    // e uns estalos molhados. O tom do rosnado treme, pra soar errado/não humano.
    private static AudioClip Breath()
    {
        var random = new System.Random(4242);
        const float duration = 7.2f;
        int length = (int)(Rate * duration);
        var data = new float[length];

        // (início, duração, é expiração, força)
        var breaths = new List<(float start, float length, bool exhale, float gain)>
        {
            (0.15f, 1.5f, false, 0.8f),
            (1.75f, 2.1f, true, 1.0f),
            (4.05f, 0.45f, false, 0.6f),   // inspirada curta, engasgada
            (4.55f, 0.35f, false, 0.5f),
            (5.0f, 2.0f, true, 0.85f),
        };

        float lp = 0f, lp2 = 0f, growlPhase = 0f, rattle = 0f;
        for (int i = 0; i < length; i++)
        {
            float t = (float)i / Rate;
            float noise = (float)(random.NextDouble() * 2.0 - 1.0);

            float sample = 0f;
            foreach (var (start, len, exhale, gain) in breaths)
            {
                if (t < start || t > start + len) continue;
                float u = (t - start) / len;
                float envelope = Mathf.Sin(Mathf.PI * u);
                envelope *= envelope;

                // Filtro que abre e fecha durante a respiração (como a boca mudando de forma).
                float cutoff = exhale ? Mathf.Lerp(0.05f, 0.025f, u) : Mathf.Lerp(0.09f, 0.16f, u);
                lp += (noise - lp) * cutoff;
                lp2 += (lp - lp2) * cutoff;
                float air = (exhale ? lp2 * 3.2f : (lp - lp2) * 4.5f) * envelope;

                float growl = 0f;
                if (exhale)
                {
                    // Rosnado: fundamental grave instável, rico em harmônicos, picotado (trepidação).
                    float f0 = 52f + 9f * Mathf.Sin(2f * Mathf.PI * 0.7f * t) + 6f * (float)(random.NextDouble() - 0.5);
                    growlPhase += f0 / Rate;
                    float saw = 2f * (growlPhase - Mathf.Floor(growlPhase)) - 1f;
                    rattle += (Mathf.Abs(Mathf.Sin(2f * Mathf.PI * 13f * t)) - rattle) * 0.01f;
                    growl = saw * (0.35f + 0.65f * rattle) * envelope * 0.55f;
                }

                // Estalos molhados aleatórios.
                float click = random.NextDouble() < 0.0006 ? noise * 0.7f : 0f;

                sample += (air + growl + click) * gain;
            }
            data[i] = sample;
        }

        return Build("MonsterBreath", data, 0.8f, fadeOut: 0f);
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private static float Range(System.Random random, float min, float max) => min + (float)random.NextDouble() * (max - min);

    private static AudioClip Build(string name, float[] data, float peakTarget, float fadeOut)
    {
        float peak = 0f;
        foreach (float v in data) peak = Mathf.Max(peak, Mathf.Abs(v));
        float gain = peak > 0f ? peakTarget / peak : 1f;

        int fade = (int)(Rate * fadeOut);
        for (int i = 0; i < data.Length; i++)
        {
            float f = fade > 0 && i > data.Length - fade ? (data.Length - i) / (float)fade : 1f;
            data[i] *= gain * f;
        }

        var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
