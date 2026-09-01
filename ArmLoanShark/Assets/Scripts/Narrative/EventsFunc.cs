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
        Debug.Log("[EventsFunc] Desactivating scenes");
    }
    public void EventSceneChange(ChangeSceneEvent changeSceneEvent)
    {
        changeSceneEvent.Execute(() => { });
    }
    void OnEnable()  => changeSceneEvent.OnSceneChanged.AddListener(DesactiveScene);
    void OnDisable() => changeSceneEvent.OnSceneChanged.RemoveListener(DesactiveScene);
    public void ChangeMissionText(string newText)
    {
        if (missionText != null)
        {
            Debug.Log($"[EventsFunc] Changing mission text to: {newText}");
            missionText.text = newText;
        }
    }
}
