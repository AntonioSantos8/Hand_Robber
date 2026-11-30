using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;

/// <summary>
/// Objetivo dos braços: achar os braços do cemitério, esperar, tocar a cutscene da revelação,
/// cortar o próprio braço segurando uma tecla e entregar tudo pros agiotas.
/// Coloque em um objeto que fica SEMPRE ativo (não dentro do Cemiterio), porque a entrega
/// acontece em outra cena.
///
/// O progresso é lido do inventário e das entregas, então o save/load já funciona:
/// - braços achados  = CollectableInteractable com o Arm Item (Advance On Collect desligado)
/// - entregas        = PuzzleInteractable nos agiotas com Required Item Id = ItemId do braço
/// </summary>
public class ArmQuest : MonoBehaviour
{
    private enum Stage { Searching, WaitingReveal, Reveal, CutArm, Deliver, Done }

    [Header("Braços")]
    [SerializeField] private ItemSO armItem;
    [Tooltip("Quantos braços existem pra achar no cemitério. O último é o do próprio jogador.")]
    [SerializeField] private int armsToFind = 2;

    [Header("Revelação")]
    [Tooltip("Segundos de espera depois de achar o último braço do cemitério (o jogador fica procurando o terceiro).")]
    [SerializeField] private float revealDelay = 60f;
    [Tooltip("Opcional: cutscene que mostra que o terceiro braço é o do jogador. Sem ela, pula direto pro corte.")]
    [SerializeField] private PlayableDirector revealCutscene;

    [Header("Cortar o braço")]
    [SerializeField] private KeyCode cutKey = KeyCode.E;
    [Tooltip("Quanto tempo segurando a tecla pra cortar.")]
    [SerializeField] private float cutHoldSeconds = 5.5f;
    [Tooltip("Opcional: barra que aparece e enche enquanto o jogador segura a tecla.")]
    [SerializeField] private UnityEngine.UI.Slider cutProgressBar;
    [Tooltip("Avança a narrativa ao cortar o braço, pra o load não voltar pra cutscene do portão do cemitério.")]
    [SerializeField] private bool advanceNarrativeOnArmCut = true;
    [Tooltip("Capítulo do cemitério. Com o braço já cortado, o load pula ele em vez de repetir a cutscene do portão.")]
    [SerializeField] private SceneChapter questChapter;

    [Header("Cortar o braço: efeitos")]
    [Tooltip("Grito no corte. Vazio = grito gerado por código.")]
    [SerializeField] private AudioClip screamClip;
    [Tooltip("Segundos de choque depois do corte (sangue, grito, tremor) antes de ir pros agiotas.")]
    [SerializeField] private float aftermathSeconds = 4.5f;

    [Header("Entrega")]
    [Tooltip("Um PuzzleInteractable por agiota (ou um só, se a entrega for única).")]
    [SerializeField] private PuzzleInteractable[] deliveries;

    [Header("Mission Text")]
    [Tooltip("{0} = braços que o jogador já tem.")]
    [SerializeField] private string searchingText = "Find 3 arms ({0}/3)";
    [SerializeField] private string cutText = "Cut off your own arm (hold E)";
    [Tooltip("{0} = entregues, {1} = total de entregas.")]
    [SerializeField] private string deliverText = "Deliver the arms to the loan sharks ({0}/{1})";
    [Tooltip("Texto depois da última entrega. Vazio = apaga o texto da missão.")]
    [SerializeField] private string doneText = "";

    [Header("Final")]
    [Tooltip("Último diálogo da cena. Toca depois da última entrega e toda vez que um save com tudo entregue é carregado.")]
    [SerializeField] private DialogueSO finalDialogue;
    [Tooltip("Espera antes do diálogo final (segundos).")]
    [SerializeField] private float finalDialogueDelay = 1f;
    [SerializeField] private UnityEvent onFinalDialogueEnd;
    [Tooltip("Depois do diálogo final, a tela enche de sangue e dá game over.")]
    [SerializeField] private bool gameOverAfterFinalDialogue = true;
    [Tooltip("Respingos que batem na tela no game over.")]
    [SerializeField] private Texture2D[] bloodSplatters;
    [Tooltip("Antes do game over, um agiota atira no jogador, que cai pra trás.")]
    [SerializeField] private bool shootPlayer = true;
    [Tooltip("Quem atira. Vazio = o agiota que estiver mais na frente da câmera.")]
    [SerializeField] private Transform shooter;
    [Tooltip("Som do tiro. Vazio = estampido gerado por código.")]
    [SerializeField] private AudioClip gunshotSound;

