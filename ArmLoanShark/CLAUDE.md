# Hand Robber / "A Debt to Pay" (ArmLoanShark)

Jogo de terror em primeira pessoa (estilo PSX / Fears to Fathom), baseado numa carta do Black Stories.
O jogador deve dinheiro a agiotas e precisa entregar 3 braços: acha 2 no cemitério e corta o próprio.

- Unity **6000.2.7f2**, URP 17.2, Cinemachine 3, Timeline, AI Navigation, DOTween (Plugins/Demigiant).
- Input: o código usa o **Input Manager antigo** (`Input.GetKey`/`GetAxis`), mesmo com o pacote Input System instalado.
- Cenas do build: `Assets/Scenes/GameScenes/Menu.unity` → `Main.unity`. `TestScenes/` são de teste.
- Código do jogo: `Assets/Scripts/` (sem asmdef, vai para Assembly-CSharp). O resto de `Assets/` é asset de terceiros,
  **exceto** `Easy Transition/Scripts/Core/SceneTransitioner.cs`, que foi customizado (`LastTargetId`, `ActiveSceneRoot`, `TeleportPlayer`).
- Comentários e textos de log em português; textos do jogo (missões, menus) em inglês.
- `REVISAO_TECNICA.md` registra a auditoria de 22/09/2026 e as verificações manuais pendentes.

## Arquitetura

### Cena única com "áreas"
`Main.unity` contém todas as locações como objetos raiz (`Room`, `Corridor`, `Reuniao`, `Cemiterio`).
"Trocar de cena" = `SceneTransitioner` teleporta o jogador para um `SceneTransitionTarget` (achado por `TargetId`)
e ativa o `SceneRoot` dele. `SceneChapter.SceneName` (carregar cena Unity de verdade) existe, mas não é usado nem testado.

### Narrativa (`Scripts/Narrative`, assets em `Scripts/Narrative/Chapters/1..5`)
- `GameDirector` (singleton): lista de `SceneChapter` → cada um tem uma lista de `NarrativeEvent` (ScriptableObjects) executados em ordem.
  Guarda `ChapterIndex`/`EventIndex` e o `GameState` (Exploring, Dialogue, Cutscene, Inventory, Paused, GameOver), que trava/destrava movimento, câmera, cursor e `timeScale`.
- O evento só avança com `GameDirector.AdvanceEvent()`: por `AutoAdvance` no evento, ou por gatilhos na cena
  (`AdvanceEventTrigger`, `SimpleInteraction`, `CollectableInteractable`/`PuzzleInteractable`, `ArmQuest`...).
- Tipos de evento: `DialogueEvent`, `PlayCutsceneEvent` (acha `CutsceneTarget` por id), `ChangeSceneEvent` (acha `SceneTransitionTarget` por id),
  `GenericNarrativeEvent` (UnityEvent; a cena reage via `GenericNarrativeEventListener`), `ChangeStateEvent`, `UnlockObjectEvent`, `AddItemEvent`.
  `StandaloneEvent` + `StandaloneEventTrigger`/`Listener` são eventos fora da sequência.
- ScriptableObjects não referenciam objetos da cena: a ligação é por **ID string** ou por listeners. Use `Fail()` (não avança) quando algo não for encontrado.
- Capítulos: 1 Acordando, 2 A Porta Estranha, 3 Long Corridor, 4 The Conversation, 5 Find Cemetery.
- `EventsFunc.ChangeMissionText` atualiza o texto de missão (capítulo, evento e `ArmQuest` usam).

### Interação
`InteractionSystem` faz raycast da câmera na layer Interactable (e obstruções) e chama `IInteractable`
(`Interact`, `CanInteract`, `InteractionLabel`, `OnFocus/OnLoseFocus`). Só funciona em `GameState.Exploring`.
Implementações: `Door`, `CollectableInteractable`, `PuzzleInteractable` (exige `ItemId`), `DialogueTriggerInteractable`,
`SimpleInteraction`, `PcController`, `ChairInteractable`, `HidingSpot`.

### Jogador (`Scripts/Player/Move`)
`PlayerInput` (lê input, ordem -100) → `PlayerController` → `PlayerMotor` (CharacterController, corrida, head bob, FOV, passos) e `PlayerLook`.
Chão (`PlayerMotor.CheckGround`): layer `Floor`, **tag `Ground`** (terrenos) ou o `Move` pra baixo encostando em algo. Não use `CharacterController.isGrounded`:
o último `Move` é só horizontal e ele fica piscando no terreno (os passos disparavam e o monstro ouvia "pousos"). Chão novo de terreno: ponha a tag `Ground`.
Travar: `PlayerMotor.LockMove/UnlockMove`, `PlayerLook.LockLook/UnlockLook`; prefira `GameDirector.SetState`.

