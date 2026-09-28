using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class SavePlayModeTests
{
    [UnityTest]
    public IEnumerator SaveAndLoadRestoresWorld()
    {
        SceneManager.LoadScene("Menu", LoadSceneMode.Single);
        yield return null;
        SceneManager.SetActiveScene(SceneManager.CreateScene("SaveValidation"));
        var item = ScriptableObject.CreateInstance(Type.GetType("ItemSO, Assembly-CSharp", true));
        Field(item, "ItemId", "playmode-validation-item");
        Field(item, "DisplayName", "Validation Item");
        var player = new GameObject("Player");
        var pickupObject = new GameObject("Pickup");
        var pickup = Add(pickupObject, "CollectableInteractable");
        Field(pickup, "item", item);
        Field(pickup, "advanceOnCollect", false);
        var enabledByPuzzle = new GameObject("EnabledByPuzzle");
        enabledByPuzzle.SetActive(false);
        var disabledByPuzzle = new GameObject("DisabledByPuzzle");
        var puzzle = Add(new GameObject("Puzzle"), "PuzzleInteractable");
        Field(puzzle, "requiredItemId", "playmode-validation-item");
        Field(puzzle, "consumeItem", false);
        Field(puzzle, "advanceOnSolve", false);
        Field(puzzle, "activateOnSolve", enabledByPuzzle);
        Field(puzzle, "deactivateOnSolve", disabledByPuzzle);
        var doorObject = new GameObject("Door");
        var door = Add(doorObject, "Door");
        Field(door, "pivot", doorObject.transform);
        Field(door, "openRotation", new Vector3(0, 90, 0));
        var dialogue = Add(new GameObject("Dialogue"), "DialogueTriggerInteractable");
        var browser = Add(new GameObject("Browser"), "PcBrowserUI");
        var screen = new GameObject("Screen");
        var pc = Add(new GameObject("PC"), "PcController");
        Field(pc, "_screen", screen);
        var narrativeObject = new GameObject("NarrativeObject");
        var systems = new GameObject("Systems");
        systems.SetActive(false);
        Add(systems, "GameDirector");
        var inventory = Add(systems, "Inventory");
        var save = Add(systems, "SavePositionManager");
        string savePath = Path.Combine(Application.temporaryCachePath, "codex-playmode-save.json");
        if (File.Exists(savePath)) File.Delete(savePath);
        Field(save, "_savePathOverride", savePath);
        Field(save, "playerTransform", player.transform);
        systems.SetActive(true);
        yield return null;

        Call(pickup, "Interact");
        Call(puzzle, "Interact");
        Call(door, "RestoreOpen", true);
        Call(dialogue, "RestoreUsed", true);
        Call(browser, "RestoreCemeteryFound", true);
        Call(pc, "TurnOn");
        narrativeObject.SetActive(false);
        Call(save, "SaveGame");
        Assert.That(File.Exists(savePath), Is.True, "save file");

        Call(inventory, "RemoveItem", item);
        Call(pickup, "RestoreCollected", false);
        pickupObject.SetActive(true);
        Call(puzzle, "RestoreSolved", false);
        enabledByPuzzle.SetActive(false);
        disabledByPuzzle.SetActive(true);
        Call(door, "RestoreOpen", false);
        Call(dialogue, "RestoreUsed", false);
        Call(browser, "RestoreCemeteryFound", false);
        Call(pc, "RestorePoweredOn", false);
        narrativeObject.SetActive(true);
        Call(save, "LoadGame");

        Assert.That((bool)Call(inventory, "HasItem", item), Is.True, "inventory");
        Assert.That((bool)Property(pickup, "IsCollected") && !pickupObject.activeSelf, Is.True, "pickup");
        Assert.That((bool)Property(puzzle, "IsSolved") && enabledByPuzzle.activeSelf && !disabledByPuzzle.activeSelf, Is.True, "puzzle");
        Assert.That((bool)Property(door, "IsOpen"), Is.True, "door");
        Assert.That((bool)Property(dialogue, "IsUsed"), Is.True, "dialogue");
        Assert.That((bool)Property(browser, "IsCemeteryFound"), Is.True, "browser");
        Assert.That((bool)Property(pc, "IsPoweredOn") && screen.activeSelf, Is.True, "PC");
        Assert.That(narrativeObject.activeSelf, Is.False, "narrative object");
        File.WriteAllText(savePath, "{ invalid json");
        LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex(@"\[Save\] Erro ao carregar save"));
        Call(save, "LoadGame");
        Call(save, "SaveGame");
        Assert.That(File.ReadAllText(savePath), Is.EqualTo("{ invalid json"), "corrupt save preserved");
        Call(save, "DeleteSave");
        File.WriteAllText(savePath, "{\"savedAt\":\"2026-01-01\",\"chapterIndex\":0,\"eventIndex\":0}");
        Call(save, "LoadGame");
        Assert.That((bool)Call(inventory, "HasItem", item), Is.True, "legacy save load leaves current inventory intact");
        Call(save, "DeleteSave");
        UnityEngine.Object.Destroy(systems);
        UnityEngine.Object.Destroy(item);
        yield return null;
        if (File.Exists(savePath)) File.Delete(savePath);
    }

    private static Component Add(GameObject obj, string type)
        => obj.AddComponent(Type.GetType(type + ", Assembly-CSharp", true));

    private static void Field(object obj, string name, object value)
    {
        var field = obj.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, name);
        field.SetValue(obj, value);
    }

    private static object Property(object obj, string name)
        => obj.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public).GetValue(obj);

    private static object PrivateField(object obj, string name)
        => obj.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(obj);

    private static object Call(object obj, string name, params object[] args)
    {
        foreach (var method in obj.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public))
        {
            if (method.Name != name) continue;
            var parameters = method.GetParameters();
            if (parameters.Length != args.Length) continue;
            bool matches = true;
            for (int i = 0; i < args.Length; i++)
                if (args[i] != null && !parameters[i].ParameterType.IsInstanceOfType(args[i])) matches = false;
            if (matches) return method.Invoke(obj, args);
        }
        throw new MissingMethodException(obj.GetType().Name, name);
    }
}
