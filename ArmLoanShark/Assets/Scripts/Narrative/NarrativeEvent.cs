using System;
using UnityEngine;

public abstract class NarrativeEvent : ScriptableObject
{
    [Header("Base")]
    [Tooltip("Nome descritivo para identificar no Inspector")]
    public string EventLabel = "Novo Evento";

    [Tooltip("Se true, o evento avança automaticamente para o próximo ao terminar")]
    public bool AutoAdvance = false;

    public abstract void Execute(Action onComplete);

    protected void Finish(Action onComplete)
    {
        onComplete?.Invoke();
        if (AutoAdvance)
            GameDirector.Instance.AdvanceEvent();
    }
}
