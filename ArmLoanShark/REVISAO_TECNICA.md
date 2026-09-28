# Revisão técnica — 22/09/2026

Auditoria dos sistemas centrais do projeto Unity 6000.2.7f2, com compilação, testes em Play Mode e build Windows. As alterações preservam os contratos serializados usados nas cenas e prefabs. A lista de cenas do build foi corrigida para `Menu` e `Main`.

## Correções

| Sistema | Problema encontrado | Correção |
| --- | --- | --- |
| Interação | Parede atrás de um item bloqueava a interação | O collider mais próximo determina a visibilidade; componentes em objetos pais também são encontrados |
| Interação | Alvo destruído podia receber chamadas; primeiro prompt ignorava bloqueio | Verificação da validade do objeto Unity e atualização correta do texto |
| Movimento | Diagonal mais rápida e marcha à ré calculada com estado do frame anterior | Limite da magnitude do input e atualização da direção antes da velocidade |
| Movimento | Estado de corrida/passos persistia durante bloqueio | Limpeza dos estados de movimento e proteção das referências opcionais de câmera |
| Input | Leitura e consumo do input sem ordem definida | Leitura do input antes dos controladores |
| Pausa | Retomar sempre voltava a explorar, inclusive no PC/cutscene | Restauração do estado e cursor anteriores; saída do PC por espaço bloqueada durante pausa |
| Pausa | Ausência do jogador impedia alterar o tempo | Escala de tempo aplicada antes de buscar o jogador |
| Diálogo | Avanço agendado de uma fala podia pular outra | Cancelamento do temporizador ao trocar/encerrar diálogo e bloqueio de avanço durante transição de texto |
| Diálogo | Corrotinas, áudio e tweens antigos podiam continuar | Limpeza ao substituir/encerrar diálogo e destruir o componente |
| Save | Escrita direta podia truncar o arquivo existente | Escrita temporária e substituição com cópia anterior em `.bak` |
| Save | Erro ao carregar apagava o arquivo e podia impedir o início da narrativa | Preservação do arquivo, validação básica e recuperação da inicialização |
| Save | Autosave era desativado pelo caminho que pula o carregamento | Inicialização do autosave em ambos os caminhos |
| Save | Feedbacks simultâneos disputavam o mesmo texto | Cancelamento do feedback anterior e animação independente da pausa |
| Transições | Teleporte sem efeito não atualizava a área ativa nem o destino salvo | Atualização desses dados também no teleporte direto e no carregamento |
| Transições | Evento de destino por tag disparava duas vezes; flag estática sobrava após teleporte | Uma notificação ao concluir; remoção da flag de carregamento em transição que não carrega cena Unity |
| Reinício | `DontDestroyOnLoad` era chamado em um objeto filho, logo o `GameManager` não persistia e sua referência ao jogador ficava obsoleta | Ciclo de vida por cena, limpeza do singleton e reassociação ao jogador recém-carregado |
| Estado do mundo | Save guardava posição e narrativa, mas perdia itens, portas, puzzles e progresso do PC | Save versão 5 com restauração de inventário, objetos coletados, puzzles, portas, diálogos de uso único, PC e ativação dos objetos da cena |
| Cutscene | Callback de vídeo podia sobreviver à troca de cena e avançar a narrativa antiga | Cancelamento do evento e remoção da inscrição no callback ao interromper/trocar capítulo |
| Cena principal | Som de passos do cemitério não está atribuído e causava exceção na inicialização | Reprodução protegida quando a referência é nula; o efeito permanece silencioso até receber um áudio |
| Interface | Tweens continuavam após recarregar a cena e acessavam objetos destruídos | Encerramento dos tweens no desligamento dos componentes |

Se um save falhar ao carregar, novas gravações ficam bloqueadas nessa sessão para preservar o arquivo. Um carregamento bem-sucedido ou a exclusão explícita do save libera as gravações. O `.bak` é mantido para recuperação manual; não há recuperação automática dele.

## Verificação realizada

