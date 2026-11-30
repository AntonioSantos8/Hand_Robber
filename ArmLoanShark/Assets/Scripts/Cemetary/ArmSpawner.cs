using UnityEngine;

/// <summary>
/// Sorteia, a cada partida (e quando o jogador morre e perde os braços), um ponto diferente pra cada braço do cemitério.
/// Cada braço mantém, no ponto novo, a mesma altura em relação ao chão que tinha na cena (ajustada no
/// editor pra ele ficar deitado e encostado na grama), então não fica enterrado nem flutuando.
/// </summary>
public class ArmSpawner : MonoBehaviour
{
    [SerializeField] private Transform[] arms;
    [Tooltip("Pontos possíveis. Precisa ter pelo menos um por braço; quanto mais, mais variado.")]
    [SerializeField] private Transform[] spawnPoints;
    [Tooltip("Gira cada braço num ângulo aleatório em volta do eixo vertical.")]
    [SerializeField] private bool randomYaw = true;
    [Tooltip("Mantém a altura de cada braço em relação ao chão (a da cena) no ponto sorteado.")]
    [SerializeField] private bool keepHeightAboveGround = true;

    public Transform[] SpawnPoints => spawnPoints;

    private void Awake() => Scatter();

    /// <summary>Sorteia de novo o lugar de todos os braços.</summary>
    public void Scatter()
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

            // Girar só em volta do eixo vertical não muda a altura do braço, então basta repetir o offset.
            float offset = 0f;
            bool hasOffset = false;
            if (keepHeightAboveGround && TryGroundHeight(arms[i].position, out float oldGround))
            {
                hasOffset = true;
                offset = arms[i].position.y - oldGround;
            }

            Vector3 position = points[i].position;
            if (hasOffset && TryGroundHeight(position, out float newGround)) position.y = newGround + offset;
            arms[i].position = position;

            if (randomYaw)
                arms[i].rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * arms[i].rotation;
        }
    }

    /// <summary>Altura do chão (terreno, ou o que estiver embaixo) num ponto.</summary>
    public static bool TryGroundHeight(Vector3 point, out float height)
    {
        foreach (var terrain in Terrain.activeTerrains)
        {
            if (terrain == null || terrain.terrainData == null) continue;
            Vector3 origin = terrain.transform.position;
            Vector3 size = terrain.terrainData.size;
            if (point.x < origin.x || point.x > origin.x + size.x || point.z < origin.z || point.z > origin.z + size.z) continue;
            height = terrain.SampleHeight(point) + origin.y;
            return true;
        }

        if (Physics.Raycast(point + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 10f, ~0, QueryTriggerInteraction.Ignore))
        {
            height = hit.point.y;
            return true;
        }
        height = 0f;
        return false;
    }
}