    [Header("Eventos")]
    [Tooltip("A cutscene acabou e o jogador já pode cortar o braço.")]
    [SerializeField] private UnityEvent onRevealFinished;
    [Tooltip("Progresso do corte de 0 a 1 (ligue num Image.fillAmount ou Slider.value).")]
    [SerializeField] private UnityEvent<float> onCutProgress;
    [SerializeField] private UnityEvent onArmCut;
    [SerializeField] private UnityEvent onAllDelivered;

    private Stage stage = Stage.Searching;
    private float revealTimer;
    private float cutHold;
    private int shownArms = -1;
    private bool restartMission; // perdeu os braços: mostra a missão zerada quando o jogador renascer
    private int shownDelivered = -1;
    private bool finalDialoguePending;
    private float finalDialogueTimer;
    private EventsFunc eventsFunc;
    private AudioSource sawSource;
    private AudioSource pantSource;
    private int lastObtained = -1;
    private ArmCutFx cutFx;
    private int nextGrunt;
    private float pantLevel;
    private bool aftermath;
    private Vector2 barBase;
    private WoundedFx woundedFx;
    private PlayerMotor playerMotor;

    // Respiração ofegante que fica depois do corte, enquanto ele sangra até a entrega.
    private const float WoundedPanting = 0.35f;

    // Momentos do corte (progresso) em que ele geme de dor, espirra sangue e a tela dá um tranco.
    private static readonly float[] GruntAt = { 0.1f, 0.27f, 0.45f, 0.62f, 0.78f, 0.9f };

    private int TotalArms => armsToFind + 1;

    public Texture2D[] BloodSplatters => bloodSplatters;

