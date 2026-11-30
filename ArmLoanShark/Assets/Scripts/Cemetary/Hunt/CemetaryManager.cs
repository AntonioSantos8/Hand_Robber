using System.Collections;
using UnityEngine;

public class CemetaryManager : MonoBehaviour
{
    [Header("Hiding")]
    [SerializeField] private KeyCode leaveKey = KeyCode.Mouse0;
    [Tooltip("Opcional: objeto de UI que fica ligado enquanto o jogador está escondido (ex.: texto \"Clique para sair\").")]
    [SerializeField] private GameObject hidingPrompt;

    [Header("Escondido tempo demais")]
    [Tooltip("Segundos escondido até começarem as coisas estranhas (sussurros, terra caindo, mãos).")]
    [SerializeField] private float strangeAfter = 15f;
    [Tooltip("Segundos escondido até morrer enterrado vivo.")]
    [SerializeField] private float deathAfter = 30f;
    [Tooltip("Fora da cova, o tempo acumulado baixa esta vez mais rápido do que sobe (sair e entrar de novo não zera na hora).")]
    [SerializeField] private float recoverySpeed = 2f;
    [Tooltip("Duração da morte (terra cobrindo a tela) antes da tela de morte.")]
    [SerializeField] private float burialSeconds = 2.2f;

    private HidingSpot currentSpot;
    private Transform player;
    private CharacterController playerCollider;
    private PlayerMotor playerMotor;
    private Vector3 exitPosition;
    private int lastToggleFrame = -1;

    private float dread;
    private bool dying;
    private GraveDreadFx dreadFx;
    private AudioSource dreadBreath;
    private float nextWhisper;
    private float nextBeat;
    private float nextClump;

    public bool IsHiding { get { return currentSpot != null; } }

    /// <summary>Onde o jogador vai reaparecer ao sair do esconderijo atual.</summary>
    public Vector3 ExitPosition { get { return exitPosition; } }

    private void Awake()
    {
        if (hidingPrompt != null) hidingPrompt.SetActive(false);
        dreadBreath = GameAudio.CreateLoopSource(transform, Sfx.Panting, spatial: false, name: "GraveBreathAudio");
    }

    private void Update()
    {
        UpdateDread();

        if (!IsHiding || dying || Time.frameCount == lastToggleFrame) return;
        if (GameDirector.Instance != null && GameDirector.Instance.CurrentState != GameState.Exploring) return;

        if (Input.GetKeyDown(leaveKey)) Leave();
    }

    public void Hide(HidingSpot spot)
    {
        if (spot == null || IsHiding || dying || Time.frameCount == lastToggleFrame) return;
        if (!FindPlayer()) return;

        currentSpot = spot;
        lastToggleFrame = Time.frameCount;
        exitPosition = spot.ExitPoint != null ? spot.ExitPoint.position : player.position;

        // Com o CharacterController desligado o jogador não anda e o monstro não encosta nele.
        playerMotor.LockMove();
        playerCollider.enabled = false;
        player.position = spot.HidePoint.position;

        InteractionSystem.Instance?.ClearCurrentTarget();
        if (hidingPrompt != null) hidingPrompt.SetActive(true);
        GameAudio.Play2D(Sfx.DirtRustle, 0.8f);
    }

    public void Leave()
    {
        if (!IsHiding || dying) return;

        player.position = exitPosition;
        GameAudio.Play2D(Sfx.DirtRustle, 0.7f);
        Release();
    }

    private void Release()
    {
        currentSpot = null;
        lastToggleFrame = Time.frameCount;
        if (hidingPrompt != null) hidingPrompt.SetActive(false);
        StopDreadEffects();
        if (player == null) return;

        playerCollider.enabled = true;
        if (GameDirector.Instance == null || GameDirector.Instance.CurrentState == GameState.Exploring)
            playerMotor.UnlockMove();
    }

    // ── Escondido tempo demais ───────────────────────────────────────────────

    // O tempo só conta com o jogador no controle (não em pause, diálogo, cutscene). Escondido sobe;
    // fora da cova desce mais rápido. Passou de strangeAfter: sussurros, terra e mãos, cada vez mais
    // fortes. Chegou em deathAfter: enterrado vivo.
    private void UpdateDread()
    {
        if (dying) return;
        bool exploring = GameDirector.Instance == null || GameDirector.Instance.CurrentState == GameState.Exploring;
        if (!exploring) return;

        if (IsHiding) dread += Time.deltaTime;
        else dread = Mathf.Max(0f, dread - Time.deltaTime * recoverySpeed);

        bool strange = IsHiding && dread >= strangeAfter;
        if (!strange)
        {
            if (dreadFx != null || (dreadBreath != null && dreadBreath.isPlaying)) StopDreadEffects();
            return;
        }

        float level = Mathf.Clamp01((dread - strangeAfter) / Mathf.Max(0.1f, deathAfter - strangeAfter));
        if (dreadFx == null)
        {
            dreadFx = GraveDreadFx.Create();
            GameAudio.Play2D(Sfx.StingerLow, 0.45f, 0f);
            nextWhisper = 0.3f;
            nextBeat = 0f;
            nextClump = 1.5f;
        }
        dreadFx.SetLevel(level);
        ScreenShake.SetSustained(this, Mathf.Lerp(0.05f, 0.32f, level));

        if (dreadBreath != null)
        {
            dreadBreath.volume = Mathf.Lerp(0.15f, 0.75f, level);
            dreadBreath.pitch = Mathf.Lerp(0.9f, 1.25f, level);
            if (!dreadBreath.isPlaying) dreadBreath.Play();
        }

        PlayDreadSounds(level);

        if (dread >= deathAfter) StartCoroutine(BuriedAlive());
    }

