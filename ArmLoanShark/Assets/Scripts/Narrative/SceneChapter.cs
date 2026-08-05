using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Representa um capítulo/cena da narrativa.
/// Crie via: Assets > Create > Narrative > Chapter
/// </summary>
[CreateAssetMenu(fileName = "Chapter_00", menuName = "Narrative/Chapter")]
public class SceneChapter : ScriptableObject
{
    [Header("Identificação")]
    public string ChapterName = "Capítulo";

    [Tooltip("Nome da cena Unity a carregar. Deixe vazio para não trocar de cena.")]
    public string SceneName = "";

    [Tooltip("Texto exibido no mission text ao iniciar este capítulo. Deixe vazio para não alterar.")]
    public string MissionText = "";

    [TextArea(2, 4)]
    public string Description = "";

    [Header("Dev Play")]
    [Tooltip("TargetId do SceneTransitionTarget onde o jogador será colocado ao pular para este capítulo no DevPlay. Deixe vazio para não teleportar.")]
    public string DevSpawnTargetId = "";

    [Header("Eventos")]
    [Tooltip("Sequência de eventos deste capítulo. Execute em ordem.")]
    public List<NarrativeEvent> Events = new();
}