    /// <summary>
    /// Morreu no cemitério: perde os braços que carregava, que voltam pro cemitério em lugares sorteados,
    /// e a busca recomeça. Depois de cortar o próprio braço não perde mais nada (a história já avançou).
    /// Devolve quantos braços perdeu.
    /// </summary>
    public int LoseCarriedArms()
    {
        if (armItem == null || Inventory.Instance == null) return 0;
        if (stage >= Stage.Deliver || CountHeld() + CountDelivered() >= TotalArms) return 0;

        int lost = 0;
        while (Inventory.Instance.RemoveItem(armItem)) lost++;
        if (lost == 0) return 0;

        foreach (var collectable in FindObjectsByType<CollectableInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (collectable.Item == armItem) collectable.ResetCollectable();
        }
        foreach (var spawner in FindObjectsByType<ArmSpawner>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            spawner.Scatter();

        // Pode ter morrido no meio do corte: limpa a barra, o sangue, a serra e o tremor.
        if (stage == Stage.Reveal) StopReveal();
        SetCutProgress(0f);
        ShakeBar(0f);
        UpdateSawSound(false);
        ScreenShake.SetSustained(this, 0f);
        if (cutFx != null) Destroy(cutFx.gameObject);
        cutFx = null;
        nextGrunt = 0;

        stage = Stage.Searching;
        lastObtained = 0;
        shownArms = 0;
        restartMission = true;
        return lost;
    }

    /// <summary>
    /// Usado pelo load (depois do inventário e das entregas já restaurados): true se o save está
    /// parado no capítulo do cemitério mas o braço já foi cortado, ou seja, esse capítulo acabou.
    /// Cobre também saves feitos antes do corte avançar a narrativa.
    /// </summary>
    public bool IsChapterFinished(int chapterIndex)
    {
        if (questChapter == null || armItem == null || Inventory.Instance == null || GameDirector.Instance == null)
            return false;

        var chapters = GameDirector.Instance.Chapters;
        if (chapters == null || chapterIndex < 0 || chapterIndex >= chapters.Count) return false;
        if (chapters[chapterIndex] != questChapter) return false;

        return CountHeld() + CountDelivered() >= TotalArms;
    }

    private void Awake()
    {
        if (cutProgressBar != null)
        {
            cutProgressBar.gameObject.SetActive(false);
            barBase = ((RectTransform)cutProgressBar.transform).anchoredPosition;
            var background = cutProgressBar.transform.Find("Background");
            if (background != null && background.TryGetComponent(out UnityEngine.UI.Image image)) image.color = new Color(0.08f, 0f, 0f, 0.8f);
        }
        sawSource = GameAudio.CreateLoopSource(transform, Sfx.SawLoop, spatial: false, name: "CutArmAudio");
        pantSource = GameAudio.CreateLoopSource(transform, Sfx.Panting, spatial: false, name: "PantingAudio");
    }

    private void OnDisable()
    {
        if (sawSource != null) sawSource.Stop();
        if (pantSource != null) pantSource.Stop();
        ScreenShake.SetSustained(this, 0f);
        if (woundedFx != null) woundedFx.SetActive(false, false);
        if (playerMotor != null) playerMotor.SetWounded(false);
    }

    private void OnDestroy()
    {
        if (woundedFx != null) Destroy(woundedFx.gameObject);
    }

    private void Update()
    {
        if (armItem == null || Inventory.Instance == null) return;

        int delivered = CountDelivered();
        int obtained = CountHeld() + delivered;
        Resync(obtained, delivered);
        if (stage != Stage.CutArm)
        {
            UpdateSawSound(false);
            if (!aftermath) UpdatePanting(IsWounded ? WoundedPanting : 0f);
        }

        switch (stage)
        {
            case Stage.Searching: UpdateSearching(obtained); break;
            case Stage.WaitingReveal: UpdateWaitingReveal(); break;
            case Stage.Reveal: UpdateReveal(); break;
            case Stage.CutArm: UpdateCutArm(); break;
            case Stage.Deliver: UpdateDeliver(delivered); break;
            case Stage.Done: UpdateDone(); break;
        }

        UpdateWounded();
    }

    // Braço cortado e ainda vivo: sangrando, tremendo e gemendo (vale também no load de um save já cortado).
    private bool IsWounded => (stage == Stage.Deliver || stage == Stage.Done)
                              && (GameDirector.Instance == null || GameDirector.Instance.CurrentState != GameState.GameOver);

    private void UpdateWounded()
    {
        // Perdendo sangue: anda devagar, mancando, sem correr (o PlayerMotor entra nisso aos poucos).
        if (playerMotor == null && GameManager.Instance != null)
        {
            var controller = GameManager.Instance.GetPlayerController();
            if (controller != null) playerMotor = controller.GetComponent<PlayerMotor>();
        }
        if (playerMotor != null) playerMotor.SetWounded(IsWounded);

        // Durante o choque do corte o ArmCutFx já cobre a tela; o ferimento entra quando ele acaba.
        bool active = IsWounded && !aftermath;
        if (active && woundedFx == null) woundedFx = WoundedFx.Create(bloodSplatters);
        if (woundedFx == null) return;
        // Gemidos só com o jogador no controle, pra não falar por cima do diálogo final.
        woundedFx.SetActive(active, IsExploring());
    }

    // Um load (ou reset) muda o inventário por fora. Aqui o estágio volta a bater com ele,
    // sem disparar os eventos de novo.
    private void Resync(int obtained, int delivered)
    {
        if (obtained < armsToFind && stage != Stage.Searching)
        {
            if (stage == Stage.Reveal) StopReveal();
            SetCutProgress(0f);
            stage = Stage.Searching;
            shownArms = -1;
        }
        else if (obtained >= TotalArms && stage < Stage.Deliver)
        {
            if (stage == Stage.Reveal) StopReveal();
            SetCutProgress(0f);
            stage = AllDelivered(delivered) ? Stage.Done : Stage.Deliver;
            shownDelivered = -1;
            if (stage == Stage.Done) EnterDone();
        }
    }

    private void UpdateSearching(int obtained)
    {
        // Achou mais um braço jogando (não no load): batida grave de susto.
        if (lastObtained >= 0 && obtained > lastObtained && IsExploring())
            GameAudio.Play2D(Sfx.StingerLow, 0.7f, 0f);
        lastObtained = obtained;

        // Só depois de renascer: o texto (e o som dele) não aparecem por cima da tela de morte.
        if (restartMission && IsExploring())
        {
            restartMission = false;
            shownArms = obtained;
            SetMission(string.Format(searchingText, obtained));
        }

        if (obtained != shownArms)
        {
            shownArms = obtained;
            if (obtained > 0) SetMission(string.Format(searchingText, obtained));
        }

        if (obtained < armsToFind) return;

        stage = Stage.WaitingReveal;
        revealTimer = revealDelay;
    }

    private void UpdateWaitingReveal()
    {
        // Só conta com o jogador no controle, pra cutscene não começar no meio de um susto ou diálogo.
        if (!IsExploring()) return;

        revealTimer -= Time.deltaTime;
        if (revealTimer > 0f) return;

        stage = Stage.Reveal;
        if (revealCutscene == null || !revealCutscene.gameObject.activeInHierarchy)
        {
            FinishReveal();
            return;
        }

        GameDirector.Instance?.SetState(GameState.Cutscene);
        GameAudio.Play2D(Sfx.Stinger, 0.8f, 0f);
        GameAudio.Play2D(Sfx.Drone, 0.6f, 0f);
        revealCutscene.time = 0;
        revealCutscene.Play();
    }

    private void UpdateReveal()
    {
        // O teste de tempo cobre Timelines com Wrap Mode "Hold", que nunca param sozinhas.
        bool playing = revealCutscene != null && revealCutscene.state == PlayState.Playing
                       && revealCutscene.time < revealCutscene.duration - 0.02;
        if (playing) return;
        FinishReveal();
    }

    private void FinishReveal()
    {
        ReleaseCutsceneState();
        stage = Stage.CutArm;
        cutHold = 0f;
        nextGrunt = 0;
        SetMission(cutText);
        onRevealFinished?.Invoke();
    }

    private void StopReveal()
    {
        if (revealCutscene != null && revealCutscene.state == PlayState.Playing) revealCutscene.Stop();
        ReleaseCutsceneState();
    }

    private void ReleaseCutsceneState()
    {
        if (GameDirector.Instance != null && GameDirector.Instance.CurrentState == GameState.Cutscene)
            GameDirector.Instance.SetState(GameState.Exploring);
    }

    private void UpdateCutArm()
    {
        if (!IsExploring())
        {
            UpdateSawSound(false);
            ScreenShake.SetSustained(this, 0f);
            if (cutFx != null) cutFx.SetCutting(false, CutProgress);
            return;
        }

        float target = Mathf.Max(cutHoldSeconds, 0.01f);
        bool cutting = Input.GetKey(cutKey);
        if (cutting)
            SetCutProgress(cutHold + Time.deltaTime);
        else if (cutHold > 0f)
            SetCutProgress(Mathf.Max(0f, cutHold - Time.deltaTime * 0.6f));
        UpdateSawSound(cutting);

        float progress = CutProgress;
        if (cutting && cutFx == null) cutFx = ArmCutFx.Create(bloodSplatters);
        if (cutFx != null) cutFx.SetCutting(cutting, progress);
        ScreenShake.SetSustained(this, cutting ? 0.18f + 0.42f * progress : 0f);
        UpdatePanting(cutHold > 0f ? Mathf.Lerp(0.35f, 0.9f, progress) : 0f);
        ShakeBar(cutting ? progress : 0f);

        // Gemidos de dor em marcos do corte, cada um com um jorro de sangue e um tranco na tela.
        while (cutting && nextGrunt < GruntAt.Length && progress >= GruntAt[nextGrunt])
        {
            nextGrunt++;
            GameAudio.Play2D(Sfx.PainGrunt, Mathf.Lerp(0.6f, 0.95f, progress), 0.04f);
            GameAudio.Play2D(Sfx.Splat, 0.5f);
            ScreenShake.Add(0.25f + 0.3f * progress);
            if (cutFx != null) cutFx.Spurt(25 + (int)(45 * progress), 1.1f + 0.3f * progress);
        }

        if (cutHold < target) return;

        CompleteCut();
    }

    private float CutProgress => Mathf.Clamp01(cutHold / Mathf.Max(cutHoldSeconds, 0.01f));

    // O braço saiu: grito, osso quebrando, explosão de sangue e tranco forte. Depois de alguns segundos de
    // choque (jogador travado), segue a narrativa e leva pros agiotas.
    private void CompleteCut()
    {
        UpdateSawSound(false);
        ShakeBar(0f);
        ScreenShake.SetSustained(this, 0f);
        ScreenShake.Add(1f);

        GameAudio.Play2D(Sfx.ArmCut, 1f, 0f);
        GameAudio.Play2D(Sfx.FleshThud, 0.9f, 0f);
        if (screamClip != null) GameAudio.Play2D(screamClip, 1f);
        else GameAudio.Play2D(Sfx.Scream, 1f, 0.03f);
        GameAudio.Play2D(Sfx.Tinnitus, 0.5f, 0f);
        if (cutFx == null) cutFx = ArmCutFx.Create(bloodSplatters);
        cutFx.PlayCut();
        cutFx = null; // ele se destrói sozinho

        SetCutProgress(0f);
        stage = Stage.Deliver;
        shownDelivered = -1;
        Inventory.Instance.AddItem(armItem); // já conta pro save: o load não pede pra cortar de novo
        StartCoroutine(AftermathRoutine());
    }

    private System.Collections.IEnumerator AftermathRoutine()
    {
        aftermath = true;
        GameDirector.Instance?.SetState(GameState.Cutscene);

        // Mais uns trancos e gemidos enquanto ele se recupera do choque.
        yield return Wait(0.9f, 1f);
        ScreenShake.Add(0.45f);
        yield return Wait(1.1f, 1f);
        ScreenShake.Add(0.3f);
        GameAudio.Play2D(Sfx.PainGrunt, 0.7f, 0.04f);
        yield return Wait(Mathf.Max(0f, aftermathSeconds - 2f), 1f);

        if (GameDirector.Instance != null && GameDirector.Instance.CurrentState == GameState.Cutscene)
            GameDirector.Instance.SetState(GameState.Exploring);

        var director = GameDirector.Instance;
        if (advanceNarrativeOnArmCut && director != null && (questChapter == null || director.CurrentChapter == questChapter))
            director.AdvanceEvent();
        onArmCut?.Invoke();

        // Daqui em diante o Update cuida da respiração (acalma pro nível de ferido, mas não some) e do WoundedFx.
        aftermath = false;
    }

    // Espera mantendo a respiração ofegante num nível.
    private System.Collections.IEnumerator Wait(float seconds, float panting)
    {
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            UpdatePanting(panting);
            yield return null;
        }
    }