    private void PlayDreadSounds(float level)
    {
        float dt = Time.deltaTime;

        // Sussurros em volta da cabeça, cada vez mais perto, mais altos e mais frequentes.
        nextWhisper -= dt;
        if (nextWhisper <= 0f)
        {
            nextWhisper = Mathf.Lerp(3.2f, 0.6f, level) * Random.Range(0.7f, 1.3f);
            var head = Camera.main != null ? Camera.main.transform.position : (player != null ? player.position : transform.position);
            Vector2 dir = Random.insideUnitCircle.normalized;
            float distance = Mathf.Lerp(1.6f, 0.5f, level);
            GameAudio.PlayAt(Sfx.Whisper, head + new Vector3(dir.x, Random.Range(-0.2f, 0.4f), dir.y) * distance,
                Mathf.Lerp(0.35f, 0.95f, level), 0.3f, 6f, 0.1f);
        }

        // Coração disparando.
        nextBeat -= dt;
        if (nextBeat <= 0f)
        {
            nextBeat = 60f / Mathf.Lerp(75f, 155f, level);
            GameAudio.Play2D(Sfx.Heartbeat, Mathf.Lerp(0.35f, 0.85f, level), 0.02f);
        }

        // Pás de terra caindo em cima dele.
        nextClump -= dt;
        if (nextClump <= 0f)
        {
            nextClump = Mathf.Lerp(3.5f, 0.9f, level) * Random.Range(0.7f, 1.3f);
            GameAudio.Play2D(Sfx.DirtRustle, Mathf.Lerp(0.4f, 0.9f, level));
            ScreenShake.Add(Mathf.Lerp(0.1f, 0.3f, level));
            dreadFx?.Clump(Mathf.RoundToInt(Mathf.Lerp(10f, 45f, level)));
        }
    }

    // Morte: a terra cobre tudo, grito abafado, preto e a tela de morte. Só depois do clique ele renasce
    // no portão do cemitério (igual ao jumpscare).
    private IEnumerator BuriedAlive()
    {
        dying = true;
        GameDirector.Instance?.SetState(GameState.Cutscene);
        var hunt = GetComponentInChildren<CemetaryHunt>(true);
        if (hidingPrompt != null) hidingPrompt.SetActive(false); // antes do save da morte, pra não ser salvo ligado
        if (hunt != null && hunt.isActiveAndEnabled) hunt.BeginDeath();
        ScreenShake.SetSustained(this, 0f);
        ScreenShake.Add(0.8f);
        GameAudio.Play2D(Sfx.MuffledScream, 1f, 0.02f);
        GameAudio.Play2D(Sfx.DirtRustle, 1f);
        if (dreadFx == null) dreadFx = GraveDreadFx.Create();
        dreadFx.PlayBurial(burialSeconds * 0.8f);

        yield return new WaitForSeconds(burialSeconds * 0.45f);
        GameAudio.Play2D(Sfx.DirtRustle, 1f);
        ScreenShake.Add(0.5f);
        yield return new WaitForSeconds(burialSeconds * 0.55f);
        if (dreadBreath != null) dreadBreath.Stop();
        yield return new WaitForSeconds(0.8f); // escuro e silêncio

        bool respawned = false;
        if (hunt != null && hunt.isActiveAndEnabled)
            hunt.KillPlayer(() => { LeaveGraveDead(); respawned = true; });
        else
            BloodGameOver.ShowDeath(null, "", () =>
            {
                LeaveGraveDead();
                if (player != null) player.position = exitPosition;
                respawned = true;
            });

        yield return new WaitUntil(() => respawned);
        dread = 0f;
        dying = false;
    }

    // Chamado com a tela de morte ainda cobrindo tudo: solta o jogador da cova e limpa os efeitos dela.
    // Quem devolve o controle é a tela de morte.
    private void LeaveGraveDead()
    {
        if (this == null) return;
        currentSpot = null;
        lastToggleFrame = Time.frameCount;
        if (hidingPrompt != null) hidingPrompt.SetActive(false);
        if (playerCollider != null) playerCollider.enabled = true;
        if (dreadFx != null) Destroy(dreadFx.gameObject);
        dreadFx = null;
    }

    private void StopDreadEffects()
    {
        ScreenShake.SetSustained(this, 0f);
        if (dreadBreath != null) dreadBreath.Stop();
        if (dreadFx != null && !dying) dreadFx.Release();
        if (!dying) dreadFx = null;
    }

    private bool FindPlayer()
    {
        if (player != null) return true;

        var controller = GameManager.Instance != null ? GameManager.Instance.GetPlayerController() : null;
        if (controller == null) return false;

        playerCollider = controller.GetComponent<CharacterController>();
        playerMotor = controller.GetComponent<PlayerMotor>();
        if (playerCollider == null || playerMotor == null) return false;

        player = controller.transform;
        return true;
    }

    // Cemitério desligado (troca de cena, load): solta o jogador sem mexer na posição,
    // porque quem desligou a cena já vai reposicionar ele.
    private void OnDisable()
    {
        if (dying)
        {
            // A corrotina da morte morre junto: libera o que ela prendeu.
            dying = false;
            if (dreadFx != null) Destroy(dreadFx.gameObject);
            dreadFx = null;
            if (GameDirector.Instance != null && GameDirector.Instance.CurrentState == GameState.Cutscene)
                GameDirector.Instance.SetState(GameState.Exploring);
        }
        if (IsHiding) Release();
        StopDreadEffects();
        dread = 0f;
    }
}
