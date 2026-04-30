using System;
using UnityEngine;

/// <summary>
/// Base abstrata para todos os eventos narrativos.
/// Crie novos tipos de evento herdando desta classe.
///
/// Exemplo de novo evento:
///   [CreateAssetMenu(menuName = "Narrative/Events/MeuEvento")]
///   public class MeuEvento : NarrativeEvent { ... }
/// </summary>
public abstract class NarrativeEvent : ScriptableObject
{
    [Header("Base")]
    [Tooltip("Nome descritivo para identificar no Inspector")]
    public string EventLabel = "Novo Evento";

    [Tooltip("Se true, o evento avança automaticamente para o próximo ao terminar")]
    public bool AutoAdvance = false;

    /// <summary>
    /// Executa o evento. Chame onComplete quando o evento terminar.
    /// Se AutoAdvance = true, chame GameDirector.Instance.AdvanceEvent() no final.
    /// </summary>
    public abstract void Execute(Action onComplete);

    /// <summary>Utilitário: avança a narrativa e chama onComplete.</summary>
    protected void Finish(Action onComplete)
    {
        onComplete?.Invoke();
        if (AutoAdvance)
            GameDirector.Instance.AdvanceEvent();
    }
}