    private void UpdatePanting(float level)
    {
        if (pantSource == null) return;
        pantLevel = Mathf.MoveTowards(pantLevel, level, Time.deltaTime * 1.5f);
        if (pantLevel <= 0.01f)
        {
            if (pantSource.isPlaying) pantSource.Stop();
            return;
        }
        pantSource.volume = pantLevel;
        pantSource.pitch = Mathf.Lerp(0.95f, 1.2f, pantLevel);
        if (!pantSource.isPlaying) pantSource.Play();
    }

    // A barra do corte treme junto, mais forte perto do fim.
    private void ShakeBar(float progress)
    {
        if (cutProgressBar == null) return;
        var rect = (RectTransform)cutProgressBar.transform;
        rect.anchoredPosition = barBase + Random.insideUnitCircle * (progress * 9f);
    }

    private void UpdateDeliver(int delivered)
    {
        if (delivered != shownDelivered)
        {
            shownDelivered = delivered;
            SetMission(string.Format(deliverText, delivered, deliveries != null ? deliveries.Length : 0));
        }

        if (!AllDelivered(delivered)) return;

        EnterDone();
        onAllDelivered?.Invoke();
    }

    // Vale pro fim de verdade e pro load de um save já terminado: em ambos o jogador ouve o
    // diálogo final, pra saber que essa parte acabou.
    private void EnterDone()
    {
        stage = Stage.Done;
        SetMission(doneText);
        finalDialoguePending = finalDialogue != null;
        finalDialogueTimer = finalDialogueDelay;
    }

