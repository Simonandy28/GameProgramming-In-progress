using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using System.IO;

public static class WarheartImportSetup
{
    public const string PrefabPath="Assets/Prefabs/Warheart/Warheart.prefab";
    public const string AnimatorPath="Assets/Animators/Warheart/KingrushWarheart.controller";
    public const string ScenePath="Assets/Scenes/Warheart/WarheartDemo.unity";
    public static void Set(Object target,string field,Object value)
    {
        var data=new SerializedObject(target);data.FindProperty(field).objectReferenceValue=value;data.ApplyModifiedPropertiesWithoutUndo();
    }
    static AnimationClip Clip(string file)
    {
        foreach(var asset in AssetDatabase.LoadAllAssetsAtPath("Assets/Animators/Warheart/Clips/"+file+".fbx"))
            if(asset is AnimationClip clip&&!clip.name.StartsWith("__"))return clip;
        throw new System.Exception("Missing Warheart animation: "+file);
    }
    public static AnimatorController PrepareAnimator(string source,string destination)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(destination));
        if(!AssetDatabase.CopyAsset(source,destination))throw new System.Exception("Cannot copy Animator to "+destination);
        var animator=AssetDatabase.LoadAssetAtPath<AnimatorController>(destination);
        if(!animator)throw new System.Exception("Choose a regular Animator Controller as the starting asset.");
        bool speed=false;foreach(var p in animator.parameters)if(p.name=="WarheartActionSpeed")speed=true;
        if(!speed)animator.AddParameter("WarheartActionSpeed",AnimatorControllerParameterType.Float);
        AnimatorStateMachine machine=null;
        foreach(var layer in animator.layers)if(layer.name=="Warheart")machine=layer.stateMachine;
        if(!machine){
            machine=new AnimatorStateMachine{name="Warheart"};AssetDatabase.AddObjectToAsset(machine,animator);
            animator.AddLayer(new AnimatorControllerLayer{name="Warheart",stateMachine=machine,defaultWeight=0,iKPass=true,blendingMode=AnimatorLayerBlendingMode.Override});
        }
        foreach(var child in machine.states)machine.RemoveState(child.state);
        var ready=machine.AddState("Ready");ready.motion=Clip("Button Pushing");ready.speed=0;
        var pull=machine.AddState("Pull");pull.motion=Clip("Pulling Lever");pull.speedParameter="WarheartActionSpeed";pull.speedParameterActive=true;
        var button=machine.AddState("Button");button.motion=Clip("Button Pushing");button.speedParameter="WarheartActionSpeed";button.speedParameterActive=true;
        machine.defaultState=ready;EditorUtility.SetDirty(animator);return animator;
    }
    [MenuItem("Tools/Warheart/Open Kingrush demo")]
    public static void OpenDemo()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.OpenScene(ScenePath);
    }
    [MenuItem("Tools/Warheart/Set up selected scene player")]
    public static void PrepareSelectedPlayer()
    {
        var player = Selection.activeGameObject ? Selection.activeGameObject.GetComponentInParent<PlayerMovement>() : null;
        var console = Object.FindAnyObjectByType<WarheartInteraction>();
        if (!player || !player.animator || !console || EditorUtility.IsPersistent(player) || EditorApplication.isPlaying)
        {
            Debug.LogWarning("Select the scene player and place Warheart in the scene, outside Play mode.");
            return;
        }
        var original = player.animator.runtimeAnimatorController as AnimatorController;
        if (!original)
        {
            Debug.LogWarning("Prepare the Warheart layer on the player's intended Animator Controller.");
            return;
        }
        bool prepared = false;
        foreach (var layer in original.layers)
            if (layer.name == "Warheart") prepared = true;
        if (!prepared)
        {
            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/Animators/Warheart/PlayerWarheart.controller");
            var copy = PrepareAnimator(AssetDatabase.GetAssetPath(original), path);
            Undo.RecordObject(player.animator, "Prepare Warheart animation");
            player.animator.runtimeAnimatorController = copy;
            PrefabUtility.RecordPrefabInstancePropertyModifications(player.animator);
        }
        ConnectScenePlayer(player, console);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
        Debug.Log("Warheart player references saved directly in the scene. Save the scene before Play.");
    }

    // These assignments are Editor-only; gameplay uses the saved Inspector fields.
    public static void ConnectScenePlayer(PlayerMovement player, WarheartInteraction console)
    {
        Set(console, "movement", player);
        Set(console, "attack", player.GetComponent<PlayerAttack>());
        Set(console, "health", player.GetComponent<Health>());
        Set(console, "capsule", player.GetComponent<CharacterController>());
        Set(console, "interactor", player.GetComponent<InteractionController>());
        var shared = player.GetComponent<InteractionController>();
        var uiField = new SerializedObject(shared).FindProperty("_interactionUI");
        if (!uiField.objectReferenceValue || EditorUtility.IsPersistent(uiField.objectReferenceValue))
        {
            foreach (var healthUI in Object.FindObjectsByType<PlayerHealthUI>())
            {
                if (healthUI.playerHealth != player.GetComponent<Health>()) continue;
                var prompt = healthUI.transform.Find("InteractionPrompt");
                if (!prompt) prompt = healthUI.transform.Find("InteractionUI");
                if (!prompt)
                {
                    var added = (GameObject)PrefabUtility.InstantiatePrefab(
                        AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/InteractionPrompt.prefab"), healthUI.transform);
                    prompt = added.transform;
                }
                prompt.gameObject.SetActive(true);
                Set(shared, "_interactionUI", prompt.gameObject);
                break;
            }
        }
        Set(console, "animator", player.animator);
        foreach (var camera in Object.FindObjectsByType<MouseMovement>())
            if (camera.playerBody == player.transform) Set(console, "look", camera);
        var hands = player.animator.GetComponent<WarheartHands>();
        if (!hands) hands = Undo.AddComponent<WarheartHands>(player.animator.gameObject);
        Set(console, "hands", hands);
        foreach (var part in player.GetComponentsInChildren<Transform>(true))
            if (part.name == "Sword") Set(console, "sword", part.gameObject);
        var machine = console.GetComponentInParent<WarheartController>();
        Set(machine, "interaction", console);
        if (player.groundMask.value == 0)
        {
            Undo.RecordObject(player, "Set Ground Mask");
            player.groundMask = LayerMask.GetMask("Ground");
            PrefabUtility.RecordPrefabInstancePropertyModifications(player);
        }
    }

    public static void ExportPackage()
    {
        Directory.CreateDirectory("Exports");
        var roots=new[]{"Assets/Scripts/Interactions/Warheart","Assets/ImportedAssets/Warheart","Assets/Prefabs/Warheart","Assets/Animators/Warheart","Assets/Scenes/Warheart"};
        var paths=new System.Collections.Generic.List<string>();
        foreach(var root in roots)foreach(var guid in AssetDatabase.FindAssets("",new[]{root})){
            var path=AssetDatabase.GUIDToAssetPath(guid);if(!AssetDatabase.IsValidFolder(path))paths.Add(path);
        }
        // Existing Kingrush player, input, interface, UI and settings are intentionally excluded.
        AssetDatabase.ExportPackage(paths.ToArray(),"Exports/Warheart_Kingrush.unitypackage",ExportPackageOptions.Default);
        File.WriteAllLines("Exports/Warheart-package-files.txt",paths);
    }
}
