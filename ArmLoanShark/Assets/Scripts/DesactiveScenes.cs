using UnityEngine;

public class DesactiveScenes : MonoBehaviour
{
    [SerializeField] private GameObject[] scenesModels;
    public void DesactiveScene()
    {
        foreach (var scene in scenesModels)
        {
            scene.SetActive(false);
        }
    }
}
