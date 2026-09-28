using System;
using PixeLadder.EasyTransition;
using PixeLadder.EasyTransition.Effects;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem.Interactions;

[CreateAssetMenu(fileName = "Event_ChangeScene", menuName = "Narrative/Events/Change Scene")]
public class ChangeSceneEvent : NarrativeEvent
{
    [Tooltip("ID do ponto de destino na cena. Use este valor em vez de referências diretas de Transform.")]
    public string destinationId;

    [Tooltip("Tag do objeto de destino. Usada apenas se destinationId estiver vazio.")]
    public string sceneTag;

    public PixelateEffect fadeEffect;
    public float newDuration;
    public UnityEvent OnSceneChanged;

    public override void Execute(Action onComplete)
    {
        Transform targetTransform = null;

        targetTransform = SceneTransitionTarget.FindById(destinationId);
        Debug.Log($"id '{destinationId}' -> {(targetTransform != null ? targetTransform.name : "NÃO ENCONTRADO")}");
        if (targetTransform == null && !string.IsNullOrWhiteSpace(sceneTag))
        {
            var obj = GameObject.FindWithTag(sceneTag);
            if (obj == null)
            {
                Debug.LogWarning($"[ChangeSceneEvent] Objeto com tag '{sceneTag}' não encontrado.");
            }
            else
            {
                targetTransform = obj.transform;
            }
        }

        if (targetTransform == null)
        {
            Fail(onComplete, $"nenhum destino encontrado (destinationId '{destinationId}', sceneTag '{sceneTag}').");
            return;
        }

        if (SceneTransitioner.Instance == null)
        {
            Fail(onComplete, "SceneTransitioner não está disponível.");
            return;
        }

        if (fadeEffect != null)
        {
            fadeEffect.duration = newDuration;
            SceneTransitioner.Instance.LoadScene(targetTransform, fadeEffect, () =>
            {
                OnSceneChanged?.Invoke();
                Finish(onComplete);
            });
        }
        else
        {
            SceneTransitioner.Instance.TeleportPlayer(targetTransform);
            OnSceneChanged?.Invoke();
            Finish(onComplete);
        }
    }
}
