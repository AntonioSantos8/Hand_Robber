using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

[CreateAssetMenu(fileName = "Dialogue_", menuName = "Narrative/Dialogue")]
public class DialogueSO : ScriptableObject
{
    [Header("Configuração")]
    [Tooltip("Se true, o jogador precisa pressionar para avançar cada linha")]
    public bool RequireInputToAdvance = true;

    [Tooltip("Velocidade de digitação (chars/seg). 0 = usa o padrão do DialogueManager")]
    public float TypingSpeedOverride = 0f;

    [Header("Linhas")]
    public List<DialogueLine> Lines = new();

    /// <summary>Toca este diálogo direto de um UnityEvent (trava o jogador enquanto ele dura).</summary>
    public void Play() => PlayAfter(0f);

    /// <summary>Igual ao Play, mas espera alguns segundos antes (ex.: depois de um susto).</summary>
    public void PlayAfter(float seconds)
    {
        if (seconds <= 0f) StartAsDialogue();
        else DOVirtual.DelayedCall(seconds, StartAsDialogue, false);
    }

    private void StartAsDialogue()
    {
        var manager = DialogueManager.Instance;
        if (manager == null || manager.IsActive) return;

        var director = GameDirector.Instance;
        director?.SetState(GameState.Dialogue);
        manager.StartDialogue(this, () =>
        {
            if (director != null && director.CurrentState == GameState.Dialogue)
                director.SetState(GameState.Exploring);
        });
    }
}

[System.Serializable]
public class DialogueLine
{
    [Tooltip("Deixe vazio para narração sem speaker")]
    public string SpeakerName;

    [TextArea(2, 5)]
    public string Text;

    public AudioClip VoiceClip;

    [Tooltip("Pausa automática após esta linha (segundos). 0 = espera input")]
    public float AutoAdvanceDelay = 0f;

    [Tooltip("Evento chamado ao exibir esta linha (som ambiente, shake, etc.)")]
    public UnityEngine.Events.UnityEvent OnLineStart;
}