### Diálogo
`DialogueSO` (linhas, voz, auto-advance, UnityEvent por linha) tocado por `DialogueManager.StartDialogue(so, onComplete)`.
`DialogueSO.Play()/PlayAfter()` pode ser chamado direto de UnityEvents.
UnityEvents dentro de um `DialogueSO` só conseguem apontar pra **prefabs**, não pra objetos da cena: o `BlinkText` repassa pro da cena
e para sozinho na troca de fala (`BlinkText.StopActive`). `NPCCameraFocus` faz o zoom no NPC.

### Inventário
`Inventory` (singleton) guarda `ItemSO`s; o save persiste por `ItemId` e restaura buscando com `Resources.FindObjectsOfTypeAll`. `ItemId` deve ser único.

### Save (`Scripts/SaveSystem`)
- `SavePositionManager` (no mesmo objeto do `GameDirector`, ordem 1000): JSON em `persistentDataPath`, 4 slots (`SaveSlots`, slot 1 = `savegame.json`), miniatura .jpg,
  escrita atômica (.tmp → replace com .bak), autosave a cada 60 s (não em diálogo/cutscene/pausa), salva ao sair. Atalhos U salvar, I carregar, O apagar: **só com `_devMode` ligado** (e nunca no `GameOver`).
- `GameSaveData.version = 6`. **Ao adicionar estado novo: incremente a versão, aceite saves antigos (campo nulo) e valide só a partir da versão nova.**
- `WorldSaveState` identifica componentes pelo caminho na hierarquia (+ índice de irmão). **Renomear/reordenar objetos quebra saves existentes.**
  Também salva quais GameObjects mudaram `activeSelf` desde o início da cena (ignora `ExcludeFromSave` e câmeras Cinemachine)
  e, desde a v6, quais **Colliders** mudaram `enabled` (fora `CharacterController`): é assim que UnityEvents ligam o que dá pra interagir.
  Saves v5 não têm isso: estado que depende de colisor/componente precisa ser religado no load (ex.: `PcBrowserUI._cemeteryFoundState`).
- Objeto transitório preso no jogador/câmera (ex.: a carta `CinemachineCamera/Bilhete`) leva `ExcludeFromSave`, senão o load o mostra em qualquer cena.
- Objetos com estado salvo expõem `IsX` + `RestoreX(bool)` (Door, Collectable, Puzzle, DialogueTrigger, PcBrowserUI, PcController).
- Com save presente, o `GameDirector` não inicia sozinho; o load chama `LoadSavedState` (respeita `RestartFromBeginningOnLoad`).
- Cutscenes já passadas não tocam no load. O que elas mudam no mundo **não** é salvo: marque os Animators em
  `CutsceneTarget.keepEndPoseOnLoad` pra eles voltarem na pose do fim da Timeline (o portão do cemitério usa isso).

### Cemitério (`Scripts/Cemetary`)
- `CemetaryHunt`: monstro com NavMesh. Percepção: **visão** em cone (`viewAngle` 110°, `viewDistance` 24 m, linha de visada com `sightBlockers`,
  tempo pra notar entre `noticeTimeNear`/`noticeTimeFar`) e **audição** 360° pelo barulho do jogador (parado 0, andando `walkNoiseRadius`,
  correndo `runNoiseRadius`, aterrissagem `landNoiseRadius`; abafado atrás de muros/lápides). Suspeita 0..1 → estados Patrol → Investigate
  (vai ao barulho e olha em volta) → Chase → Search (último lugar visto) → Patrol; jumpscare por Timeline → morte. Gizmos com o monstro selecionado. `CemetaryManager` + `HidingSpot`: esconder em covas.
