using TMPro;
using UnityEngine;

public class EventsFunc : MonoBehaviour
{
    [SerializeField] private TMP_Text missionText;

    [SerializeField] private GameObject[] scenesModels;
    [SerializeField] private ChangeSceneEvent changeSceneEvent;
    public void DesactiveScene()
    {
        foreach (var scene in scenesModels)
        {
            scene.SetActive(false);
        }
        print("Desactivating scenes");
    }
    public void EventSceneChange(ChangeSceneEvent changeSceneEvent)
    {
        changeSceneEvent.Execute(() => { });
    }
    void OnEnable() => changeSceneEvent.OnSceneChanged.AddListener(DesactiveScene);
    private void Start()
    {
        ChangeMissionText("Go to the door");
    }
    public void ChangeMissionText(string newText)
    {
        if (missionText != null)
        {
            string message = $"Changing mission text to: {newText}";
            print(message);
            missionText.text = newText;
        }
    }
}
