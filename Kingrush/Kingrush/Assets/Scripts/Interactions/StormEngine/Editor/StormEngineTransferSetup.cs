using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Linq;
using TMPro;

public static class StormEngineTransferSetup
{
    const string Prefab = "Assets/Prefabs/StormEngine/StormEngine.prefab";
    const string Controller = "Assets/Animators/StormEngine/KingrushStormEngine.controller";
    const string SharedPrompt = "Assets/Prefabs/UI/InteractionPrompt.prefab";
    const string CanvasPrefab = "Assets/Prefabs/UI/Canvas.prefab";
    const string DemoScene = "Assets/Scenes/StormEngine/StormEngineDemo.unity";
    static AnimationClip Clip(string file, string name) => AssetDatabase.LoadAllAssetsAtPath("Assets/Animators/StormEngine/Clips/"+file+".fbx").OfType<AnimationClip>().First(c=>c.name==name);
    static Transform Child(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).First(t=>t.name==name);
    [MenuItem("Tools/Storm Engine/Open Kingrush demo")]
    public static void OpenDemo() {
        if (EditorApplication.isPlayingOrWillChangePlaymode) {
            Debug.LogWarning("Stop Play mode before opening the Storm Engine demo.");
            return;
        }
        if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(DemoScene)) {
            Debug.LogError("Cannot find the Storm Engine demo: " + DemoScene);
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(DemoScene);
    }

    static void AddPushLayer(AnimatorController controller)
    {
        foreach (var layer in controller.layers)
            if (layer.name == "Storm Engine Push") return;

        var machine = new AnimatorStateMachine { name = "Storm Engine Push" };
        AssetDatabase.AddObjectToAsset(machine, controller);
        machine.defaultState = machine.AddState("Inactive");
        var connect = machine.AddState("Connect");
        connect.motion = Clip("PushSequence", "StormConnect");
        var push = machine.AddState("Push");
        push.motion = Clip("PushLoop", "StormPush");
        var hold = machine.AddState("Hold");
        hold.motion = push.motion;
        hold.speed = 0;
        controller.AddLayer(new AnimatorControllerLayer {
            name = "Storm Engine Push", stateMachine = machine,
            defaultWeight = 0, iKPass = true,
            blendingMode = AnimatorLayerBlendingMode.Override
        });
        EditorUtility.SetDirty(controller);
    }

    [MenuItem("Tools/Storm Engine/Set up selected scene player")]
    public static void PrepareSelectedPlayer()
    {
        var player = Selection.activeGameObject ? Selection.activeGameObject.GetComponentInParent<PlayerMovement>() : null;
        if (!player || !player.animator || EditorUtility.IsPersistent(player) || EditorApplication.isPlaying)
        {
            Debug.LogWarning("Select the player instance in your scene, outside Play mode.");
            return;
        }
        ConnectPrompt(player);
        ConnectScenePlayer(player);
        if (player.groundMask.value == 0)
        {
            Undo.RecordObject(player, "Set player ground layer");
            player.groundMask = LayerMask.GetMask("Ground");
            PrefabUtility.RecordPrefabInstancePropertyModifications(player);
            Debug.Log("Player Ground Mask now uses Ground. Set your floor, platform and ramps to the Ground layer too.", player);
        }
        EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
        var source = player.animator.runtimeAnimatorController as AnimatorController;
        if (!source)
        {
            Debug.LogWarning("The player needs a regular Animator Controller. Keep any custom animation overrides and ask the team to add the Storm Engine Push layer manually.", player);
            return;
        }
        foreach (var layer in source.layers)
            if (layer.name == "Storm Engine Push")
            {
                Debug.Log("This player's Animator already has the Storm Engine Push layer.", player);
                return;
            }
        string path = AssetDatabase.GenerateUniqueAssetPath("Assets/Animators/StormEngine/PlayerStormEngine.controller");
        if (!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source), path)) return;
        var copy = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        AddPushLayer(copy);
        Undo.RecordObject(player.animator, "Prepare Storm Engine animation");
        player.animator.runtimeAnimatorController = copy;
        PrefabUtility.RecordPrefabInstancePropertyModifications(player.animator);
        EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Added pushing to a copy of this player's own controller. Original animation asset and player prefab are unchanged. Save your scene.", player);
    }

    static void ConnectPrompt(PlayerMovement player)
    {
        var shared = player.GetComponent<InteractionController>();
        if (!shared)
        {
            Debug.LogWarning("This scene player needs the team's InteractionController.", player);
            return;
        }
        var settings = new SerializedObject(shared);
        var ui = settings.FindProperty("_interactionUI");
        if (ui.objectReferenceValue && !EditorUtility.IsPersistent(ui.objectReferenceValue)) return;
        foreach (var healthUI in UnityEngine.Object.FindObjectsByType<PlayerHealthUI>())
        {
            if (healthUI.playerHealth != player.GetComponent<Health>()) continue;
            var canvas = healthUI.GetComponent<Canvas>();
            if (!canvas) continue;
            var prompt = canvas.transform.Find("InteractionPrompt");
            if (!prompt) prompt = canvas.transform.Find("InteractionUI");
            if (!prompt)
            {
                var added = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(SharedPrompt), canvas.transform);
                prompt = added.transform;
                Undo.RegisterCreatedObjectUndo(added, "Add interaction prompt");
            }
            prompt.gameObject.SetActive(true);
            Undo.RecordObject(shared, "Connect scene interaction prompt");
            ui.objectReferenceValue = prompt.gameObject;
            settings.ApplyModifiedProperties();
            PrefabUtility.RecordPrefabInstancePropertyModifications(shared);
            return;
        }
        Debug.LogWarning("Assign the visible prompt under your health Canvas to the scene player's Interaction UI field.", player);
    }

    // Editor-only assignment: the saved scene has direct references at runtime.
    public static void ConnectScenePlayer(PlayerMovement player)
    {
        var core = UnityEngine.Object.FindAnyObjectByType<StormEngineCore>();
        if (!core) return;
        var engine = player.animator.GetComponent<StormEngine>();
        if (!engine) engine = Undo.AddComponent<StormEngine>(player.animator.gameObject);
        engine.movement = player;
        engine.animator = player.animator;
        engine.combat = player.GetComponent<PlayerAttack>();
        engine.health = player.GetComponent<Health>();
        engine.capsule = player.GetComponent<CharacterController>();
        engine.interactor = player.GetComponent<InteractionController>();
        foreach (var look in UnityEngine.Object.FindObjectsByType<MouseMovement>())
            if (look.playerBody == player.transform) engine.look = look;
        engine.core = core;
        var root = core.transform;
        while (root.parent && root.name != "StormEngine") root = root.parent;
        engine.timingPanel = Child(root, "Timing Minigame").gameObject;
        engine.pointer = Child(root, "Pointer").GetComponent<RectTransform>();
        engine.targetZone = Child(root, "Target Zone").GetComponent<Image>();
        engine.progressText = Child(root, "Progress").GetComponent<TMP_Text>();
        engine.feedback = Child(root, "Instructions").GetComponent<TMP_Text>();
        foreach (var crystal in core.crystals)
        {
            var shooter = crystal.GetComponent<StormCrystalShooter>();
            shooter.core = core;
            shooter.source = root;
            PrefabUtility.RecordPrefabInstancePropertyModifications(shooter);
        }
        EditorUtility.SetDirty(engine);
        EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
    }

}
