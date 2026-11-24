using System;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

[Serializable]
public class SavedBoolState
{
    public string id;
    public bool value;

    public SavedBoolState(string id, bool value)
    {
        this.id = id;
        this.value = value;
    }
}

// Identifies an object by its scene and hierarchy, including sibling indexes.
// This does not require new references on existing prefabs or scenes.
public static class WorldSaveState
{
    public static string Id(Component component)
    {
        var transform = component.transform;
        string path = "";
        while (transform != null)
        {
            path = "/" + transform.GetSiblingIndex() + ":" + transform.name + path;
            transform = transform.parent;
        }

        var sameType = component.GetComponents(component.GetType());
        int componentIndex = Array.IndexOf(sameType, component);
        return component.gameObject.scene.path + path + "#" + component.GetType().FullName + ":" + componentIndex;
    }

    public static List<SavedBoolState> Capture<T>(Func<T, bool> getValue) where T : MonoBehaviour
    {
        var result = new List<SavedBoolState>();
        foreach (var component in UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!component.gameObject.scene.IsValid() || !component.gameObject.scene.isLoaded) continue;
            result.Add(new SavedBoolState(Id(component), getValue(component)));
        }
        return result;
    }

    public static void Restore<T>(List<SavedBoolState> states, Action<T, bool> setValue) where T : MonoBehaviour
    {
        if (states == null) return;
        var lookup = new Dictionary<string, bool>();
        foreach (var state in states)
            if (state != null && !string.IsNullOrEmpty(state.id)) lookup[state.id] = state.value;

        foreach (var component in UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!component.gameObject.scene.IsValid() || !component.gameObject.scene.isLoaded) continue;
            if (lookup.TryGetValue(Id(component), out bool value)) setValue(component, value);
        }
    }

    // Raízes marcadas com ExcludeFromSave (UI montada por código, como o menu de pause).
    private static List<Transform> ExcludedRoots()
    {
        var roots = new List<Transform>();
        foreach (var marker in UnityEngine.Object.FindObjectsByType<ExcludeFromSave>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            roots.Add(marker.transform);
        return roots;
    }

    private static bool IsExcluded(Transform transform, List<Transform> excluded)
    {
        foreach (var root in excluded)
            if (transform.IsChildOf(root)) return true;
        return false;
    }

    public static Dictionary<string, bool> CaptureObjectBaseline()
    {
        var baseline = new Dictionary<string, bool>();
        var excluded = ExcludedRoots();
        foreach (var transform in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!transform.gameObject.scene.IsValid() || !transform.gameObject.scene.isLoaded) continue;
            if (IsExcluded(transform, excluded)) continue;
            if (transform.GetComponent<CinemachineCamera>() != null) continue;
            baseline[Id(transform)] = transform.gameObject.activeSelf;
        }
        return baseline;
    }

    public static List<SavedBoolState> CaptureChangedObjects(Dictionary<string, bool> baseline)
    {
        var changed = new List<SavedBoolState>();
        if (baseline == null) return changed;
        var excluded = ExcludedRoots();
        foreach (var transform in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!transform.gameObject.scene.IsValid() || !transform.gameObject.scene.isLoaded) continue;
            if (IsExcluded(transform, excluded)) continue;
            if (transform.GetComponent<CinemachineCamera>() != null) continue;
            string id = Id(transform);
            if (baseline.TryGetValue(id, out bool initial) && initial != transform.gameObject.activeSelf)
                changed.Add(new SavedBoolState(id, transform.gameObject.activeSelf));
        }
        return changed;
    }

    public static void RestoreObjects(List<SavedBoolState> states, Dictionary<string, bool> baseline)
    {
        if (states == null || baseline == null) return;
        var lookup = new Dictionary<string, bool>();
        foreach (var state in states)
            if (state != null && !string.IsNullOrEmpty(state.id)) lookup[state.id] = state.value;

        // Saves antigos podem ter o menu de pause gravado como ligado; isso é ignorado aqui.
        var excluded = ExcludedRoots();
        foreach (var transform in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!transform.gameObject.scene.IsValid() || !transform.gameObject.scene.isLoaded) continue;
            if (IsExcluded(transform, excluded)) continue;
            string id = Id(transform);
            if (!baseline.TryGetValue(id, out bool active)) continue;
            if (lookup.TryGetValue(id, out bool changed)) active = changed;
            if (transform.gameObject.activeSelf != active) transform.gameObject.SetActive(active);
        }
    }

    // ── Colisores ligados/desligados ─────────────────────────────────────────
    // UnityEvents da cena ligam/desligam colisores pra controlar o que dá pra interagir (ex.: o trigger da
    // porta do quarto, o da carta). Sem isso o load voltava esses colisores pro estado da cena.
    // O CharacterController fica de fora: o esconderijo do cemitério desliga ele, e o save nunca deve
    // carregar o jogador sem colisão.

    private static IEnumerable<Collider> SavableColliders()
    {
        var excluded = ExcludedRoots();
        foreach (var collider in UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (collider is CharacterController) continue;
            if (!collider.gameObject.scene.IsValid() || !collider.gameObject.scene.isLoaded) continue;
            if (IsExcluded(collider.transform, excluded)) continue;
            yield return collider;
        }
    }

    public static Dictionary<string, bool> CaptureColliderBaseline()
    {
        var baseline = new Dictionary<string, bool>();
        foreach (var collider in SavableColliders())
            baseline[Id(collider)] = collider.enabled;
        return baseline;
    }

    public static List<SavedBoolState> CaptureChangedColliders(Dictionary<string, bool> baseline)
    {
        var changed = new List<SavedBoolState>();
        if (baseline == null) return changed;
        foreach (var collider in SavableColliders())
        {
            string id = Id(collider);
            if (baseline.TryGetValue(id, out bool initial) && initial != collider.enabled)
                changed.Add(new SavedBoolState(id, collider.enabled));
        }
        return changed;
    }

    public static void RestoreColliders(List<SavedBoolState> states, Dictionary<string, bool> baseline)
    {
        if (states == null || baseline == null) return;
        var lookup = new Dictionary<string, bool>();
        foreach (var state in states)
            if (state != null && !string.IsNullOrEmpty(state.id)) lookup[state.id] = state.value;

        foreach (var collider in SavableColliders())
        {
            string id = Id(collider);
            if (!baseline.TryGetValue(id, out bool enabled)) continue;
            if (lookup.TryGetValue(id, out bool changed)) enabled = changed;
            if (collider.enabled != enabled) collider.enabled = enabled;
        }
    }
}