- **Morte** (jumpscare ou cova): no começo do susto/enterro, `CemetaryHunt.BeginDeath` → `ArmQuest.LoseCarriedArms` (tira os braços do inventário, devolve pro mapa
  e sorteia de novo com `ArmSpawner.Scatter`; depois de cortar o próprio braço não perde nada) e `SavePositionManager.SaveAtDeath`
  (salva na hora, já no portão). Até renascer, `IsPlayerDying` bloqueia os outros saves, então fechar o jogo não devolve os braços.
  Depois, `KillPlayer` → `BloodGameOver.ShowDeath` ("YOU DIED", estado `GameOver`). Só depois do clique, com a tela coberta, o jogador renasce no portão e o monstro num ponto sorteado (`PickRespawnPosition`).
  O NavMesh cobre também a floresta de fora dos muros: o sorteio parte de patrulhas/braços/covas e descarta o que cruza muro ou não alcança a patrulha.
- Os 9 terrenos do cemitério na `Main` têm a tag `Ground`. A cena `Menu` tem uma **cópia** do cemitério: com as duas abertas, filtre por `gameObject.scene`.
  As duas usam os **mesmos TerrainData**: esculpir ou pintar o terreno na `Main` também muda o fundo do menu.
- Mexeu nos muros ou nos `SpawnPoints` dos braços? Confira se nenhum ponto ficou dentro de um muro (o braço fica impossível de pegar).
- Escondido tempo demais (`CemetaryManager`): aos `strangeAfter` (15 s) começam sussurros, terra caindo e mãos (`GraveDreadFx`);
  aos `deathAfter` (30 s) morre enterrado vivo (`CemetaryHunt.KillPlayer`). Fora da cova o tempo baixa 2× mais rápido.
  `ScreenShake.SetSustained(dono, valor)` aceita vários donos (cova e corte do braço).
- 18 covas (todas dentro dos muros) em `Cemiterio/Covas` (`Cova` original + `Cova (1..17)`; as 9..17 são cópias da `Cova (1)` com o mesmo buraco): buraco esculpido no heightmap do terreno (~2 m, camada Heather pintada),
  cruz `Lapide` e `HidingPoint`/`ExitPoint`. Mexeu no terreno? **Rebake do NavMeshSurface** (`Terrain`, `NavMesh-Terrain.asset`), senão o monstro anda por cima dos buracos.
- Muros e portões (`MuroCemiterio`, `MuroCUrto`, `Gate`): cada peça tem **MeshCollider** e **NavMeshObstacle** (caixa, carve).
  Peça nova de muro precisa dos dois também. Além deles há 6 colisores invisíveis grandes em `Cemiterio/Collider`.
- Braços: deitados, ~1,25 m, com `ArmLight` (luz fraca) de filho; o `ArmSpawner` sorteia entre 12 `SpawnPoints` e mantém a altura do braço em relação ao chão.
- `ArmQuest`: máquina de estados (Searching → WaitingReveal → Reveal → CutArm (segurar E) → Deliver → Done), derivada do inventário e das entregas,
  por isso sobrevive ao save. No fim: diálogo final → `PlayerShotDeath` → `BloodGameOver`. `ArmSpawner` sorteia a posição dos braços.
  - Revelação: 60 s depois do 2º braço (`revealDelay`). Visual no `ArmRevealOverlay` (no `RevealOverlay`, ligado pela Timeline `ArmReveal`, que precisa durar `ArmRevealOverlay.Duration` = 12 s).
  - Corte (5,5 s segurando E): `ArmCutFx` (sangue na tela, UI por código), `ScreenShake`, gemidos/respiração/grito (`Sfx.PainGrunt/Panting/Scream`;
    `screamClip` aceita um grito gravado). Depois do corte há `aftermathSeconds` de choque em `Cutscene` antes de avançar a narrativa e ir pros agiotas.
  - Ferido (`WoundedFx`, ligado pelo `ArmQuest` nos estágios Deliver/Done até o game over): vinheta pulsando com batimento, sangue na tela,
    vista escurecendo, tremor contínuo + espasmos, gemidos (só em `Exploring`), respiração ofegante baixa e gotas de sangue no chão.
    Junto, `PlayerMotor.SetWounded(true)`: ~42% da velocidade de andar, mancando (velocidade e câmera oscilam por passada), sem correr nem pular.
- Editor: `Tools > Hand Robber > Setup Arm Quest / Setup Arm Spawns`.

