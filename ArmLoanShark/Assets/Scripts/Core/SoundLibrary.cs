using System.Collections.Generic;
using UnityEngine;

/// <summary>Efeitos sonoros do jogo. Todos são gerados por código (ver <see cref="SoundLibrary"/>).</summary>
public enum Sfx
{
    // UI
    UiHover, UiClick, UiBack, UiOpen, UiClose,
    // Portas e móveis
    DoorOpen, DoorClose, GateCreak, ChairCreak,
    // Itens
    Pickup, FleshPickup, ItemUse, FleshThud, Denied,
    // Cemitério / braço
    DirtRustle, SawLoop, ArmCut, Tinnitus,
    // Susto
    Stinger, StingerLow, MonsterScreech, Jumpscare, Heartbeat, Drone, Splat, Objective,
    // PC
    PcBoot, PcShutdown, PcKey, PcBeep, PcError, PcSuccess,
    // Ambiente (sons soltos)
    WoodCreak, DistantKnock, Crow, Owl, TwigSnap, DistantHowl,
    // Transição de cena (sempre no fim: o DirectorAudioCue salva o índice do enum)
    TransitionOut, TransitionIn,
    // Voz do jogador (sempre no fim, pelo mesmo motivo)
    Scream, PainGrunt, Panting,
    // Cova (escondido tempo demais)
    Whisper, MuffledScream,
}

/// <summary>Fundo sonoro em loop de cada área.</summary>
public enum Ambience { None, Menu, Room, Corridor, Meeting, Cemetery }

/// <summary>
/// Gera e guarda os sons do jogo. O projeto quase não tem arquivos de áudio, então tudo é sintetizado
/// (ruído filtrado, ressonadores, osciladores) na primeira vez que é pedido. Alguns têm variações
/// pra não repetirem iguais. Mesmo estilo do <see cref="ProceduralSounds"/>.
/// </summary>
public static class SoundLibrary
{
    private const int Rate = 44100;
    private const int LoopRate = 22050;
    private const float TwoPi = Mathf.PI * 2f;

    private static readonly Dictionary<Sfx, AudioClip[]> Clips = new Dictionary<Sfx, AudioClip[]>();
    private static readonly Dictionary<Ambience, AudioClip> Loops = new Dictionary<Ambience, AudioClip>();

    /// <summary>Um clip do efeito (uma das variações, sorteada).</summary>
    public static AudioClip Get(Sfx id)
    {
        if (!Clips.TryGetValue(id, out var variations) || variations == null || variations[0] == null)
        {
            int count = Variations(id);
            variations = new AudioClip[count];
            for (int i = 0; i < count; i++) variations[i] = Make(id, i);
            Clips[id] = variations;
        }
        return variations[Random.Range(0, variations.Length)];
    }

    /// <summary>Loop do fundo sonoro da área (null em <see cref="Ambience.None"/>).</summary>
    public static AudioClip Loop(Ambience ambience)
    {
        if (ambience == Ambience.None) return null;
        if (Loops.TryGetValue(ambience, out var clip) && clip != null) return clip;
        clip = MakeLoop(ambience);
        Loops[ambience] = clip;
        return clip;
    }

    /// <summary>Gera de antemão (um por chamada) pra não travar na primeira vez que o som toca.</summary>
    public static System.Collections.IEnumerator Warmup()
    {
        foreach (Sfx id in System.Enum.GetValues(typeof(Sfx)))
        {
            if (!Clips.ContainsKey(id)) Get(id);
            yield return null;
        }
        foreach (Ambience ambience in System.Enum.GetValues(typeof(Ambience)))
        {
            if (ambience == Ambience.None || Loops.ContainsKey(ambience)) continue;
            Loop(ambience);
            yield return null;
        }
    }

    private static int Variations(Sfx id)
    {
        switch (id)
        {
            case Sfx.PcKey: return 5;
            case Sfx.PainGrunt: return 4;
            case Sfx.Whisper: return 6;
            case Sfx.Splat: return 4;
            case Sfx.DirtRustle:
            case Sfx.Pickup:
            case Sfx.WoodCreak: return 3;
            case Sfx.Crow:
            case Sfx.TwigSnap:
            case Sfx.FleshPickup: return 2;
            default: return 1;
        }
    }

    private static AudioClip Make(Sfx id, int v)
    {
        var rng = new System.Random((int)id * 7919 + v * 104729 + 17);
        switch (id)
        {
            case Sfx.UiHover: return UiHover(rng);
            case Sfx.UiClick: return UiClick(rng);
            case Sfx.UiBack: return UiBack();
            case Sfx.UiOpen: return Whoosh("UiOpen", rng, 0.5f, 250f, 1600f, 0.4f);
            case Sfx.UiClose: return Whoosh("UiClose", rng, 0.35f, 1600f, 250f, 0.3f);
            case Sfx.DoorOpen: return DoorOpen(rng);
            case Sfx.DoorClose: return DoorClose(rng);
            case Sfx.GateCreak: return GateCreak(rng);
            case Sfx.ChairCreak: return Creak("ChairCreak", rng, 0.55f, 105f, 0.5f, new[] { 380f, 910f }, 0.05f, 0.5f);
            case Sfx.Pickup: return Pickup(rng, v);
            case Sfx.FleshPickup: return FleshPickup(rng);
            case Sfx.ItemUse: return ItemUse(rng);
            case Sfx.FleshThud: return FleshThud(rng);
            case Sfx.Denied: return Denied();
            case Sfx.DirtRustle: return DirtRustle(rng, v);
            case Sfx.SawLoop: return SawLoop(rng);
            case Sfx.ArmCut: return ArmCut(rng);
            case Sfx.Tinnitus: return Tinnitus();
            case Sfx.Stinger: return Stinger(rng);
            case Sfx.StingerLow: return StingerLow(rng);
            case Sfx.MonsterScreech: return Screech("MonsterScreech", rng, 1.4f, 240f, 380f, 0.8f);
            case Sfx.Jumpscare: return Jumpscare(rng);
            case Sfx.Heartbeat: return Heartbeat();
            case Sfx.Drone: return Drone(rng, 9f, LoopRate);
            case Sfx.Splat: return Splat(rng, v);
            case Sfx.Objective: return Objective();
            case Sfx.PcBoot: return PcBoot(rng);
            case Sfx.PcShutdown: return PcShutdown(rng);
            case Sfx.PcKey: return PcKey(rng, v);
            case Sfx.PcBeep: return Beeps("PcBeep", new[] { (0f, 0.07f, 1046f) }, 0.22f);
            case Sfx.PcError: return PcError();
            case Sfx.PcSuccess: return Beeps("PcSuccess", new[] { (0f, 0.09f, 784f), (0.11f, 0.2f, 1175f) }, 0.28f);
            case Sfx.WoodCreak: return Creak("WoodCreak", rng, 0.8f + v * 0.25f, 30f + v * 14f, 0.7f, new[] { 300f + v * 60f, 820f + v * 70f }, 0.06f, 0.5f);
            case Sfx.DistantKnock: return DistantKnock(rng);
            case Sfx.Crow: return Crow(rng, v);
            case Sfx.Owl: return Owl(rng);
            case Sfx.TwigSnap: return TwigSnap(rng);
            case Sfx.DistantHowl: return Howl(rng);
            case Sfx.TransitionOut: return TransitionOut(rng);
            case Sfx.TransitionIn: return TransitionIn(rng);
            case Sfx.Scream: return Scream(rng);
            case Sfx.PainGrunt: return PainGrunt(rng, v);
            case Sfx.Panting: return Panting(rng);
            case Sfx.Whisper: return Whisper(rng, v);
            case Sfx.MuffledScream: return MuffledScream(rng);
            default: return Build(id.ToString(), new float[Rate / 10], 0.1f, Rate);
        }
    }