    private void UpdateDone()
    {
        if (!finalDialoguePending || !IsExploring()) return;
        if (DialogueManager.Instance == null || DialogueManager.Instance.IsActive) return;

        finalDialogueTimer -= Time.deltaTime;
        if (finalDialogueTimer > 0f) return;

        finalDialoguePending = false;
        GameDirector.Instance?.SetState(GameState.Dialogue);
        DialogueManager.Instance.StartDialogue(finalDialogue, () =>
        {
            if (gameOverAfterFinalDialogue && shootPlayer)
                PlayerShotDeath.Play(PickShooter(), gunshotSound, () => BloodGameOver.Show(bloodSplatters));
            else if (gameOverAfterFinalDialogue)
                BloodGameOver.Show(bloodSplatters);
            else
                GameDirector.Instance?.SetState(GameState.Exploring);
            onFinalDialogueEnd?.Invoke();
        });
    }

    // Cada entrega fica dentro de um agiota; atira o que o jogador estiver olhando.
    private Transform PickShooter()
    {
        if (shooter != null) return shooter;
        if (deliveries == null || Camera.main == null) return null;

        Transform view = Camera.main.transform;
        Transform best = null;
        float bestDot = float.MinValue;
        foreach (var delivery in deliveries)
        {
            if (delivery == null || delivery.transform.parent == null) continue;
            Transform shark = delivery.transform.parent;
            float dot = Vector3.Dot(view.forward, (shark.position - view.position).normalized);
            if (dot > bestDot)
            {
                bestDot = dot;
                best = shark;
            }
        }
        return best;
    }