### PC (`Scripts/PC`)
`PcController` (ligar/desligar, sessão com câmera Cinemachine) → `PcBrowserUI` (páginas por `PageId`, `IPcPageBehaviour`) → `NexoLockUI` (puzzle de palavras com `WordSelector`).
Achar o cemitério no PC (`IsCemeteryFound`) é salvo; `_onCemeteryFound` roda só na hora (avança a narrativa) e `_cemeteryFoundState` também no load (liga o trigger da porta do quarto). Há **dois PCs** na `Main`, cada um com seu Canvas (world space, 1920x1080).
O visual fica no `PcScreenTheme` (adicionado sozinho pelo `PcBrowserUI.Awake`): reposiciona e reestiliza a UI da cena por código
(a cena tem escalas tortas), monta moldura + efeito CRT e define os textos (mail, banco, deep web) em campos serializados.
Objetos novos entram sempre como **últimos filhos**, para não mudar os IDs do save.
A `Main` **tem** um EventSystem (`[UI]/EventSystem`, usado pelos menus de pause etc.), mas o PC não usa ele: o `PcScreenTheme` desliga o
`GraphicRaycaster` do Canvas do PC (o mouse é tratado à mão, convertendo para a RenderTexture PSX) e o `PcButtonNavigator`/`PcBrowserUI`
soltam qualquer seleção do EventSystem dentro do PC (o `SelectButtonMang` nos botões `1` seleciona o MAIL, e o Enter virava Submit nele).
As fontes TMP do jogo têm atlas estático (só ASCII), então os textos da UI não podem ter acento nem símbolos fora do ASCII.

### UI
UI montada **por código** (sem prefab): `MainMenu` (se instala sozinho na cena Menu), `SaveSlotMenu`, `OptionsMenu`, `CreditsMenu`, `PauseMenuUI`, `BloodGameOver`, `DevPlayUI`.
Estilo comum em `MenuStyle`/`MenuButtonFx`/`MenuFonts`. Opções no `PlayerPrefs` via `GameOptions`.

### Áudio
O projeto quase não tem arquivos de áudio: os sons são **sintetizados por código**.
- `SoundLibrary` (enum `Sfx` + `Ambience`): gera e guarda os efeitos (UI, portas, itens, carne, serra, susto, coração, PC, corvo/coruja...) e os loops de ambiente.
  `ProceduralSounds` continua com passos/respiração/zumbido. Pré-gerados um por frame logo depois de abrir o jogo (`SoundLibrary.Warmup`).
- `GameAudio.Play2D / PlayAt / PlayUI` toca sem AudioSource na cena (pool no `GameAudioHost`, sobrevive à troca de cena; `PlayUI` toca com o jogo pausado).
- `AmbienceController` (se instala sozinho): loop por área (detectada pelo `ActiveSceneRoot`/alvo de transição mais perto) + sons soltos aleatórios; abaixa no pause, some no `GameOver` e **volta sozinho** ao renascer
  (o loop para em volume 0; o `Fade` religa). Nas telas de morte/game over toca o `Sfx.Drone` em loop (`BloodGameOver.StartDrone`).
- `DirectorAudioCue`: sons em tempos de uma Timeline (portão do cemitério, porta do corredor, jumpscare, acordar) — as Timelines não têm Audio Track.
- Volume geral = `AudioListener.volume` (opção do menu). `SFXManager.PlaySFX(AudioSource)` continua para UnityEvents.

## Dev
- `GameDirector._devMode` liga o `DevPlayUI` (F1) para pular capítulos (usa `SceneChapter.DevSpawnTargetId`).
- Testes: `Assets/Tests/PlayMode/SavePlayModeTests.cs` (Test Runner, Play Mode).
- **Testar em Play Mode sobrescreve o save** (`OnApplicationQuit` salva): faça backup de `%USERPROFILE%/AppData/LocalLow/DefaultCompany/ArmLoanShark` antes.
  Com o Editor sem foco o Play trava no frame 1-2 (`Run In Background` está desligado); dá pra ligar só em runtime com `Application.runInBackground = true`.
- **`git pull` com o Unity aberto (ou abrindo):** scripts novos podem ficar fora da compilação, e o Editor segue com a versão antiga
  sem avisar direito (só um `CS0246` no Console). Confira `Library/ScriptAssemblies/Assembly-CSharp.dll` ou o Console;
  para destravar, mova o script para outra pasta pelo Unity e volte (mantém o GUID).
- Padrões: singletons `Instance` com limpeza no `OnDestroy`; DOTween com `DOKill` no `OnDisable`; checar objeto Unity destruído antes de chamar callbacks.
- Arquivos soltos/legados: `Scripts/DesactiveScenes.cs`, `Scripts/SelectButtonMang.cs`, `Core/SoundManager.cs`, `Narrative/EventsFuncSO.cs`.
