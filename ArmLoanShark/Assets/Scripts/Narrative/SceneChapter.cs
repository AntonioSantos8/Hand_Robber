using System.Collections.Generic;
using UnityEngine;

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

    [Header("Save")]
    [Tooltip("Se true, carregar um save dentro deste capítulo reinicia do evento 0 em vez de retomar do evento salvo. Use em capítulos lineares/cinemáticos (cutscenes em sequência) onde não faz sentido continuar no meio.")]
    public bool RestartFromBeginningOnLoad = false;
}