    // ── Peças básicas de DSP ─────────────────────────────────────────────────

    /// <summary>Ressonador de 2 polos (filtro passa-faixa). Batido com um impulso, "toca" na frequência.</summary>
    private sealed class Reso
    {
        private readonly float _b1, _b2, _gain;
        private float _y1, _y2;

        public Reso(float freq, float bandwidth, int rate)
        {
            float r = Mathf.Exp(-Mathf.PI * bandwidth / rate);
            _b1 = 2f * r * Mathf.Cos(TwoPi * freq / rate);
            _b2 = -r * r;
            _gain = 1f - r;
        }

        public float Tick(float x)
        {
            float y = _gain * x + _b1 * _y1 + _b2 * _y2;
            _y2 = _y1;
            _y1 = y;
            return y;
        }
    }

    /// <summary>Passa-baixa de 1 polo.</summary>
    private struct LowPass
    {
        public float Value;
        public float Step(float x, float cutoff, int rate)
        {
            float a = 1f - Mathf.Exp(-TwoPi * Mathf.Max(cutoff, 1f) / rate);
            Value += (x - Value) * a;
            return Value;
        }
    }

    private static float Noise(System.Random rng) => (float)(rng.NextDouble() * 2.0 - 1.0);
    private static float Range(System.Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);
    private static float Saw(float phase) => 2f * (phase - Mathf.Floor(phase)) - 1f;
    private static float Square(float phase) => phase - Mathf.Floor(phase) < 0.5f ? 1f : -1f;
    private static float Decay(float t, float speed) => t < 0f ? 0f : Mathf.Exp(-t * speed);
    private static float Attack(float t, float time) => t < 0f ? 0f : Mathf.Clamp01(t / time);
    private static float[] Buffer(float seconds, int rate = Rate) => new float[Mathf.Max(1, (int)(seconds * rate))];

    // Variação lenta e suave (soma de senos com fases sorteadas), entre 0 e 1.
    private static System.Func<float, float> Slow(System.Random rng, float speed)
    {
        float p1 = Range(rng, 0f, 6.28f), p2 = Range(rng, 0f, 6.28f), p3 = Range(rng, 0f, 6.28f);
        return t => 0.5f + 0.5f * (0.5f * Mathf.Sin(TwoPi * 0.05f * speed * t + p1)
                                   + 0.3f * Mathf.Sin(TwoPi * 0.13f * speed * t + p2)
                                   + 0.2f * Mathf.Sin(TwoPi * 0.31f * speed * t + p3));
    }

    private static void AddRoom(float[] data, float wet) => ProceduralSounds.AddRoomReverb(data, wet);

    private static AudioClip Build(string name, float[] data, float peakTarget, int rate, float fadeOut = 0.02f)
    {
        float peak = 0f;
        for (int i = 0; i < data.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
        float gain = peak > 0f ? peakTarget / peak : 1f;

        int fade = (int)(rate * fadeOut);
        for (int i = 0; i < data.Length; i++)
        {
            float f = fade > 0 && i > data.Length - fade ? (data.Length - i) / (float)fade : 1f;
            data[i] *= gain * f;
        }

        var clip = AudioClip.Create(name, data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // Emenda o fim no começo com crossfade, pra o loop não dar estalo.
    private static float[] Seamless(float[] data, int fade)
    {
        fade = Mathf.Clamp(fade, 1, data.Length / 2);
        var result = new float[data.Length - fade];
        for (int i = 0; i < result.Length; i++)
        {
            if (i < fade)
            {
                float x = (float)i / fade;
                result[i] = data[i] * Mathf.Sqrt(x) + data[data.Length - fade + i] * Mathf.Sqrt(1f - x);
            }
            else result[i] = data[i];
        }
        return result;
    }

    // ── UI ───────────────────────────────────────────────────────────────────

    private static AudioClip UiHover(System.Random rng)
    {
        var data = Buffer(0.07f);
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / Rate;
            data[i] = (Mathf.Sin(TwoPi * 880f * t) * 0.5f + Mathf.Sin(TwoPi * 440f * t) * 0.5f) * Decay(t, 75f) * Attack(t, 0.002f)
                      + Noise(rng) * Decay(t, 500f) * 0.25f;
        }
        return Build("UiHover", data, 0.3f, Rate);
    }

    private static AudioClip UiClick(System.Random rng)
    {
        var data = Buffer(0.2f);
        float phase = 0f;
        var lp = new LowPass();
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / Rate;
            phase += Mathf.Lerp(170f, 70f, Mathf.Clamp01(t / 0.12f)) / Rate;
            float thump = Mathf.Sin(TwoPi * phase) * Decay(t, 28f) * Attack(t, 0.002f);
            float click = lp.Step(Noise(rng), 3500f, Rate) * Decay(t, 260f) * 1.5f;
            float ping = Mathf.Sin(TwoPi * 1250f * t) * Decay(t, 60f) * 0.18f;
            data[i] = thump + click + ping;
        }
        return Build("UiClick", data, 0.5f, Rate);
    }

    private static AudioClip UiBack()
    {
        var data = Buffer(0.14f);
        float phase = 0f;
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / Rate;
            float u = t / 0.14f;
            phase += Mathf.Lerp(560f, 260f, u) / Rate;
            float env = Mathf.Sin(Mathf.PI * u);
            data[i] = (Mathf.Sin(TwoPi * phase) + Mathf.Sin(TwoPi * phase * 2f) * 0.2f) * env * env;
        }
        return Build("UiBack", data, 0.3f, Rate);
    }

