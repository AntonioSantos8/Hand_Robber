using System;
using UnityEngine;

[DisallowMultipleComponent]
public class SceneTransitionTarget : MonoBehaviour
{
    [Tooltip("ID único do ponto de destino para eventos de transição.")]
    public string TargetId;

    [Tooltip("Root da 'cena' que deve ser ativada ao chegar neste ponto. Deixe vazio para não trocar.")]
    public GameObject SceneRoot;

    private void Reset()
    {
        if (string.IsNullOrWhiteSpace(TargetId))
            TargetId = gameObject.name;
    }

    public static Transform FindById(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return null;

        foreach (var target in FindObjectsByType<SceneTransitionTarget>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (string.Equals(target.TargetId, id, StringComparison.OrdinalIgnoreCase))
                return target.transform;
        }

        return null;
    }
}
