using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dados de um diálogo completo.
/// Crie via: Assets > Create > Narrative > Dialogue
/// </summary>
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
