using UnityEngine;

public class UnnactiveObj : MonoBehaviour
{
    [SerializeField] private GameObject objToDesactive;
    public void SetActiveFalse()
    {
        gameObject.SetActive(false);
    }
    public void SelectObjToDesactive()
    {
        objToDesactive.SetActive(false);
    }
}