    private static AudioClip Whoosh(string name, System.Random rng, float duration, float fromCutoff, float toCutoff, float peak)
    {
        var data = Buffer(duration);
        var lp = new LowPass();
        var lp2 = new LowPass();
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / Rate;
            float u = t / duration;
            float env = Mathf.Sin(Mathf.PI * u);
            float cutoff = Mathf.Lerp(fromCutoff, toCutoff, u);
            float noise = lp2.Step(lp.Step(Noise(rng), cutoff, Rate), cutoff * 1.5f, Rate);
            data[i] = noise * env * env * 3f + Mathf.Sin(TwoPi * 55f * t) * env * 0.25f;
        }
        return Build(name, data, peak, Rate);
    }

    // ── Rangidos (portas, cadeira, madeira, portão) ──────────────────────────

    // Rangido = atrito "gruda e solta": um trem de impulsos com ritmo irregular batendo em ressonadores.
    private static void CreakInto(float[] data, int start, System.Random rng, float duration, float pulseRate, float rateVar,
                                  float[] freqs, float bandwidth, float gain)
    {
        var resos = new Reso[freqs.Length];
        for (int k = 0; k < freqs.Length; k++) resos[k] = new Reso(freqs[k] * Range(rng, 0.95f, 1.05f), freqs[k] * bandwidth, Rate);

        float seed = Range(rng, 0f, 6.28f);
        float phase = 0f;
        int length = (int)(duration * Rate);
        for (int i = 0; i < length && start + i < data.Length; i++)
        {
            float t = (float)i / Rate;
            float u = t / duration;
            float env = Mathf.Clamp01(u / 0.08f) * Mathf.Clamp01((1f - u) / 0.15f);
            env *= 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(TwoPi * 1.1f * t + seed));

            float rate = pulseRate * (1f + rateVar * Mathf.Sin(TwoPi * 0.6f * t + seed) + 0.3f * rateVar * Mathf.Sin(TwoPi * 2.3f * t));
            phase += Mathf.Max(rate, 5f) * (1f + 0.15f * Noise(rng)) / Rate;
            float excite = Noise(rng) * 0.02f;
            if (phase >= 1f)
            {
                phase -= 1f;
                excite += Range(rng, 0.6f, 1f);
            }

            float sample = 0f;
            for (int k = 0; k < resos.Length; k++) sample += resos[k].Tick(excite) / (1f + k * 0.4f);
            data[start + i] += sample * env * gain;
        }
    }

    private static AudioClip Creak(string name, System.Random rng, float duration, float pulseRate, float rateVar, float[] freqs, float bandwidth, float peak)
    {
        var data = Buffer(duration + 0.25f);
        CreakInto(data, 0, rng, duration, pulseRate, rateVar, freqs, bandwidth, 1f);
        AddRoom(data, 0.2f);
        return Build(name, data, peak, Rate);
    }

    private static void Click(float[] data, int start, System.Random rng, float freq, float gain, float decay = 400f)
    {
        var reso = new Reso(freq, freq * 0.08f, Rate);
        for (int i = 0; start + i < data.Length && i < Rate / 10; i++)
        {
            float t = (float)i / Rate;
            data[start + i] += (reso.Tick(Noise(rng) * Decay(t, decay) * 4f) + Noise(rng) * Decay(t, decay * 2f) * 0.4f) * gain;
        }
    }

    private static void Thud(float[] data, int start, System.Random rng, float freq, float decay, float gain)
    {
        var lp = new LowPass();
        for (int i = 0; start + i < data.Length; i++)
        {
            float t = (float)i / Rate;
            float env = Decay(t, decay) * Attack(t, 0.003f);
            if (env < 0.0005f && t > 0.05f) break;
            data[start + i] += (Mathf.Sin(TwoPi * freq * t * (1f + 0.3f * Decay(t, 30f))) + lp.Step(Noise(rng), 400f, Rate) * 2f) * env * gain;
        }
    }

    private static AudioClip DoorOpen(System.Random rng)
    {
        var data = Buffer(1.5f);
        Click(data, 0, rng, 2600f, 0.6f);
        CreakInto(data, (int)(0.06f * Rate), rng, 1.15f, 55f, 0.6f, new[] { 520f, 1130f, 1870f }, 0.04f, 1f);
        AddRoom(data, 0.25f);
        return Build("DoorOpen", data, 0.7f, Rate);
    }

    private static AudioClip DoorClose(System.Random rng)
    {
        var data = Buffer(1.0f);
        CreakInto(data, 0, rng, 0.42f, 95f, 0.4f, new[] { 560f, 1240f }, 0.04f, 0.6f);
        Thud(data, (int)(0.42f * Rate), rng, 72f, 16f, 1.2f);
        Click(data, (int)(0.46f * Rate), rng, 2300f, 0.7f);
        AddRoom(data, 0.3f);
        return Build("DoorClose", data, 0.8f, Rate);
    }

    private static AudioClip GateCreak(System.Random rng)
    {
        var data = Buffer(3.6f);
        CreakInto(data, 0, rng, 2.5f, 32f, 0.8f, new[] { 640f, 1480f, 2650f, 3900f }, 0.012f, 1f);
        // Batida do portão no fim: metal com decaimento longo.
        var metal = new[] { new Reso(420f, 6f, Rate), new Reso(1130f, 12f, Rate), new Reso(2380f, 20f, Rate) };
        int start = (int)(2.45f * Rate);
        for (int i = 0; start + i < data.Length; i++)
        {
            float t = (float)i / Rate;
            float hit = Noise(rng) * Decay(t, 150f) * 3f;
            data[start + i] += (metal[0].Tick(hit) + metal[1].Tick(hit) * 0.7f + metal[2].Tick(hit) * 0.4f) * 2f;
        }
        Thud(data, start, rng, 60f, 10f, 0.8f);
        AddRoom(data, 0.35f);
        return Build("GateCreak", data, 0.8f, Rate);
    }

    // ── Itens ────────────────────────────────────────────────────────────────

    // Farfalhar: grãozinhos de ruído agudo, como pano/papel sendo pego.
    private static AudioClip Pickup(System.Random rng, int v)
    {
        float duration = 0.32f + v * 0.04f;
        var data = Buffer(duration + 0.1f);
        var lp = new LowPass();
        var body = new LowPass();
        float grain = 0f;
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / Rate;
            float u = Mathf.Clamp01(t / duration);
            float env = Mathf.Sin(Mathf.PI * u);
            if (rng.NextDouble() < 90.0 / Rate * env) grain = Range(rng, 0.5f, 1f);
            grain *= 0.9985f;
            float n = Noise(rng);
            float high = n - lp.Step(n, 1800f, Rate);
            data[i] = high * grain * 0.9f + body.Step(n, 600f, Rate) * env * 1.2f;
        }
        Thud(data, (int)(duration * 0.7f * Rate), rng, 140f, 30f, 0.25f);
        return Build("Pickup", data, 0.45f, Rate);
    }

    // Squelch molhado: ruído grave com "bolhas" e um "ploc" descendo.
    private static void WetInto(float[] data, int start, System.Random rng, float duration, float gain)
    {
        var lp = new LowPass();
        float bubble = 0f, cutoff = 400f;
        for (int i = 0; start + i < data.Length && i < duration * Rate; i++)
        {
            float t = (float)i / Rate;
            float u = t / duration;
            float env = Mathf.Clamp01(u / 0.05f) * Mathf.Pow(1f - u, 1.5f);
            if (rng.NextDouble() < 40.0 / Rate)
            {
                bubble = 1f;
                cutoff = Range(rng, 250f, 1100f);
            }
            bubble *= 0.9993f;
            float wet = lp.Step(Noise(rng), cutoff * (0.6f + bubble), Rate);
            data[start + i] += wet * env * (0.6f + bubble) * 3f * gain;
        }
    }

    private static AudioClip FleshPickup(System.Random rng)
    {
        var data = Buffer(0.8f);
        WetInto(data, 0, rng, 0.6f, 1f);
        float phase = 0f;
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / Rate - 0.02f;
            if (t < 0f) continue;
            phase += Mathf.Lerp(230f, 60f, Mathf.Clamp01(t / 0.14f)) / Rate;
            data[i] += Mathf.Sin(TwoPi * phase) * Decay(t, 18f) * Attack(t, 0.004f) * 0.8f;
        }
        AddRoom(data, 0.15f);
        return Build("FleshPickup", data, 0.7f, Rate);
    }

    private static AudioClip FleshThud(System.Random rng)
    {
        var data = Buffer(0.8f);
        Thud(data, 0, rng, 58f, 11f, 1.3f);
        WetInto(data, (int)(0.02f * Rate), rng, 0.45f, 0.5f);
        AddRoom(data, 0.2f);
        return Build("FleshThud", data, 0.8f, Rate);
    }

    private static AudioClip ItemUse(System.Random rng)
    {
        var data = Buffer(0.45f);
        Thud(data, 0, rng, 110f, 24f, 0.9f);
        var a = new Reso(420f, 30f, Rate);
        var b = new Reso(930f, 50f, Rate);
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / Rate;
            float hit = Noise(rng) * Decay(t, 300f) * 3f;
            data[i] += a.Tick(hit) * 1.5f + b.Tick(hit);
        }
        AddRoom(data, 0.2f);
        return Build("ItemUse", data, 0.55f, Rate);
    }

    private static AudioClip Denied()
    {
        var data = Buffer(0.32f);
        var lp = new LowPass();
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / Rate;
            bool on = t < 0.09f || (t > 0.13f && t < 0.22f);
            float local = t < 0.11f ? t : t - 0.13f;
            float env = on ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(local / 0.09f)) : 0f;
            data[i] = lp.Step(Square(140f * t), 900f, Rate) * env;
        }
        return Build("Denied", data, 0.35f, Rate);
    }

    // ── Cemitério e braço ────────────────────────────────────────────────────

    // Terra mexendo: ruído grave picotado + pedrinhas.
    private static AudioClip DirtRustle(System.Random rng, int v)
    {
        float duration = 0.6f + v * 0.12f;
        var data = Buffer(duration + 0.15f);
        var lp = new LowPass();
        var slow = Slow(rng, 40f);
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / Rate;
            float u = Mathf.Clamp01(t / duration);
            float env = Mathf.Sin(Mathf.PI * Mathf.Sqrt(u));
            data[i] = lp.Step(Noise(rng), 900f + 900f * slow(t), Rate) * env * (0.3f + 0.7f * slow(t * 1.7f)) * 2.5f;
        }
        for (int k = 0; k < 8 + v * 3; k++)
            Click(data, (int)(Range(rng, 0.05f, duration) * Rate), rng, Range(rng, 1800f, 3600f), Range(rng, 0.15f, 0.4f), 600f);
        AddRoom(data, 0.1f);
        return Build("DirtRustle", data, 0.6f, Rate);
    }

    // Loop de serrar: duas passadas (vai e volta). Começa e termina em silêncio, então emenda sem estalo.
    private static AudioClip SawLoop(System.Random rng)
    {
        const float stroke = 0.45f;
        var data = Buffer(stroke * 2f);
        var rasp1 = new Reso(1700f, 700f, Rate);
        var rasp2 = new Reso(3100f, 1100f, Rate);
        var bone = new Reso(260f, 60f, Rate);
        var wet = new LowPass();
        float teeth = 0f;
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / Rate;
            float u = (t % stroke) / stroke;
            float env = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * u)), 1.4f);
            teeth += (35f + 70f * Mathf.Sin(Mathf.PI * u)) / Rate;
            float grit = 0.35f + 0.65f * (teeth - Mathf.Floor(teeth) < 0.35f ? 1f : 0f);
            float n = Noise(rng);
            float rasp = (rasp1.Tick(n) + rasp2.Tick(n) * 0.6f) * grit;
            float squelch = wet.Step(Noise(rng), 450f, Rate) * (0.5f + 0.5f * Mathf.Abs(Mathf.Sin(TwoPi * 7f * t)));
            data[i] = (rasp * 2.2f + squelch * 2.5f + bone.Tick(n * grit) * 1.5f) * env;
        }
        return Build("SawLoop", data, 0.6f, Rate, fadeOut: 0f);
    }

    private static AudioClip ArmCut(System.Random rng)
    {
        var data = Buffer(1.8f);
        // Osso estalando (duas vezes) com ressonância seca.
        foreach (float at in new[] { 0f, 0.07f })
        {
            var r1 = new Reso(720f, 90f, Rate);
            var r2 = new Reso(1900f, 200f, Rate);
            var r3 = new Reso(3300f, 400f, Rate);
            int start = (int)(at * Rate);
            for (int i = 0; start + i < data.Length && i < Rate / 5; i++)
            {
                float t = (float)i / Rate;
                float hit = Noise(rng) * Decay(t, 180f) * (at == 0f ? 4f : 2.5f);
                data[start + i] += r1.Tick(hit) * 2f + r2.Tick(hit) * 1.4f + r3.Tick(hit) + hit * 0.3f;
            }
        }
        Thud(data, (int)(0.05f * Rate), rng, 52f, 8f, 1.6f);
        // Rasgo molhado.
        var lp = new LowPass();
        for (int i = 0; i < 0.55f * Rate; i++)
        {
            float t = (float)i / Rate;
            float gate = rng.NextDouble() < 0.5 ? 1f : 0.2f;
            data[i] += lp.Step(Noise(rng), 1500f, Rate) * gate * Mathf.Pow(1f - t / 0.55f, 2f) * 1.6f;
        }
        // Pingos.
        for (int k = 0; k < 9; k++)
            Thud(data, (int)(Range(rng, 0.3f, 1.5f) * Rate), rng, Range(rng, 300f, 600f), 70f, Range(rng, 0.1f, 0.25f));
        AddRoom(data, 0.25f);
        return Build("ArmCut", data, 0.95f, Rate);
    }

    // Zumbido no ouvido depois do choque.
    private static AudioClip Tinnitus()
    {
        var data = Buffer(4f);
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / Rate;
            float env = Attack(t, 0.05f) * Mathf.Clamp01(1f - (t - 0.6f) / 3.4f);
            data[i] = (Mathf.Sin(TwoPi * 3800f * t) + Mathf.Sin(TwoPi * 3811f * t) * 0.6f) * env;
        }
        return Build("Tinnitus", data, 0.18f, Rate);
    }

    // ── Susto ────────────────────────────────────────────────────────────────

    private static AudioClip Stinger(System.Random rng)
    {
        var data = Buffer(3f);
        float[] freqs = { 55f, 58.27f, 77.78f, 82.41f, 110f, 116.54f };
        var phases = new float[freqs.Length];
        var lp = new LowPass();
        var lp2 = new LowPass();
        var nlp = new LowPass();
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / Rate;
            float cluster = 0f;
            for (int k = 0; k < freqs.Length; k++)
            {
                phases[k] += freqs[k] * (1f + 0.003f * Mathf.Sin(TwoPi * (0.3f + k * 0.17f) * t)) / Rate;
                cluster += Saw(phases[k]);
            }
            float cutoff = 300f + 2700f * Decay(t, 2.5f);
            cluster = lp2.Step(lp.Step(cluster, cutoff, Rate), cutoff, Rate) * Decay(t, 1.1f) * Attack(t, 0.012f);
            float screech = (Mathf.Sin(TwoPi * 1760f * t) + Mathf.Sin(TwoPi * 1864.7f * t) + Mathf.Sin(TwoPi * 2489f * t) * 0.6f)
                            * (0.6f + 0.4f * Mathf.Sin(TwoPi * 9f * t)) * Decay(t, 2.2f) * Attack(t, 0.03f) * 0.12f;
            float blast = nlp.Step(Noise(rng), 1200f, Rate) * Decay(t, 6f) * 1.5f;
            data[i] = (float)System.Math.Tanh((cluster * 0.5f + screech + blast) * 1.5f);
        }
        AddRoom(data, 0.3f);
        return Build("Stinger", data, 0.85f, Rate, fadeOut: 0.3f);
    }

    private static AudioClip StingerLow(System.Random rng)
    {
        var data = Buffer(2.6f);
        float phase = 0f, p1 = 0f, p2 = 0f;
        var lp = new LowPass();
        var nlp = new LowPass();
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / Rate;
            phase += Mathf.Lerp(62f, 36f, Mathf.Clamp01(t / 1.2f)) / Rate;
            p1 += 41.2f / Rate;
            p2 += 43.65f / Rate;
            float boom = Mathf.Sin(TwoPi * phase) * Decay(t, 1.4f) * Attack(t, 0.008f);
            float sub = lp.Step(Saw(p1) + Saw(p2), 220f, Rate) * Decay(t, 1.0f) * Attack(t, 0.05f);
            float air = nlp.Step(Noise(rng), 500f, Rate) * Decay(t, 3f) * 1.2f;
            data[i] = (float)System.Math.Tanh(boom * 1.2f + sub * 0.8f + air);
        }
        AddRoom(data, 0.25f);
        return Build("StingerLow", data, 0.8f, Rate, fadeOut: 0.3f);
    }

    // Grito não humano: "garganta" serrilhada com o tom subindo e tremendo, passando por formantes.
    private static float[] ScreechData(System.Random rng, float duration, float baseFreq, float rise, float roughness)
    {
        var data = Buffer(duration);
        var f1 = new Reso(800f, 140f, Rate);
        var f2 = new Reso(1300f, 200f, Rate);
        var f3 = new Reso(2700f, 320f, Rate);
        float phase = 0f, sub = 0f;
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / Rate;
            float u = t / duration;
            float f0 = baseFreq + rise * Mathf.Sin(Mathf.PI * Mathf.Min(1f, u * 1.3f)) + 25f * Mathf.Sin(TwoPi * 11f * t) + 18f * Noise(rng);
            phase += f0 / Rate;
            sub += f0 * 0.5f / Rate;
            float glottal = Saw(phase) + Saw(sub) * roughness * 0.6f + Noise(rng) * 0.5f;
            float voice = f1.Tick(glottal) * 1.4f + f2.Tick(glottal) + f3.Tick(glottal) * 0.6f;
            float env = Attack(t, 0.04f) * Mathf.Clamp01((1f - u) / 0.3f);
            data[i] = (float)System.Math.Tanh(voice * 6f) * env;
        }
        return data;
    }

    private static AudioClip Screech(string name, System.Random rng, float duration, float baseFreq, float rise, float roughness)
    {
        var data = ScreechData(rng, duration, baseFreq, rise, roughness);
        AddRoom(data, 0.2f);
        return Build(name, data, 0.85f, Rate);
    }

    private static AudioClip Jumpscare(System.Random rng)
    {
        var data = ScreechData(rng, 2.2f, 420f, 520f, 1f);
        var nlp = new LowPass();
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / Rate;
            data[i] = data[i] * 0.8f + nlp.Step(Noise(rng), 2500f, Rate) * Decay(t, 4f) * 1.2f;
        }
        Thud(data, 0, rng, 48f, 3f, 1.6f);
        for (int i = 0; i < data.Length; i++) data[i] = (float)System.Math.Tanh(data[i] * 1.4f);
        AddRoom(data, 0.25f);
        return Build("Jumpscare", data, 1f, Rate, fadeOut: 0.3f);
    }

    // Uma batida "tum-tum". O ritmo é controlado por quem toca.
    private static AudioClip Heartbeat()
    {
        var data = Buffer(0.5f);
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / Rate;
            float lub = Mathf.Sin(TwoPi * 55f * t) * Decay(t, 20f) * Attack(t, 0.008f);
            float t2 = t - 0.17f;
            float dub = t2 > 0f ? Mathf.Sin(TwoPi * 68f * t2) * Decay(t2, 26f) * Attack(t2, 0.006f) * 0.75f : 0f;
            data[i] = lub + dub;
        }
        return Build("Heartbeat", data, 0.9f, Rate);
    }

    private static AudioClip Drone(System.Random rng, float duration, int rate)
    {
        var data = Buffer(duration + 1.5f, rate);
        float[] freqs = { 36.7f, 36.95f, 55.1f, 73.6f };
        var phases = new float[freqs.Length];
        var lp = new LowPass();
        var wind = new LowPass();
        var slow = Slow(rng, 1f);
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / rate;
            float sum = 0f;
            for (int k = 0; k < freqs.Length; k++)
            {
                phases[k] += freqs[k] / rate;
                sum += Saw(phases[k]) / (1f + k * 0.5f);
            }
            float low = lp.Step(sum, 140f + 360f * slow(t), rate);
            float eerie = (Mathf.Sin(TwoPi * 880f * t) + Mathf.Sin(TwoPi * 932.3f * t)) * 0.025f * (0.5f + 0.5f * Mathf.Sin(TwoPi * 0.2f * t));
            float air = wind.Step(Noise(rng), 300f + 400f * slow(t * 2f), rate) * 0.8f;
            data[i] = low * 0.8f + eerie + air;
        }
        data = Seamless(data, (int)(1.5f * rate));
        return Build("Drone", data, 0.6f, rate, fadeOut: 0f);
    }

    private static AudioClip Splat(System.Random rng, int v)
    {
        var data = Buffer(0.4f);
        var lp = new LowPass();
        float cutoff = 900f + v * 250f;
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / Rate;
            data[i] = lp.Step(Noise(rng), cutoff, Rate) * Decay(t, 22f) * 3f + Noise(rng) * Decay(t, 400f) * 0.5f
                      + Mathf.Sin(TwoPi * (80f + v * 10f) * t) * Decay(t, 28f) * 0.8f;
        }
        for (int k = 0; k < 3; k++)
            Thud(data, (int)(Range(rng, 0.06f, 0.3f) * Rate), rng, Range(rng, 350f, 700f), 80f, 0.15f);
        return Build("Splat", data, 0.7f, Rate);
    }

    // Sino baixo e curto, pra avisar que o objetivo mudou.
    private static AudioClip Objective()
    {
        var data = Buffer(2f);
        float[] ratios = { 1f, 2.01f, 2.76f, 4.07f, 5.4f };
        float[] amps = { 1f, 0.45f, 0.35f, 0.2f, 0.12f };
        float[] decays = { 2.2f, 3f, 4f, 5f, 6.5f };
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / Rate;
            float sum = 0f;
            for (int k = 0; k < ratios.Length; k++) sum += Mathf.Sin(TwoPi * 196f * ratios[k] * t) * amps[k] * Decay(t, decays[k]);
            data[i] = sum * Attack(t, 0.004f);
        }
        AddRoom(data, 0.2f);
        return Build("Objective", data, 0.3f, Rate, fadeOut: 0.2f);
    }

    // ── PC ───────────────────────────────────────────────────────────────────

    private static AudioClip PcBoot(System.Random rng)
    {
        var data = Buffer(3f);
        Click(data, 0, rng, 3000f, 0.8f);
        var fan = new LowPass();
        var degauss = new LowPass();
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / Rate;
            float fanEnv = Mathf.Clamp01(t / 1.2f) * Mathf.Clamp01((3f - t) / 0.6f);
            data[i] += fan.Step(Saw(50f * t) + Noise(rng) * 0.6f, 350f, Rate) * fanEnv * 0.5f;
            data[i] += Mathf.Sin(TwoPi * 7800f * t) * Attack(t - 0.2f, 0.3f) * fanEnv * 0.03f;
            float d = t - 0.25f;
            if (d > 0f) data[i] += degauss.Step(Square(60f * t) + Noise(rng) * 0.3f, 600f, Rate) * Decay(d, 4f) * Attack(d, 0.01f) * 0.6f;
            float beep = t - 1.3f;
            if (beep > 0f && beep < 0.18f) data[i] += Square(1000f * t) * Mathf.Sin(Mathf.PI * beep / 0.18f) * 0.15f;
        }
        for (int k = 0; k < 14; k++) Click(data, (int)(Range(rng, 0.8f, 2.6f) * Rate), rng, Range(rng, 1500f, 2500f), 0.12f, 900f);
        AddRoom(data, 0.15f);
        return Build("PcBoot", data, 0.5f, Rate, fadeOut: 0.3f);
    }

    private static AudioClip PcShutdown(System.Random rng)
    {
        var data = Buffer(1.1f);
        Click(data, 0, rng, 3000f, 0.8f);
        float phase = 0f;
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / Rate;
            phase += Mathf.Lerp(7800f, 1500f, Mathf.Clamp01(t / 0.9f)) / Rate;
            data[i] += Mathf.Sin(TwoPi * phase) * Decay(t, 3f) * 0.05f;
        }
        Thud(data, (int)(0.03f * Rate), rng, 70f, 12f, 0.5f);
        AddRoom(data, 0.15f);
        return Build("PcShutdown", data, 0.4f, Rate);
    }

    private static AudioClip PcKey(System.Random rng, int v)
    {
        var data = Buffer(0.1f);
        Click(data, 0, rng, 2200f + v * 230f, 1f, 700f);
        float thock = 180f + v * 15f;
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / Rate;
            data[i] += Mathf.Sin(TwoPi * thock * t) * Decay(t, 60f) * 0.6f;
        }
        return Build("PcKey", data, 0.4f, Rate, fadeOut: 0.01f);
    }

    private static AudioClip Beeps(string name, (float start, float length, float freq)[] beeps, float peak)
    {
        float end = 0f;
        foreach (var b in beeps) end = Mathf.Max(end, b.start + b.length);
        var data = Buffer(end + 0.02f);
        var lp = new LowPass();
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / Rate;
            float sum = 0f;
            foreach (var (start, length, freq) in beeps)
            {
                float local = t - start;
                if (local < 0f || local > length) continue;
                sum += Square(freq * t) * Mathf.Clamp01(local / 0.004f) * Mathf.Clamp01((length - local) / 0.01f);
            }
            data[i] = lp.Step(sum, 2500f, Rate);
        }
        return Build(name, data, peak, Rate, fadeOut: 0.005f);
    }

    private static AudioClip PcError()
    {
        var data = Buffer(0.45f);
        var lp = new LowPass();
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / Rate;
            bool on = t < 0.16f || (t > 0.22f && t < 0.38f);
            data[i] = on ? lp.Step(Saw(150f * t) + Saw(155f * t), 1200f, Rate) : lp.Step(0f, 1200f, Rate);
        }
        return Build("PcError", data, 0.35f, Rate);
    }

    // ── Sons soltos do ambiente ──────────────────────────────────────────────

    private static AudioClip DistantKnock(System.Random rng)
    {
        var data = Buffer(1.6f);
        foreach (float at in new[] { 0f, 0.24f, 0.46f })
        {
            var a = new Reso(170f, 25f, Rate);
            var b = new Reso(410f, 50f, Rate);
            int start = (int)(at * Rate);
            for (int i = 0; start + i < data.Length && i < Rate / 3; i++)
            {
                float t = (float)i / Rate;
                float hit = Noise(rng) * Decay(t, 250f) * 3f;
                data[start + i] += a.Tick(hit) * 2f + b.Tick(hit);
            }
        }
        var lp = new LowPass();
        for (int i = 0; i < data.Length; i++) data[i] = lp.Step(data[i], 900f, Rate);
        AddRoom(data, 0.5f);
        return Build("DistantKnock", data, 0.5f, Rate, fadeOut: 0.3f);
    }

    private static AudioClip Crow(System.Random rng, int v)
    {
        int caws = 2 + v;
        var data = Buffer(caws * 0.36f + 0.6f);
        var f1 = new Reso(1300f, 260f, Rate);
        var f2 = new Reso(2200f, 380f, Rate);
        float phase = 0f;
        for (int c = 0; c < caws; c++)
        {
            int start = (int)((c * 0.36f + Range(rng, 0f, 0.05f)) * Rate);
            float length = Range(rng, 0.2f, 0.28f);
            for (int i = 0; start + i < data.Length && i < length * Rate; i++)
            {
                float t = (float)i / Rate;
                float u = t / length;
                phase += Mathf.Lerp(540f, 410f, u) / Rate;
                float rasp = 0.5f + 0.5f * Mathf.Sin(TwoPi * 72f * t);
                float src = (Saw(phase) * 0.7f + Noise(rng) * 0.5f) * rasp;
                float env = Mathf.Sin(Mathf.PI * Mathf.Sqrt(u));
                data[start + i] += (float)System.Math.Tanh((f1.Tick(src) * 2f + f2.Tick(src)) * 4f) * env;
            }
        }
        AddRoom(data, 0.45f);
        return Build("Crow", data, 0.55f, Rate, fadeOut: 0.2f);
    }

    private static AudioClip Owl(System.Random rng)
    {
        var data = Buffer(2.2f);
        var hoots = new[] { (0f, 0.42f), (0.75f, 0.2f), (1.0f, 0.45f) };
        var lp = new LowPass();
        foreach (var (at, length) in hoots)
        {
            int start = (int)(at * Rate);
            float phase = 0f;
            for (int i = 0; start + i < data.Length && i < length * Rate; i++)
            {
                float t = (float)i / Rate;
                float u = t / length;
                phase += (370f + 30f * Mathf.Sin(Mathf.PI * u)) / Rate;
                float env = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Clamp01(u))), 1.5f);
                data[start + i] += (Mathf.Sin(TwoPi * phase) + lp.Step(Noise(rng), 600f, Rate) * 0.4f) * env;
            }
        }
        AddRoom(data, 0.5f);
        return Build("Owl", data, 0.45f, Rate, fadeOut: 0.3f);
    }

    private static AudioClip TwigSnap(System.Random rng)
    {
        var data = Buffer(0.5f);
        Click(data, 0, rng, Range(rng, 1300f, 1800f), 1f, 250f);
        Click(data, (int)(Range(rng, 0.03f, 0.06f) * Rate), rng, Range(rng, 2800f, 3500f), 0.6f, 350f);
        for (int k = 0; k < 5; k++) Click(data, (int)(Range(rng, 0.06f, 0.25f) * Rate), rng, Range(rng, 2000f, 4000f), 0.15f, 700f);
        AddRoom(data, 0.3f);
        return Build("TwigSnap", data, 0.6f, Rate);
    }

    // Uivo distante (cachorro/lobo longe): tom subindo e descendo com vibrato, abafado.
    private static AudioClip Howl(System.Random rng)
    {
        var data = Buffer(3.6f);
        var lp = new LowPass();
        float phase = 0f;
        for (int i = 0; i < 3.0f * Rate; i++)
        {
            float t = (float)i / Rate;
            float u = t / 3f;
            float f0 = Mathf.Lerp(310f, 520f, Mathf.Sin(Mathf.PI * Mathf.Min(1f, u * 1.6f))) * (u > 0.7f ? Mathf.Lerp(1f, 0.75f, (u - 0.7f) / 0.3f) : 1f);
            f0 += 6f * Mathf.Sin(TwoPi * 5f * t);
            phase += f0 / Rate;
            float voice = Mathf.Sin(TwoPi * phase) + Mathf.Sin(TwoPi * phase * 2f) * 0.3f + Mathf.Sin(TwoPi * phase * 3f) * 0.1f;
            float env = Mathf.Clamp01(u / 0.15f) * Mathf.Clamp01((1f - u) / 0.25f);
            data[i] = lp.Step(voice * env, 1200f, Rate);
        }
        AddRoom(data, 0.6f);
        return Build("DistantHowl", data, 0.4f, Rate, fadeOut: 0.4f);
    }

    // ── Voz do jogador ───────────────────────────────────────────────────────

    // Formantes (frequência, largura de banda). "AAH" aberto pro grito; "UHH" mais fechado pros gemidos.
    private static readonly float[,] VowelAh = { { 880f, 150f }, { 1280f, 180f }, { 2650f, 260f }, { 3550f, 360f } };
    private static readonly float[,] VowelUh = { { 640f, 140f }, { 1120f, 170f }, { 2450f, 250f }, { 3300f, 350f } };

    /// <summary>
    /// Voz sintetizada: pulso glótico (Rosenberg) com tom instável, períodos alternados mais fracos
    /// (voz rasgada), ar soprado e 4 formantes, saturada no fim como garganta no limite.
    /// pitch(u) recebe 0..1 e devolve a frequência fundamental.
    /// </summary>
    private static float[] VoiceData(System.Random rng, float duration, System.Func<float, float> pitch, float roughness,
                                     float breath, float[,] vowel, float drive)
    {
        var data = Buffer(duration);
        var formants = new Reso[4];
        for (int k = 0; k < 4; k++) formants[k] = new Reso(vowel[k, 0] * Range(rng, 0.96f, 1.04f), vowel[k, 1], Rate);
        float[] gains = { 1f, 0.75f, 0.45f, 0.25f };

        float phase = 0f, previous = 0f, jitter = 0f, shimmer = 1f;
        int period = 0;
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / Rate;
            float u = t / duration;
            jitter += (Noise(rng) - jitter) * 0.003f;
            float f0 = pitch(u) * (1f + 0.035f * Mathf.Sin(TwoPi * 5.7f * t) + jitter * 0.12f);
            phase += f0 / Rate;
            if (phase >= 1f)
            {
                phase -= 1f;
                period++;
                shimmer = 1f - Range(rng, 0f, 0.25f) - (period % 2 == 0 ? 0f : roughness * 0.55f);
            }

            float p = phase;
            float pulse = p < 0.4f ? 0.5f * (1f - Mathf.Cos(Mathf.PI * p / 0.4f)) : p < 0.56f ? Mathf.Cos(Mathf.PI * (p - 0.4f) / 0.32f) : 0f;
            float excite = ((pulse - previous) * 25f + pulse * 0.25f) * shimmer;
            previous = pulse;
            excite += Noise(rng) * breath * (0.35f + pulse);

            float voice = 0f;
            for (int k = 0; k < 4; k++) voice += formants[k].Tick(excite) * gains[k];
            data[i] = voice;
        }

        // Normaliza e satura (grito "estourando" a garganta), com envelope.
        float peak = 0.0001f;
        for (int i = 0; i < data.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / Rate;
            float u = t / duration;
            float env = Attack(t, 0.04f) * Mathf.Clamp01((1f - u) / 0.18f);
            data[i] = (float)System.Math.Tanh(data[i] / peak * drive) * env;
        }
        return data;
    }

    // Grito longo: sobe rápido, segura lá em cima tremendo e a voz quebra no fim.
    private static AudioClip Scream(System.Random rng)
    {
        var data = ScreamData(rng);
        AddRoom(data, 0.25f);
        return Build("Scream", data, 0.95f, Rate, fadeOut: 0.2f);
    }

    // O mesmo grito, mas com a boca cheia de terra: só os graves passam.
    private static AudioClip MuffledScream(System.Random rng)
    {
        var data = ScreamData(rng);
        var lp = new LowPass();
        var lp2 = new LowPass();
        for (int i = 0; i < data.Length; i++) data[i] = lp2.Step(lp.Step(data[i], 520f, Rate), 520f, Rate);
        Thud(data, (int)(1.7f * Rate), rng, 45f, 6f, 0.6f);
        return Build("MuffledScream", data, 0.9f, Rate, fadeOut: 0.3f);
    }

    // Sussurro: fala sem voz (sílabas de ruído passando por formantes de vogais), com consoantes chiadas.
    // Algumas variações saem ao contrário, que soa ainda mais errado.
    private static AudioClip Whisper(System.Random rng, int v)
    {
        float[,] vowels = { { 800f, 1200f }, { 500f, 1850f }, { 320f, 2250f }, { 520f, 900f }, { 360f, 780f } };
        int syllables = 5 + rng.Next(6);
        float duration = 0.25f;
        var plan = new System.Collections.Generic.List<(float start, float length, int vowel, bool hiss)>();
        for (int s = 0; s < syllables; s++)
        {
            float length = Range(rng, 0.09f, 0.24f);
            plan.Add((duration, length, rng.Next(5), rng.NextDouble() < 0.45));
            duration += length + Range(rng, 0.01f, 0.09f);
        }
        duration += 0.3f;

        var data = Buffer(duration);
        foreach (var (start, length, vowel, hiss) in plan)
        {
            var f1 = new Reso(vowels[vowel, 0], 110f, Rate);
            var f2 = new Reso(vowels[vowel, 1], 160f, Rate);
            var sibilant = new Reso(Range(rng, 4500f, 6500f), 1500f, Rate);
            int from = (int)(start * Rate);
            int count = (int)(length * Rate);
            for (int i = 0; i < count && from + i < data.Length; i++)
            {
                float u = (float)i / count;
                float n = Noise(rng);
                float consonant = hiss && u < 0.35f ? sibilant.Tick(n) * Mathf.Sin(Mathf.PI * u / 0.35f) * 1.6f : 0f;
                float env = Mathf.Sin(Mathf.PI * u);
                data[from + i] += (f1.Tick(n) + f2.Tick(n) * 0.7f) * env * env + consonant;
            }
        }
        if (v % 3 == 2) System.Array.Reverse(data);
        AddRoom(data, 0.35f);
        return Build("Whisper", data, 0.5f, Rate, fadeOut: 0.1f);
    }

    private static float[] ScreamData(System.Random rng)
    {
        const float duration = 2.6f;
        var data = VoiceData(rng, duration,
            u => u < 0.1f ? Mathf.Lerp(240f, 540f, u / 0.1f)
               : u < 0.7f ? 540f - 40f * (u - 0.1f)
               : Mathf.Lerp(515f, 300f, (u - 0.7f) / 0.3f),
            roughness: 0.55f, breath: 0.4f, VowelAh, drive: 2.6f);
        // Segunda camada uma oitava abaixo, mais rouca: dá corpo de peito ao grito.
        var low = VoiceData(rng, duration,
            u => u < 0.1f ? Mathf.Lerp(120f, 270f, u / 0.1f) : u < 0.7f ? 265f : Mathf.Lerp(262f, 150f, (u - 0.7f) / 0.3f),
            roughness: 0.8f, breath: 0.5f, VowelAh, drive: 3f);
        for (int i = 0; i < data.Length; i++) data[i] = data[i] * 0.75f + low[i] * 0.45f;
        return data;
    }

    // Gemido de dor entre os dentes: curto, grave, rasgado e com bastante ar.
    private static AudioClip PainGrunt(System.Random rng, int v)
    {
        float duration = 0.45f + v * 0.12f;
        float baseF = 135f + v * 18f;
        float peakF = baseF * (1.35f + v * 0.12f);
        var data = VoiceData(rng, duration,
            u => u < 0.25f ? Mathf.Lerp(baseF, peakF, u / 0.25f) : Mathf.Lerp(peakF, baseF * 0.85f, (u - 0.25f) / 0.75f),
            roughness: 0.75f, breath: 0.7f, v % 2 == 0 ? VowelUh : VowelAh, drive: 2.2f);
        AddRoom(data, 0.2f);
        return Build("PainGrunt", data, 0.8f, Rate, fadeOut: 0.06f);
    }

    // Respiração ofegante em loop (4 respirações curtas, entra/sai), começando e terminando em silêncio.
    private static AudioClip Panting(System.Random rng)
    {
        const float cycle = 0.55f;
        var data = Buffer(cycle * 4f);
        var inhale = new[] { new Reso(1600f, 900f, Rate), new Reso(2900f, 1200f, Rate) };
        var exhale = new[] { new Reso(720f, 300f, Rate), new Reso(1250f, 400f, Rate) };
        float phase = 0f;
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / Rate;
            float u = (t % cycle) / cycle;
            float n = Noise(rng);
            float sample;
            if (u < 0.4f)
            {
                float e = Mathf.Sin(Mathf.PI * u / 0.4f);
                sample = (inhale[0].Tick(n) + inhale[1].Tick(n) * 0.6f) * e * e * 0.8f;
            }
            else
            {
                float w = (u - 0.4f) / 0.6f;
                float e = Mathf.Sin(Mathf.PI * Mathf.Sqrt(w));
                phase += 150f / Rate;
                float voiced = Saw(phase) * 0.08f * e;
                sample = (exhale[0].Tick(n + voiced) + exhale[1].Tick(n + voiced) * 0.7f) * e * e;
            }
            data[i] = sample;
        }
        return Build("Panting", data, 0.6f, Rate, fadeOut: 0f);
    }

    // ── Transição de cena ────────────────────────────────────────────────────

    // Tela fechando: ar sendo sugado (ruído abrindo e crescendo) + ronco grave subindo, termina num baque abafado.
    private static AudioClip TransitionOut(System.Random rng)
    {
        const float rise = 1.0f;
        var data = Buffer(rise + 0.6f);
        var lp = new LowPass();
        var lp2 = new LowPass();
        float phase = 0f;
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / Rate;
            float u = Mathf.Clamp01(t / rise);
            float swell = t < rise ? u * u * u : Decay(t - rise, 25f);
            float cutoff = Mathf.Lerp(180f, 2200f, u * u);
            float air = lp2.Step(lp.Step(Noise(rng), cutoff, Rate), cutoff * 1.4f, Rate) * swell * 3f;
            phase += Mathf.Lerp(38f, 70f, u) / Rate;
            float rumble = Mathf.Sin(TwoPi * phase) * swell * 0.7f;
            data[i] = air + rumble;
        }
        Thud(data, (int)(rise * Rate), rng, 50f, 9f, 0.9f);
        AddRoom(data, 0.3f);
        return Build("TransitionOut", data, 0.65f, Rate, fadeOut: 0.2f);
    }

    // Tela abrindo no lugar novo: baque grave e um "ar" que vai assentando, com um tom estranho bem baixo.
    private static AudioClip TransitionIn(System.Random rng)
    {
        var data = Buffer(2f);
        Thud(data, 0, rng, 42f, 3.5f, 1f);
        var lp = new LowPass();
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / Rate;
            float cutoff = Mathf.Lerp(1500f, 160f, Mathf.Clamp01(t / 1.4f));
            float air = lp.Step(Noise(rng), cutoff, Rate) * Decay(t, 2.2f) * Attack(t, 0.02f) * 2f;
            float tone = (Mathf.Sin(TwoPi * 220f * t) + Mathf.Sin(TwoPi * 233.1f * t)) * Decay(t, 1.6f) * Attack(t, 0.15f) * 0.06f;
            data[i] += air + tone;
        }
        AddRoom(data, 0.35f);
        return Build("TransitionIn", data, 0.55f, Rate, fadeOut: 0.4f);
    }

    // ── Loops de ambiente ────────────────────────────────────────────────────

    private static AudioClip MakeLoop(Ambience ambience)
    {
        var rng = new System.Random(1000 + (int)ambience);
        switch (ambience)
        {
            case Ambience.Menu:
            {
                var drone = Drone(rng, 12f, LoopRate);
                return drone;
            }
            case Ambience.Cemetery: return Cemetery(rng);
            case Ambience.Corridor: return Interior("Amb_Corridor", rng, hum: 0.06f, flicker: true);
            case Ambience.Meeting: return Interior("Amb_Meeting", rng, hum: 0.025f, flicker: false);
            default: return Interior("Amb_Room", rng, hum: 0.015f, flicker: false);
        }
    }

    // Vento com rajadas + assobio + grilos.
    private static AudioClip Cemetery(System.Random rng)
    {
        const float duration = 16f;
        const int rate = LoopRate;
        var data = Buffer(duration + 2f, rate);
        var lp = new LowPass();
        var lp2 = new LowPass();
        var gust = Slow(rng, 1.4f);
        var whistle = new Reso(650f, 40f, rate);

        // Dois grilos com ritmos diferentes.
        float[] cricketFreq = { 4300f, 3700f };
        float[] cricketNext = { 0.3f, 1.1f };
        float[] cricketStart = { -10f, -10f };
        float[] cricketGain = { 0.035f, 0.025f };

        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / rate;
            float g = gust(t);
            float n = Noise(rng);
            float wind = lp2.Step(lp.Step(n, 220f + 650f * g, rate), 500f + 800f * g, rate) * (0.25f + 0.75f * g) * 2.2f;
            wind += whistle.Tick(n) * g * g * 0.25f;

            float crickets = 0f;
            for (int c = 0; c < 2; c++)
            {
                if (t >= cricketNext[c])
                {
                    cricketStart[c] = t;
                    cricketNext[c] = t + Range(rng, 0.55f, 1.4f);
                }
                float local = t - cricketStart[c];
                if (local < 0.12f)
                {
                    // Três pulsos rápidos por "cri".
                    float pulse = Mathf.Max(0f, Mathf.Sin(TwoPi * 25f * local));
                    crickets += Mathf.Sin(TwoPi * cricketFreq[c] * t) * pulse * pulse * cricketGain[c] * (1f - g * 0.6f);
                }
            }
            data[i] = wind + crickets;
        }
        data = Seamless(data, 2 * rate);
        return Build("Amb_Cemetery", data, 0.55f, rate, fadeOut: 0f);
    }

    // Tom de sala: ruído bem grave + zumbido elétrico baixinho (lâmpada fluorescente no corredor).
    private static AudioClip Interior(string name, System.Random rng, float hum, bool flicker)
    {
        const float duration = 10f;
        const int rate = LoopRate;
        var data = Buffer(duration + 1.5f, rate);
        var lp = new LowPass();
        var lp2 = new LowPass();
        var slow = Slow(rng, 3f);
        float flick = 1f;
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / rate;
            float room = lp2.Step(lp.Step(Noise(rng), 160f, rate), 220f, rate) * 4f * (0.7f + 0.3f * slow(t));
            if (flicker && rng.NextDouble() < 0.6 / rate) flick = 0.3f;
            flick += (1f - flick) * 0.0004f;
            float buzz = (Mathf.Sin(TwoPi * 120f * t) * 0.6f + Mathf.Sin(TwoPi * 240f * t) * 0.3f + Mathf.Sin(TwoPi * 360f * t) * 0.15f
                          + Saw(120f * t) * 0.08f) * hum * flick * 10f;
            data[i] = room + buzz;
        }
        data = Seamless(data, (int)(1.5f * rate));
        return Build(name, data, flicker ? 0.35f : 0.25f, rate, fadeOut: 0f);
    }
}
