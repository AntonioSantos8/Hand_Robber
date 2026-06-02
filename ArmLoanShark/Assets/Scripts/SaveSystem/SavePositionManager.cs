using UnityEngine;
using System.IO;
using System.Collections;
using Unity.VisualScripting;
using TMPro;
using BitWave_Labs.AnimatedTextReveal;
[System.Serializable]
public class SavePosition
{
    public float x, y, z;
}
public class SavePositionManager : MonoBehaviour
{
    // Set to true before a ChangeSceneEvent transition so Start() doesn't override the spawn point
    public static bool SkipPositionLoad = false;

    [SerializeField] private Transform playerTransform;
    [SerializeField] private TMP_Text saveTxt;
    [SerializeField] private AnimatedTextReveal _animatedTextReveal;
    [SerializeField] private Transform initialSpawn;
    private void Start()
    {
        if (SkipPositionLoad)
        {
            SkipPositionLoad = false;
            return;
        }

        string path = Path.Combine(Application.persistentDataPath, "posicao.json");

        if (!File.Exists(path))
        {
            playerTransform.position = initialSpawn.position;
        }
        else
        {
            LoadPosition();
        }
    }
    public void SavePosition()
    {
        StartCoroutine(GameSaveFeedback());

        SavePosition save = new SavePosition();
        save.x = playerTransform.position.x;
        save.y = playerTransform.position.y;
        save.z = playerTransform.position.z;

        string json = JsonUtility.ToJson(save, true);
        File.WriteAllText(Application.persistentDataPath + "/posicao.json", json);

        Debug.Log("Posição salva: " + json);
    }
    public void LoadPosition()
    {
        Debug.Log("Tentando carregar posição...");
        string path = Application.persistentDataPath + "/posicao.json";

        if (File.Exists(path))
        {
            string json = File.ReadAllText(path);
            SavePosition save = JsonUtility.FromJson<SavePosition>(json);

            playerTransform.position = new Vector3(save.x, save.y, save.z);
            Debug.Log("Posição carregada: " + json);
        }
        else
        {
            playerTransform.position = initialSpawn.position;
        }
    }
    public void DeleteSave()
    {
        string path = Application.persistentDataPath + "/posicao.json";
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }
    private IEnumerator GameSaveFeedback()
    {
        saveTxt.text = "Saving game...";
        yield return new WaitForSeconds(2f);
        saveTxt.text = "Game saved!";
        yield return new WaitForSeconds(2f);
        saveTxt.text = "";
    }
}
