# Fix pendente: interface do PC

Estado em 05/11/2026. Nada foi commitado.

## O que foi feito

A interface dos dois PCs da cena `Main` foi refeita no visual do jogo: área de trabalho, mail, banco, cadeado NEXO e deep web.
O visual é montado **por código**; a cena não foi editada.

| Arquivo | Mudança |
| --- | --- |
| `Assets/Scripts/PC/PcScreenTheme.cs` | **Novo.** Reestiliza a UI da cena, monta a moldura e o efeito CRT. Os textos ficam em campos serializados. |
| `Assets/Scripts/PC/PcAppPage.cs` | **Novo.** Navegação dentro do mail (cima/baixo, Enter lê, esquerda volta) e do banco (Enter/esquerda volta). |
| `PcBrowserUI.cs` | Adiciona o `PcScreenTheme` sozinho; expõe `Pages`, `CurrentPageId`, `StartPageId`, `Navigator` e o evento `PageChanged`; esconde páginas que sobram ativas. |
| `PcButtonNavigator.cs` | Aceita WASD e cima/baixo; evento `HighlightChanged`; `Select(Button)` e `ConfirmCurrent()` para o mouse; ignora teclas com o jogo pausado. |
| `PcController.cs` | Tela acesa quando o PC está ligado (mesmo em pé); textos em inglês. |
| `NexoLockUI.cs` | WASD; Backspace ou `<` na 1ª palavra volta; `SubmitConnect()` para o mouse; textos em inglês. |
| `WordSelector.cs` | Getters e `SetColors`. |
| `ChairInteractable.cs` | "Sit down". |
| `SelectButtonMang.cs` | Correção: dava exceção porque a `Main` não tem EventSystem. |

## O bug que falta resolver

**Sintoma:** na área de trabalho do PC, todos os ícones (MAIL, NEXO, BANK) abrem o mail.

**Já descartado:**
- Ligação dos botões na cena: está certa. Botão `1` chama `NavigateTo("1")` (mail), `2` chama `"NEXO"` e `3` chama `"3"` (banco), nos dois PCs.
- Nenhum outro script ou UnityEvent chama `NavigateTo`.
- A última sessão de Play no `Editor.log` não teve exceções.

**Suspeitas, da mais para a menos provável:**
1. **Seleção não anda.** O `PcButtonNavigator` não muda o índice, então o Enter sempre confirma o índice 0 (MAIL). Pode ser que o `Update` dele não rode (por exemplo, o `_pc` dele não está em `InSession` porque o jogador sentou no *outro* PC; há dois PCs na cena), ou que as teclas não cheguem até ele.
2. **Mouse mirando errado.** `PcScreenTheme.PointerOver` converte a posição do mouse para a RenderTexture PSX (900x480) da `Camera.main`. Se a conversão errar, mexer o mouse pode selecionar sempre o MAIL.
3. **Dois PCs sobrepostos.** O jogador pode estar vendo o Canvas de um PC e controlando o outro.

## Como diagnosticar (logs já estão no código)

Há logs temporários com o prefixo **`[PC]`** em `PcButtonNavigator.cs` (SetButtons, Move, Confirm, Select) e `PcBrowserUI.cs` (NavigateTo, SwapPage).

1. Dê Play, sente no PC, aperte **seta direita uma vez** e depois **Enter**. Em seguida, clique no ícone BANK. Pare o Play.
2. No Console, filtre por `[PC]`, ou leia `%LOCALAPPDATA%\Unity\Editor\Editor.log`.
3. Como ler:
   - **Não aparece `Move(1)`:** o navegador não recebe a tecla. Veja qual objeto loga `SetButtons` e se é o mesmo PC em que você sentou (suspeitas 1 e 3).
   - **Aparece `Move(1) -> index 1 (2)` e logo depois `Select (mouse) -> index 0 (1)`:** é o mouse (suspeita 2). Desligue o mouse em `PcScreenTheme.UpdatePointer` ou corrija a câmera em `PointerOver`.
   - **`Confirm index 1 (2)` seguido de `NavigateTo('1')`:** o botão chama a página errada em runtime. Compare com a cena.
   - **`NavigateTo('NEXO') transitioning=True`:** a transição travou e o clique foi ignorado. Veja quem dá `DOKill` no CanvasGroup do Canvas: `PcController.RefreshScreen` e `PcBrowserUI.NavigateTo` usam o mesmo CanvasGroup.

**Depois de resolver:** apague as linhas `Debug.Log($"[PC] ...` desses dois arquivos.

## Contexto importante

- O jogo renderiza numa RenderTexture de **900x480** com filtro PSX. Texto menor que ~44 no Canvas do PC (1920x1080) fica ilegível.
- As fontes TMP do jogo têm atlas estático: **só ASCII**, sem acento.
- A `Main` **não tem EventSystem**: o clique do mouse no PC é tratado manualmente em `PcScreenTheme.PointerOver`.
- O editor está com **Domain Reload desativado** no Play: valores `static` sobrevivem entre sessões.
- Objetos novos de UI entram sempre como **últimos filhos**, para não mudar os IDs que o save usa (`WorldSaveState`).

## Ainda não verificado

- Se os textos cabem no monitor e ficam legíveis (as posições foram calculadas sem ver o jogo).
- O fluxo completo: ligar, sentar, mail, NEXO (Arm / Steal / Scythe), deep web, levantar.

## Para retomar com o Claude

> Leia o fix.md e o CLAUDE.md. Rodei o teste do PC; leia o Editor.log procurando `[PC]` e corrija o bug dos ícones que sempre abrem o mail.
