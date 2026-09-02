using UnityEngine;

public class Bilhete : MonoBehaviour
{
    [SerializeField] private GameObject bilhete;
    public void Unnactive()
    {
        bilhete.SetActive(false);
    }
}
