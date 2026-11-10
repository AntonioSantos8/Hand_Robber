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
    private static AudioClip _electricBuzz;

    public static AudioClip PlayerStep() => Pick(ref _playerSteps, 6, i => Footstep(i, heavy: false));
    public static AudioClip MonsterStep() => Pick(ref _monsterSteps, 5, i => Footstep(100 + i, heavy: true));
    public static AudioClip MonsterBreath() => _monsterBreath != null ? _monsterBreath : (_monsterBreath = Breath());
    public static AudioClip ElectricBuzz() => _electricBuzz != null ? _electricBuzz : (_electricBuzz = Buzz());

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

    // Passo de verdade tem duas batidas (calcanhar e ponta do pé), um raspado do sapato e o som do
    // ambiente depois. Pouco grave, senão vira "soco". O do monstro é mais pesado, arrastado, e tem
    // um "tapa" úmido da mão, já que ele anda de quatro.
    private static AudioClip Footstep(int seed, bool heavy)
    {
        var random = new System.Random(seed * 7919 + 13);
        float duration = heavy ? 0.7f : 0.5f;
        int length = (int)(Rate * duration);
        var data = new float[length];

        float toeAt = heavy ? Range(random, 0.07f, 0.12f) : Range(random, 0.045f, 0.075f);
        float bodyFreq = heavy ? Range(random, 48f, 62f) : Range(random, 72f, 95f);
        float tone = Range(random, 0.85f, 1.15f);

        float lp1 = 0f, lp2 = 0f, lp3 = 0f, drag = 0f;
        for (int i = 0; i < length; i++)
        {
            float t = (float)i / Rate;
            float noise = (float)(random.NextDouble() * 2.0 - 1.0);

            lp1 += (noise - lp1) * 0.26f * tone;   // corta o chiado mais agudo
            lp2 += (lp1 - lp2) * 0.08f;           // médio-grave
            lp3 += (lp2 - lp3) * 0.02f;           // grave
            float click = noise - lp1 * 0.6f;     // estalo do solado
            float mid = lp1 - lp3;                // corpo do passo (médios)
            drag += (lp2 - drag) * 0.01f;

            float sample = Hit(t, click, mid, bodyFreq, heavy ? 1.2f : 1f);
            if (t > toeAt) sample += Hit(t - toeAt, click, mid, bodyFreq * 1.15f, heavy ? 0.7f : 0.55f);

            // Raspado do sapato (ou do corpo arrastando, no monstro).
            float scuffT = t - toeAt * 0.5f;
            if (scuffT > 0f)
            {
                float scuffEnv = Mathf.Clamp01(scuffT / 0.015f) * Mathf.Exp(-scuffT * (heavy ? 7f : 16f));
                sample += (heavy ? drag * 6f : mid * 0.35f) * scuffEnv;
            }

            if (heavy)
            {
                float slapT = t - toeAt * 0.6f;
                if (slapT > 0f) sample += click * Mathf.Exp(-slapT * 90f) * 0.6f;
            }

            data[i] = sample;
        }

        AddRoom(data, heavy ? 0.3f : 0.22f);
        return Build(heavy ? $"MonsterStep_{seed}" : $"PlayerStep_{seed}", data, heavy ? 0.9f : 0.7f, fadeOut: 0.05f);
    }

    // Uma batida do pé: estalo curtinho + médios + um pouco de grave, tudo rápido.
    private static float Hit(float t, float click, float mid, float bodyFreq, float gain)
    {
        if (t < 0f) return 0f;
        float attack = Mathf.Clamp01(t / 0.0015f);
        float transient = click * Mathf.Exp(-t * 160f) * 0.5f;
        float body = mid * Mathf.Exp(-t * 45f) * 1.3f;
        float low = Mathf.Sin(2f * Mathf.PI * bodyFreq * t) * Mathf.Exp(-t * 38f) * 0.6f;
        return (transient + body + low) * attack * gain;
    }

    /// <summary>Mesmo reverb dos passos, pros sons do <see cref="SoundLibrary"/> (áudio em 44.1 kHz).</summary>
    internal static void AddRoomReverb(float[] data, float wet) => AddRoom(data, wet);

    // Reverb simples (Schroeder): 4 ecos que se repetem e escurecem + um difusor. Tira a secura.
    private static void AddRoom(float[] data, float wet)
    {
        int[] delays = { 1031, 1277, 1459, 1693 };   // ~23 a 38 ms
        float[][] buffers = new float[delays.Length][];
        int[] index = new int[delays.Length];
        float[] damp = new float[delays.Length];
        for (int c = 0; c < delays.Length; c++) buffers[c] = new float[delays[c]];

        const int allpassDelay = 223;
        var allpass = new float[allpassDelay];
        int allpassIndex = 0;

        for (int i = 0; i < data.Length; i++)
        {
            float input = data[i];
            float sum = 0f;
            for (int c = 0; c < delays.Length; c++)
            {
                float delayed = buffers[c][index[c]];
                damp[c] += (delayed - damp[c]) * 0.45f;
                buffers[c][index[c]] = input + damp[c] * 0.58f;
                index[c] = (index[c] + 1) % delays[c];
                sum += delayed;
            }
            sum *= 0.25f;

            float buffered = allpass[allpassIndex];
            float output = -sum * 0.5f + buffered;
            allpass[allpassIndex] = sum + buffered * 0.5f;
            allpassIndex = (allpassIndex + 1) % allpassDelay;

            data[i] = input + output * wet * 3f;
        }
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

    // ── Zumbido elétrico ─────────────────────────────────────────────────────

    // Zumbido de 120 Hz (rede elétrica) com harmônicos ásperos e estalos de arco. Fica bem em loop.
    private static AudioClip Buzz()
    {
        var random = new System.Random(99);
        const float duration = 1f;
        int length = (int)(Rate * duration);
        var data = new float[length];

        float crackle = 0f;
        for (int i = 0; i < length; i++)
        {
            float t = (float)i / Rate;
            float phase = 120f * t;
            float saw = 2f * (phase - Mathf.Floor(phase)) - 1f;
            float hum = saw * 0.5f + Mathf.Sin(2f * Mathf.PI * 240f * t) * 0.25f + Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 360f * t)) * 0.08f;

            // Estalos: rajadas curtas de ruído que aparecem e somem.
            if (random.NextDouble() < 0.0009) crackle = 1f;
            crackle *= 0.9985f;
            float noise = (float)(random.NextDouble() * 2.0 - 1.0) * crackle * 0.9f;

            data[i] = hum * 0.6f + noise;
        }

        return Build("ElectricBuzz", data, 0.6f, fadeOut: 0f);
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
