using UnityEngine;

/// <summary>
/// Sorteia, a cada partida, um ponto diferente pra cada braço do cemitério.
/// </summary>
public class ArmSpawner : MonoBehaviour
{
    [SerializeField] private Transform[] arms;
    [Tooltip("Pontos possíveis. Precisa ter pelo menos um por braço; quanto mais, mais variado.")]
    [SerializeField] private Transform[] spawnPoints;
    [Tooltip("Gira cada braço num ângulo aleatório em volta do eixo vertical.")]
    [SerializeField] private bool randomYaw = true;

    private void Awake()
    {
        if (arms == null || spawnPoints == null || spawnPoints.Length == 0) return;
        if (spawnPoints.Length < arms.Length)
            Debug.LogWarning($"[ArmSpawner] {arms.Length} braços e só {spawnPoints.Length} pontos; alguns braços ficam no lugar.");

        var points = (Transform[])spawnPoints.Clone();
        for (int i = points.Length - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (points[i], points[j]) = (points[j], points[i]);
        }

        for (int i = 0; i < arms.Length && i < points.Length; i++)
        {
            if (arms[i] == null || points[i] == null) continue;
            arms[i].position = points[i].position;
            if (randomYaw)
                arms[i].rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * arms[i].rotation;
        }
    }
}
