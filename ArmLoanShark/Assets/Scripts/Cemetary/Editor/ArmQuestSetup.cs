#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;

/// <summary>
/// Monta o objetivo dos braços na cena aberta: ArmQuest, os 2 braços do cemitério,
/// a cutscene da revelação (provisória), a barra do corte e a entrega nos 3 agiotas.
/// Menu: Tools > Hand Robber > Setup Arm Quest. Ctrl+Z desfaz os objetos criados.
/// </summary>
public static class ArmQuestSetup
{
    private const string RootName = "[ARM QUEST]";
    private const string ArmItemPath = "Assets/Scripts/Inventory/Item_Arm.asset";
    private const string ArmModelPath = "Assets/Fonts/ArmMenu.fbx";
    private const string ArmMaterialPath = "Assets/Fonts/Braço.mat";
    private const string TimelinePath = "Assets/Animation/Timelines/ArmReveal.playable";
    private const string CemeteryEventPath = "Assets/Scripts/Narrative/Chapters/5/Find Cemetery/Generic/Event_ChangeScene.asset";
    private const string ReturnEventPath = "Assets/Scripts/Narrative/Chapters/5/Find Cemetery/Generic/Event_ReturnToSharks.asset";

    private static readonly string[] SharkNames = { "Jonas", "James", "Leandro" };

    // Lugares livres dentro do cemitério (x, z no mundo): pátio e fim do corredor.
    private static readonly Vector2[] ArmSpots = { new Vector2(26f, 95f), new Vector2(46f, 170f) };

    // Pontos pros braços sortearem: abertos, na beira dos caminhos, longe de árvores, lápides e covas
    // (os mesmos que estão na cena desde 10/11/2026).
    private static readonly Vector2[] SpawnSpots =
    {
        new Vector2(44f, 76f), new Vector2(39f, 99.5f), new Vector2(47f, 89f), new Vector2(45f, 122f),
        new Vector2(42f, 146f), new Vector2(44f, 168f), new Vector2(66f, 167f), new Vector2(82f, 167f),
        new Vector2(64f, 134f), new Vector2(84f, 134f), new Vector2(35f, 88f), new Vector2(52f, 80f)
    };

    private const float ArmScale = 1.5f;

    private const string RevealLine =
        "They asked for three arms.\n\nThe graves only had two.\n\nThe third one is yours.";

