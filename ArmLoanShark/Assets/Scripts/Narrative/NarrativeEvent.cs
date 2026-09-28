using System;
using UnityEngine;

public abstract class NarrativeEvent : ScriptableObject
{
    [Header("Base")]
    [Tooltip("Nome descritivo para identificar no Inspector")]
    public string EventLabel = "Novo Evento";

    [Tooltip("Se true, o evento avança automaticamente para o próximo ao terminar")]
    public bool AutoAdvance = false;

    [Header("Mission Text")]
    [Tooltip("Texto exibido no mission text quando este evento começa. Deixe vazio para não alterar. Use o EventLabel acima como referência.")]
    public string MissionText = "";

    public abstract void Execute(Action onComplete);

    public virtual void Cancel() { }

    protected void Finish(Action onComplete)
    {
        onComplete?.Invoke();
        if (AutoAdvance)
            GameDirector.Instance.AdvanceEvent();
    }

    /// <summary>
    /// Use quando o evento não conseguiu fazer o que deveria (alvo não encontrado, referência
    /// vazia, etc). Loga como erro e libera o GameDirector, mas NUNCA avança sozinho — mesmo
    /// com AutoAdvance ligado — pra uma falha silenciosa não empurrar o capítulo pro evento
    /// errado sem avisar ninguém.
    /// </summary>
    protected void Fail(Action onComplete, string reason)
    {
        Debug.LogError($"[{GetType().Name}] '{EventLabel}' falhou: {reason}");
        onComplete?.Invoke();
    }
}