- Compilação de `Assembly-CSharp` com o Roslyn da Unity: zero erros; apenas dois avisos CS0414 em campos preexistentes (`NPCCameraFocus.normalFOV` e `NexoLockUI._successPageId`).
- Teste Edit Mode de integração de save, arquivo corrompido, cenas do build e referências de `Main`: passou. Registro em [`Validation/2026-09-22/unity-validation-2.log`](Validation/2026-09-22/unity-validation-2.log).
- Testes Play Mode numa cópia isolada do projeto: **2/2 passaram**. Cobrem save/carregamento de inventário e mundo, arquivo corrompido intacto, save legado, abertura/reinício de `Main`, reassociação do jogador e novo save após reiniciar. [Resultado XML](Validation/2026-09-22/playmode-results-legacy.xml) e [log](Validation/2026-09-22/unity-playmode-legacy.log).
- Teste de regressão reproduzível incluído no projeto em `Assets/Tests/PlayMode/SavePlayModeTests.cs`: **1/1 passou** na mesma cópia. [Resultado XML](Validation/2026-09-22/playmode-results-regression.xml).
- Build Windows das cenas `Menu` e `Main`: passou. Executável em `Builds/Validation-2026-09-22/ArmLoanShark.exe`; [log do build](Validation/2026-09-22/unity-build-final.log). O build de validação usa identidade de save separada (`ArmLoanSharkValidation`), para não sobrescrever o save habitual.
- Inicialização do executável por 10 segundos: processo responsivo, sem `Exception` ou `ERROR` no [log do player](Validation/2026-09-22/player-smoke-final.log). `git diff --check` também passou.

## Verificação manual ainda necessária

1. Interagir com objeto antes de uma parede e depois atrás dela: apenas o primeiro deve funcionar. Conferir collider filho, alvo bloqueado e destruição do alvo em foco.
2. Comparar deslocamento reto e diagonal no mesmo intervalo. Correr, recuar e iniciar diálogo durante corrida: velocidade de ré correta desde o início e nenhum novo passo enquanto bloqueado.
3. Pausar explorando, em cutscene e durante sessão no PC. Retomar deve conservar o bloqueio de movimento e cursor daquele contexto. Espaço durante pausa não deve sair do PC.
4. Avançar manualmente uma fala com autoavanço antes do prazo; aguardar o prazo antigo na fala seguinte. Nenhuma fala deve ser pulada. Repetir com cliques rápidos e troca de diálogo.
5. Percorrer a sequência narrativa completa e conferir o Console em cada capítulo, inclusive transições com e sem efeito.
6. No jogo real, depois de abrir uma porta e desbloquear o cemitério no PC, salvar, fechar e abrir: conferir a porta, a área ativa e o acesso ao DeepWeb. Recarregar com `I` após mudar o estado de uma porta.
7. Medir FPS e uso de memória em trechos com iluminação, efeitos, diálogos e inimigo ativo.

## Limitações e próximos pontos da auditoria

- O save agora persiste inventário por `ItemId`, objetos coletados, puzzles, portas, diálogos de uso único, energia e descoberta do cemitério no PC e alterações de ativação dos objetos presentes na cena quando ela inicia. Saves antigos continuam carregando posição e narrativa; estados que não existiam no arquivo antigo não podem ser reconstruídos retroativamente.
- Os IDs de objetos da cena são derivados do caminho e da posição dos objetos na hierarquia. Reorganizar a hierarquia ou renomear objetos após distribuir um save pode impedir que esses estados sejam encontrados; uma versão futura pode migrar para IDs estáveis definidos nos prefabs e cenas.
- Objetos instanciados apenas durante a partida não estão no inventário inicial de objetos persistentes. Estados internos de outros componentes, como animações, áudio e patrulha do inimigo, continuam fora do save.
- A cena `Main` atual contém portas e PC, mas não contém instâncias de `CollectableInteractable` ou `PuzzleInteractable`. O teste Play Mode exercita ambos em uma cena sintética; falta validar sua integração quando forem colocados no conteúdo real.
- `GameDirector.StartCurrentChapter` carrega cenas Unity por nome, mas não apresenta continuação explícita do evento após a carga. Os capítulos inspecionados têm `SceneName` vazio; esse caminho precisa de um teste próprio antes de ser usado.
- O campo `stepSound` do caçador na cena `Main` continua sem áudio atribuído. O jogo não lança exceção, mas esses passos ficam mudos até o asset ser configurado no Inspector.
- Desempenho gráfico, iluminação, áudio e custo das cenas precisam de profiling durante uma partida; os testes e a inicialização do build não medem esses aspectos.
