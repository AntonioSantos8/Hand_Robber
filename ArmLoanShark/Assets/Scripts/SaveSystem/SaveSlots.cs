using System.IO;
using UnityEngine;

/// <summary>
/// Slots de save. Cada slot é um arquivo JSON (+ uma miniatura .jpg) em persistentDataPath.
/// O menu escolhe o slot em <see cref="Current"/> antes de carregar a cena do jogo, e o
/// SavePositionManager lê e grava nesse slot.
/// O slot 1 usa o mesmo arquivo do save antigo (savegame.json), então saves existentes aparecem nele.
/// </summary>
public static class SaveSlots
{
    public const int Count = 4;

    public static int Current { get; set; } = 1;

    public static string PathFor(int slot)
    {
        string file = slot <= 1 ? "savegame.json" : $"savegame_{slot}.json";
        return Path.Combine(Application.persistentDataPath, file);
    }

    public static string ThumbnailFor(int slot) => Path.ChangeExtension(PathFor(slot), ".jpg");

    public static bool Exists(int slot) => File.Exists(PathFor(slot));

    /// <summary>Lê o save do slot só pra mostrar no menu. Null se vazio ou ilegível.</summary>
    public static GameSaveData Read(int slot)
    {
        try
        {
            if (!Exists(slot)) return null;
            var data = JsonUtility.FromJson<GameSaveData>(File.ReadAllText(PathFor(slot)));
            return data != null && !string.IsNullOrEmpty(data.savedAt) ? data : null;
        }
        catch
        {
            return null;
        }
    }

    public static void Delete(int slot)
    {
        string path = PathFor(slot);
        foreach (string file in new[] { path, path + ".bak", path + ".tmp", ThumbnailFor(slot) })
        {
            if (File.Exists(file)) File.Delete(file);
        }
    }
}
