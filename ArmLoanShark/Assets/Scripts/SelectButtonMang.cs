using UnityEngine;
using UnityEngine.EventSystems;

public class SelectButtonMang : MonoBehaviour
{
    void OnEnable()
    {
        // A cena Main não tem EventSystem (o PC é navegado pelo PcButtonNavigator).
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(gameObject);
    }
}
