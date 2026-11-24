using UnityEngine;

public class Bilhete : MonoBehaviour
{
    [SerializeField] private GameObject bilhete;

    private Collider[] _colliders;

    private void Awake() => _colliders = GetComponents<Collider>();

    public void Unnactive()
    {
        bilhete.SetActive(false);
    }

    // Papel já pego (Visual escondido, inclusive vindo do save): a carta não pode ser pega de novo.
    // Sem isso, num save antigo (sem os colisores) ela ficava invisível mas clicável e, ao clicar,
    // mostrava a carta na câmera de novo e avançava a narrativa no lugar errado.
    private void LateUpdate()
    {
        if (bilhete == null || bilhete.activeSelf || _colliders == null) return;
        foreach (var collider in _colliders)
        {
            if (collider != null && collider.enabled) collider.enabled = false;
        }
    }
}