    [MenuItem("Tools/Hand Robber/Setup Arm Quest")]
    public static void Setup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Fail("Saia do Play Mode antes de rodar o setup.");
            return;
        }
        if (GameObject.Find(RootName) != null)
        {
            Fail($"O objeto \"{RootName}\" já existe na cena. Apague ele (e os braços/entregas) se quiser montar de novo.");
            return;
        }

        var armItem = AssetDatabase.LoadAssetAtPath<ItemSO>(ArmItemPath);
        var cemetery = Object.FindAnyObjectByType<CemetaryManager>(FindObjectsInactive.Include);
        int layer = LayerMask.NameToLayer("Interactable");
        if (armItem == null) { Fail($"Não achei o item do braço em {ArmItemPath}."); return; }
        if (cemetery == null) { Fail("Não achei o CemetaryManager na cena aberta. Abra a cena Main."); return; }
        if (layer < 0) { Fail("A layer \"Interactable\" não existe."); return; }

        var report = new List<string>();

        var root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Setup Arm Quest");
        var quest = root.AddComponent<ArmQuest>();

        var arms = CreateArms(cemetery.transform, armItem, layer, report);
        var deliveries = CreateDeliveries(armItem, layer, report);

        var canvas = CreateCanvas(root.transform);
        var overlay = CreateRevealOverlay(canvas.transform);
        var slider = CreateCutBar(canvas.transform);
        var director = CreateRevealCutscene(root.transform, overlay, report);

        var so = new SerializedObject(quest);
        so.FindProperty("armItem").objectReferenceValue = armItem;
        so.FindProperty("armsToFind").intValue = arms;
        so.FindProperty("revealCutscene").objectReferenceValue = director;
        so.FindProperty("cutProgressBar").objectReferenceValue = slider;
        var list = so.FindProperty("deliveries");
        list.arraySize = deliveries.Count;
        for (int i = 0; i < deliveries.Count; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = deliveries[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        WireArmCut(quest, deliveries, report);

        EditorUtility.SetDirty(quest);
        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;

        string summary = "Arm Quest montado:\n\n- " + string.Join("\n- ", report) + "\n\nConfira na cena e salve com Ctrl+S.";
        Debug.Log("[ArmQuestSetup] " + summary);
        EditorUtility.DisplayDialog("Setup Arm Quest", summary, "OK");
    }

    [MenuItem("Tools/Hand Robber/Setup Arm Spawns")]
    public static void SetupSpawns()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Fail("Saia do Play Mode antes de rodar o setup.");
            return;
        }

        var cemetery = Object.FindAnyObjectByType<CemetaryManager>(FindObjectsInactive.Include);
        Transform group = cemetery != null ? cemetery.transform.Find("Arms") : null;
        if (group == null) { Fail("Não achei Cemiterio/Arms. Rode Setup Arm Quest primeiro."); return; }
        if (group.GetComponent<ArmSpawner>() != null)
        {
            Fail("Cemiterio/Arms já tem um ArmSpawner. Apague ele e o objeto SpawnPoints se quiser montar de novo.");
            return;
        }

        var arms = new List<Transform>();
        foreach (var collectable in group.GetComponentsInChildren<CollectableInteractable>(true))
            arms.Add(collectable.transform);
        if (arms.Count == 0) { Fail("Nenhum braço (CollectableInteractable) dentro de Cemiterio/Arms."); return; }

        var pointsRoot = new GameObject("SpawnPoints");
        Undo.RegisterCreatedObjectUndo(pointsRoot, "Setup Arm Spawns");
        pointsRoot.transform.SetParent(group, false);

        var points = new List<Transform>();
        for (int i = 0; i < SpawnSpots.Length; i++)
        {
            var point = new GameObject($"Spawn_{i + 1}");
            point.transform.SetParent(pointsRoot.transform, false);
            point.transform.position = GroundPoint(SpawnSpots[i]);
            points.Add(point.transform);
        }

        foreach (var arm in arms)
        {
            Undo.RecordObject(arm, "Setup Arm Spawns");
            arm.localScale = Vector3.one * ArmScale;
        }

        var spawner = Undo.AddComponent<ArmSpawner>(group.gameObject);
        var so = new SerializedObject(spawner);
        var armList = so.FindProperty("arms");
        armList.arraySize = arms.Count;
        for (int i = 0; i < arms.Count; i++) armList.GetArrayElementAtIndex(i).objectReferenceValue = arms[i];
        var pointList = so.FindProperty("spawnPoints");
        pointList.arraySize = points.Count;
        for (int i = 0; i < points.Count; i++) pointList.GetArrayElementAtIndex(i).objectReferenceValue = points[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(group.gameObject.scene);
        Selection.activeGameObject = group.gameObject;

        string summary = $"{points.Count} pontos de spawn em Cemiterio/Arms/SpawnPoints e ArmSpawner no Arms.\n"
                         + $"Os {arms.Count} braços agora têm escala {ArmScale}.\n\nConfira na cena e salve com Ctrl+S.";
        Debug.Log("[ArmQuestSetup] " + summary);
        EditorUtility.DisplayDialog("Setup Arm Spawns", summary, "OK");
    }

    // ── Braços do cemitério ──────────────────────────────────────────────────

    private static int CreateArms(Transform cemetery, ItemSO armItem, int layer, List<string> report)
    {
        var group = new GameObject("Arms");
        Undo.RegisterCreatedObjectUndo(group, "Setup Arm Quest");
        group.transform.SetParent(cemetery, false);

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ArmModelPath);
        var material = AssetDatabase.LoadAssetAtPath<Material>(ArmMaterialPath);

        for (int i = 0; i < ArmSpots.Length; i++)
        {
            var arm = new GameObject($"Arm_{i + 1}");
            arm.layer = layer;
            arm.transform.SetParent(group.transform, false);
            arm.transform.position = GroundPoint(ArmSpots[i]);
            arm.transform.rotation = Quaternion.Euler(0f, 37f * (i + 1), 0f);

            CreateArmVisual(arm.transform, model, material);

            // Caixa de ~0.9 m em volta do braço, em trigger pra não travar o jogador nem o monstro.
            Vector3 scale = arm.transform.lossyScale;
            var box = arm.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(0.9f / scale.x, 0.6f / scale.y, 0.9f / scale.z);
            box.center = new Vector3(0f, 0.3f / scale.y, 0f);

            var collectable = arm.AddComponent<CollectableInteractable>();
            var so = new SerializedObject(collectable);
            so.FindProperty("item").objectReferenceValue = armItem;
            so.FindProperty("label").stringValue = "Pick up";
            so.FindProperty("destroyOnCollect").boolValue = true;
            so.FindProperty("advanceOnCollect").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        report.Add($"{ArmSpots.Length} braços em Cemiterio/Arms (mude a posição à vontade)"
                   + (model == null ? " — sem o modelo ArmMenu.fbx, usei uma cápsula" : ""));
        return ArmSpots.Length;
    }

    private static void CreateArmVisual(Transform arm, GameObject model, Material material)
    {
        GameObject visual;
        if (model != null)
        {
            visual = (GameObject)PrefabUtility.InstantiatePrefab(model, arm);
            foreach (var camera in visual.GetComponentsInChildren<Camera>(true)) camera.enabled = false;
            foreach (var light in visual.GetComponentsInChildren<Light>(true)) light.enabled = false;
        }
        else
        {
            visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.transform.SetParent(arm, false);
            visual.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            visual.transform.localScale = new Vector3(0.25f, 0.5f, 0.25f);
        }
        visual.name = "Visual";
        visual.transform.localPosition = Vector3.zero;

        var renderers = visual.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return;
        if (model != null && material != null)
        {
            foreach (var renderer in renderers) renderer.sharedMaterial = material;
        }

        // Deixa o modelo com ~0.8 m no maior lado e apoiado no chão, seja qual for a escala do FBX.
        Bounds bounds = WorldBounds(renderers);
        float largest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        if (largest > 0.0001f) visual.transform.localScale *= 0.8f / largest;

        bounds = WorldBounds(renderers);
        Vector3 offset = arm.position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        visual.transform.position += offset;
    }

    private static Bounds WorldBounds(Renderer[] renderers)
    {
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    private static Vector3 GroundPoint(Vector2 spot)
    {
        foreach (var terrain in Terrain.activeTerrains)
        {
            if (terrain.terrainData == null) continue;
            Vector3 origin = terrain.transform.position;
            Vector3 size = terrain.terrainData.size;
            if (spot.x < origin.x || spot.x > origin.x + size.x) continue;
            if (spot.y < origin.z || spot.y > origin.z + size.z) continue;

            var point = new Vector3(spot.x, 0f, spot.y);
            point.y = terrain.SampleHeight(point) + origin.y;
            return point;
        }
        return new Vector3(spot.x, -34.5f, spot.y);
    }

    // ── Entrega nos agiotas ──────────────────────────────────────────────────

    // Cada agiota já tem um DialogueTriggerInteractable no próprio objeto, e o InteractionSystem
    // só enxerga o primeiro interagível que acha. Por isso a entrega fica num objeto filho, com um
    // collider um pouco maior, que só é ligado depois que o jogador corta o braço.
    private static List<PuzzleInteractable> CreateDeliveries(ItemSO armItem, int layer, List<string> report)
    {
        var deliveries = new List<PuzzleInteractable>();
        var missing = new List<string>();

        foreach (string sharkName in SharkNames)
        {
            Transform shark = FindShark(sharkName);
            if (shark == null) { missing.Add(sharkName); continue; }

            var delivery = new GameObject("ArmDelivery");
            Undo.RegisterCreatedObjectUndo(delivery, "Setup Arm Quest");
            delivery.layer = layer;
            delivery.transform.SetParent(shark, false);

            var capsule = delivery.AddComponent<CapsuleCollider>();
            var source = shark.GetComponent<CapsuleCollider>();
            if (source != null)
            {
                capsule.center = source.center;
                capsule.height = source.height;
                capsule.direction = source.direction;
                capsule.radius = source.radius * 1.2f;
            }
            else
            {
                capsule.center = new Vector3(0f, 1f, 0f);
                capsule.height = 2f;
                capsule.radius = 0.5f;
            }
            capsule.isTrigger = true;

            var puzzle = delivery.AddComponent<PuzzleInteractable>();
            var so = new SerializedObject(puzzle);
            so.FindProperty("label").stringValue = "Deliver arm";
            so.FindProperty("requiredItemId").stringValue = armItem.ItemId;
            so.FindProperty("consumeItem").boolValue = true;
            so.FindProperty("advanceOnSolve").boolValue = false;
            // Some depois de entregar, pra não ficar na frente do diálogo do agiota.
            so.FindProperty("deactivateOnSolve").objectReferenceValue = delivery;
            so.ApplyModifiedPropertiesWithoutUndo();

            delivery.SetActive(false);
            deliveries.Add(puzzle);
        }

        report.Add($"{deliveries.Count} entregas (objeto ArmDelivery, desligado, dentro de cada agiota)");
        if (missing.Count > 0)
            report.Add("ATENÇÃO: não achei estes agiotas na cena: " + string.Join(", ", missing));
        return deliveries;
    }

    private static Transform FindShark(string sharkName)
    {
        foreach (var npc in Object.FindObjectsByType<DialogueTriggerInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (npc.name == sharkName) return npc.transform;
        }
        return null;
    }

    // ── UI: revelação e barra do corte ───────────────────────────────────────

    private static GameObject CreateCanvas(Transform root)
    {
        var canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler));
        canvasObject.layer = LayerMask.NameToLayer("UI");
        canvasObject.transform.SetParent(root, false);

        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;

        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        return canvasObject;
    }

    private static GameObject CreateRevealOverlay(Transform canvas)
    {
        var overlay = new GameObject("RevealOverlay", typeof(RectTransform), typeof(Image));
        overlay.layer = canvas.gameObject.layer;
        overlay.transform.SetParent(canvas, false);
        Stretch(overlay.GetComponent<RectTransform>());

        var background = overlay.GetComponent<Image>();
        background.color = new Color(0f, 0f, 0f, 0.9f);
        background.raycastTarget = false;

        var textObject = new GameObject("Text", typeof(RectTransform));
        textObject.layer = overlay.layer;
        textObject.transform.SetParent(overlay.transform, false);
        var rect = textObject.GetComponent<RectTransform>();
        Stretch(rect);
        rect.offsetMin = new Vector2(200f, 150f);
        rect.offsetMax = new Vector2(-200f, -150f);

        var text = textObject.AddComponent<TextMeshProUGUI>();
        text.text = RevealLine;
        text.fontSize = 54f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(0.85f, 0.1f, 0.1f, 1f);
        text.raycastTarget = false;

        overlay.SetActive(false);
        return overlay;
    }

    private static Slider CreateCutBar(Transform canvas)
    {
        var resources = new DefaultControls.Resources
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd")
        };

        var sliderObject = DefaultControls.CreateSlider(resources);
        sliderObject.name = "CutProgress";
        sliderObject.layer = canvas.gameObject.layer;
        sliderObject.transform.SetParent(canvas, false);

        var rect = sliderObject.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 160f);
        rect.sizeDelta = new Vector2(500f, 26f);

        var slider = sliderObject.GetComponent<Slider>();
        slider.interactable = false;
        slider.transition = Selectable.Transition.None;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0f;

        // É só uma barra de progresso: sem bolinha de arrastar.
        if (slider.handleRect != null)
        {
            var handleArea = slider.handleRect.parent.gameObject;
            slider.handleRect = null;
            Object.DestroyImmediate(handleArea);
        }
        if (slider.fillRect != null)
        {
            var fill = slider.fillRect.GetComponent<Image>();
            if (fill != null) fill.color = new Color(0.7f, 0.05f, 0.05f, 1f);
        }

        foreach (var graphic in sliderObject.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
        sliderObject.SetActive(false);
        return slider;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    // ── Cutscene da revelação (provisória) ───────────────────────────────────

    private static PlayableDirector CreateRevealCutscene(Transform root, GameObject overlay, List<string> report)
    {
        var timeline = AssetDatabase.LoadAssetAtPath<TimelineAsset>(TimelinePath);
        if (timeline == null)
        {
            timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            AssetDatabase.CreateAsset(timeline, TimelinePath);

            var track = timeline.CreateTrack<ActivationTrack>(null, "Reveal Overlay");
            track.postPlaybackState = ActivationTrack.PostPlaybackState.Inactive;
            var clip = track.CreateDefaultClip();
            clip.start = 0;
            clip.duration = 7;

            EditorUtility.SetDirty(timeline);
            AssetDatabase.SaveAssets();
        }

        var directorObject = new GameObject("RevealCutscene");
        directorObject.transform.SetParent(root, false);
        var director = directorObject.AddComponent<PlayableDirector>();
        director.playOnAwake = false;
        director.extrapolationMode = DirectorWrapMode.None;
        director.playableAsset = timeline;

        foreach (var track in timeline.GetOutputTracks())
        {
            if (track is ActivationTrack) director.SetGenericBinding(track, overlay);
        }

        report.Add($"Cutscene provisória (texto na tela por 7 s) em {TimelinePath} — troque pela sua");
        return director;
    }

    // ── Depois do corte: liga as entregas e volta pros agiotas ───────────────

    private static void WireArmCut(ArmQuest quest, List<PuzzleInteractable> deliveries, List<string> report)
    {
        var field = typeof(ArmQuest).GetField("onArmCut", BindingFlags.Instance | BindingFlags.NonPublic);
        var onArmCut = field.GetValue(quest) as UnityEvent;
        if (onArmCut == null)
        {
            onArmCut = new UnityEvent();
            field.SetValue(quest, onArmCut);
        }

        foreach (var delivery in deliveries)
            UnityEventTools.AddBoolPersistentListener(onArmCut, delivery.gameObject.SetActive, true);

        var eventsFunc = Object.FindAnyObjectByType<EventsFunc>(FindObjectsInactive.Include);
        var returnEvent = GetReturnEvent();
        if (eventsFunc != null && returnEvent != null)
        {
            UnityEventTools.AddObjectPersistentListener<ChangeSceneEvent>(onArmCut, eventsFunc.EventSceneChange, returnEvent);
            report.Add("Ao cortar o braço: liga as entregas e leva o jogador pra sala dos agiotas (evento On Arm Cut)");
        }
        else
        {
            report.Add("ATENÇÃO: não consegui ligar a volta pra sala dos agiotas (EventsFunc ou evento de cena faltando)");
        }
    }

    private static ChangeSceneEvent GetReturnEvent()
    {
        var existing = AssetDatabase.LoadAssetAtPath<ChangeSceneEvent>(ReturnEventPath);
        if (existing != null) return existing;

        string destination = FindSharkRoomTargetId();
        if (string.IsNullOrEmpty(destination)) return null;

        var returnEvent = ScriptableObject.CreateInstance<ChangeSceneEvent>();
        returnEvent.EventLabel = "Return to loan sharks";
        returnEvent.AutoAdvance = false;
        returnEvent.destinationId = destination;
        returnEvent.OnSceneChanged = new UnityEvent();

        // Mesma transição usada pra chegar no cemitério.
        var cemeteryEvent = AssetDatabase.LoadAssetAtPath<ChangeSceneEvent>(CemeteryEventPath);
        if (cemeteryEvent != null)
        {
            returnEvent.fadeEffect = cemeteryEvent.fadeEffect;
            returnEvent.newDuration = cemeteryEvent.newDuration;
        }

        AssetDatabase.CreateAsset(returnEvent, ReturnEventPath);
        AssetDatabase.SaveAssets();
        return returnEvent;
    }

    private static string FindSharkRoomTargetId()
    {
        foreach (var target in Object.FindObjectsByType<SceneTransitionTarget>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (target.name == "Spawn_SalaReuniao") return target.TargetId;
        }
        return null;
    }

    private static void Fail(string message)
    {
        Debug.LogWarning("[ArmQuestSetup] " + message);
        EditorUtility.DisplayDialog("Setup Arm Quest", message, "OK");
    }
}
#endif
