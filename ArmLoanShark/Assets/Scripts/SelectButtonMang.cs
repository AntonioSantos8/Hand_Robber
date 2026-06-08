using UnityEngine;
using UnityEngine.EventSystems;

public class SelectButtonMang : MonoBehaviour
{
    void OnEnable()
    {
        EventSystem.current.SetSelectedGameObject(gameObject);
    }
}
