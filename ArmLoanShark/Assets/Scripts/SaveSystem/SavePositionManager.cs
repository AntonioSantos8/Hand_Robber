using System.Collections;
using System.IO;
using BitWave_Labs.AnimatedTextReveal;
using TMPro;
using UnityEngine;

[System.Serializable]
public class PositionSaveData
{
    public float x, y, z;
}

public class SavePositionManager : MonoBehaviour
{
    // Set to true before a ChangeSceneEvent transition so Start() doesn't override the spawn point.
    public static bool SkipPositionLoad = false;

    [SerializeField] private Transform playerTransform;
    [SerializeField] private TMP_Text saveTxt;
    [SerializeField] private AnimatedTextReveal _animatedTextReveal;
    [SerializeField] private Transform initialSpawn;

    private string SaveFilePath => Path.Combine(Application.persistentDataPath, "posicao.json");

    // ── Unity lifecycle ───────────────────────────────────────────────────────
    private void Start()
    {
        if (SkipPositionLoad)
        {
            SkipPositionLoad = false;
            return;
        }

        if (!File.Exists(SaveFilePath))
            SetPlayerPosition(initialSpawn != null ? initialSpawn.position : Vector3.zero);
        else
            LoadPosition();
    }

    // ── Public API ────────────────────────────────────────────────────────────

    public void SavePosition()
    {
        if (playerTransform == null) return;

        var data = new PositionSaveData
        {
            x = playerTransform.position.x,
            y = playerTransform.position.y,
            z = playerTransform.position.z
        };

        File.WriteAllText(SaveFilePath, JsonUtility.ToJson(data, true));
        Debug.Log($"[Save] Posição salva: {playerTransform.position}");
        StartCoroutine(SaveFeedbackRoutine());
    }

    public void LoadPosition()
    {
        if (playerTransform == null) return;

        if (!File.Exists(SaveFilePath))
        {
            SetPlayerPosition(initialSpawn != null ? initialSpawn.position : Vector3.zero);
            return;
        }

        string json = File.ReadAllText(SaveFilePath);
        var data = JsonUtility.FromJson<PositionSaveData>(json);
        SetPlayerPosition(new Vector3(data.x, data.y, data.z));
        Debug.Log($"[Save] Posição carregada: {playerTransform.position}");
    }

    public void DeleteSave()
    {
        if (File.Exists(SaveFilePath))
            File.Delete(SaveFilePath);
    }

    // ── Private ───────────────────────────────────────────────────────────────

    // CharacterController resists direct transform.position changes — must disable it first.
    private void SetPlayerPosition(Vector3 position)
    {
        var cc = playerTransform.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        playerTransform.position = position;
        if (cc != null) cc.enabled = true;
    }

    private IEnumerator SaveFeedbackRoutine()
    {
        if (saveTxt == null) yield break;

        saveTxt.text = "Salvando...";
        yield return new WaitForSeconds(1f);
        saveTxt.text = "Jogo salvo!";
        yield return new WaitForSeconds(2f);
        saveTxt.text = "";
    }
}