    // Serra tocando enquanto segura a tecla: fica mais alta e mais rápida conforme o corte avança.
    private void UpdateSawSound(bool cutting)
    {
        if (sawSource == null) return;
        if (!cutting)
        {
            if (sawSource.isPlaying) sawSource.Stop();
            return;
        }
        float progress = Mathf.Clamp01(cutHold / Mathf.Max(cutHoldSeconds, 0.01f));
        sawSource.volume = Mathf.Lerp(0.5f, 1f, progress);
        sawSource.pitch = Mathf.Lerp(0.9f, 1.25f, progress);
        if (!sawSource.isPlaying) sawSource.Play();
    }

    private void SetCutProgress(float hold)
    {
        if (Mathf.Approximately(hold, cutHold)) return;
        cutHold = hold;
        float progress = Mathf.Clamp01(cutHold / Mathf.Max(cutHoldSeconds, 0.01f));
        if (cutProgressBar != null)
        {
            cutProgressBar.gameObject.SetActive(progress > 0f);
            cutProgressBar.normalizedValue = progress;
        }
        onCutProgress?.Invoke(progress);
    }

    private int CountHeld()
    {
        int count = 0;
        var items = Inventory.Instance.Items;
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] == armItem) count++;
        }
        return count;
    }

    private int CountDelivered()
    {
        if (deliveries == null) return 0;
        int count = 0;
        foreach (var delivery in deliveries)
        {
            if (delivery != null && delivery.IsSolved) count++;
        }
        return count;
    }

    private bool AllDelivered(int delivered)
    {
        return deliveries != null && deliveries.Length > 0 && delivered >= deliveries.Length;
    }

    private bool IsExploring()
    {
        return GameDirector.Instance == null || GameDirector.Instance.CurrentState == GameState.Exploring;
    }

    private void SetMission(string text)
    {
        if (eventsFunc == null) eventsFunc = FindAnyObjectByType<EventsFunc>();
        if (eventsFunc != null) eventsFunc.ChangeMissionText(text);
    }
}
