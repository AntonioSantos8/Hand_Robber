using UnityEngine;

public class RotacaoContinua : MonoBehaviour
{
    public float velocidade = 100f;

    void Update()
    {
        transform.Rotate(0f, velocidade * Time.deltaTime, 0f);
    }
}