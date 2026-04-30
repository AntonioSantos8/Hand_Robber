#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Corrige ScriptableObjects cujo script foi perdido após refatoração de arquivos.
/// Menu: Tools > Fix Broken Narrative Events
/// </summary>
public class FixBrokenNarrativeEvents : EditorWindow
{
    private static readonly Dictionary<string, string> ClassToScript = new()
    {
        { "DialogueEvent",        "DialogueEvent" },
        { "UnlockObjectEvent",    "UnlockObjectEvent" },
        { "ChangeSceneEvent",     "ChangeSceneEvent" },
        { "ChangeStateEvent",     "ChangeStateEvent" },
        { "AddItemEvent",         "AddItemEvent" },
        { "GenericNarrativeEvent","GenericNarrativeEvent" },
    };

    [MenuItem("Tools/Fix Broken Narrative Events")]
    public static void Fix()
    {
        int fixed_count = 0;
        int broken_count = 0;

        // Busca todos os .asset no projeto
        string[] guids = AssetDatabase.FindAssets("t:ScriptableObject");

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var so = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);

            // SO quebrado: carrega mas o script é null
            if (so == null) continue;
            var script = MonoScript.FromScriptableObject(so);
            if (script != null) continue; // está ok

            broken_count++;

            // Tenta descobrir o tipo pelo nome do arquivo .asset
            string fileName = System.IO.Path.GetFileNameWithoutExtension(path);
            string matchedClass = null;

            foreach (var kvp in ClassToScript)
            {
                if (fileName.Contains(kvp.Key) || path.Contains(kvp.Key))
                {
                    matchedClass = kvp.Value;
                    break;
                }
            }

            if (matchedClass == null)
            {
                Debug.LogWarning($"[FixBrokenNarrativeEvents] Não foi possível identificar a classe para: {path}");
                continue;
            }

            // Encontra o MonoScript pelo nome da classe
            var scriptGuids = AssetDatabase.FindAssets($"{matchedClass} t:MonoScript");
            MonoScript targetScript = null;

            foreach (var sGuid in scriptGuids)
            {
                string sPath = AssetDatabase.GUIDToAssetPath(sGuid);
                var candidate = AssetDatabase.LoadAssetAtPath<MonoScript>(sPath);
                if (candidate != null && candidate.GetClass()?.Name == matchedClass)
                {
                    targetScript = candidate;
                    break;
                }
            }

            if (targetScript == null)
            {
                Debug.LogWarning($"[FixBrokenNarrativeEvents] Script '{matchedClass}.cs' não encontrado no projeto para: {path}");
                continue;
            }

            // Reatribui o script via SerializedObject
            SerializedObject serialized = new SerializedObject(so);
            var scriptProp = serialized.FindProperty("m_Script");
            scriptProp.objectReferenceValue = targetScript;
            serialized.ApplyModifiedProperties();

            fixed_count++;
            Debug.Log($"[FixBrokenNarrativeEvents] ✓ Corrigido: {path} → {matchedClass}");
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog(
            "Fix Broken Narrative Events",
            $"Concluído!\n\n✓ Corrigidos: {fixed_count}\n⚠ Não identificados: {broken_count - fixed_count}\n\nVeja o Console para detalhes.",
            "OK"
        );
    }
}
#endif
