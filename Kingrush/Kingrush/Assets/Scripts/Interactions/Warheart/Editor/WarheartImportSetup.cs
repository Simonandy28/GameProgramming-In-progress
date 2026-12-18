using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using WarheartKingdomDemo;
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
    public static void BuildAndTest()
    {
        try {
            var controller=PrepareAnimator("Assets/Animators/StormEngine/KingrushStormEngine.controller",AnimatorPath);
            var root=PrefabUtility.LoadPrefabContents(PrefabPath);
            try {
                var interaction=root.GetComponentInChildren<WarheartInteraction>(true);
                Set(interaction,"interactionAnimator",controller);
                foreach(var part in root.GetComponentsInChildren<Transform>(true))
                    if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(part.gameObject)>0)throw new System.Exception("Missing component: "+part.name);
                foreach(var text in root.GetComponentsInChildren<TMPro.TMP_Text>(true))
                    if(!text.font||!text.fontSharedMaterial)throw new System.Exception("Missing text dependency: "+text.name);
                PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);
            } finally {PrefabUtility.UnloadPrefabContents(root);}
            CreateDemo();AssetDatabase.SaveAssets();
            WarheartImportCheck.Run();
        }catch(System.Exception error){File.WriteAllText("Warheart-import-check.txt","FAIL "+error);Debug.LogException(error);EditorApplication.Exit(1);}
    }
    static void CreateDemo()
    {
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
        var ground=GameObject.CreatePrimitive(PrimitiveType.Plane);ground.name="Demo ground";ground.layer=3;ground.transform.localScale=Vector3.one*4;
        var player=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/PlayerCharacter.prefab"));
        player.name="PlayerCharacter";player.tag="Player";player.transform.SetPositionAndRotation(new Vector3(0,.1f,-4.5f),Quaternion.identity);
        var movement=player.GetComponent<PlayerMovement>();movement.groundMask=1<<3;
        var canvas=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Canvas.prefab"));
        canvas.GetComponent<PlayerHealthUI>().playerHealth=player.GetComponent<Health>();
        var prompt=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/InteractionPrompt.prefab"),canvas.transform);
        prompt.name="InteractionPrompt";prompt.SetActive(true);
        var shared=player.GetComponent<InteractionController>();if(!shared)shared=player.AddComponent<InteractionController>();Set(shared,"_interactionUI",prompt);
        var camera=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/CameraHolder.prefab"));
        var follow=camera.GetComponent<CameraMovement>();follow.playerBody=player.transform;follow.cameraPivot=player.transform.Find("CameraPosition");
        var look=camera.GetComponentInChildren<MouseMovement>();look.playerBody=player.transform;
        camera.transform.SetPositionAndRotation(follow.cameraPivot.position,player.transform.rotation);
        look.transform.localRotation=Quaternion.Euler(15,0,0);look.transform.localPosition=look.transform.localRotation*Vector3.back*look.distance;
        var sun=new GameObject("Demo sun").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.5f;sun.transform.rotation=Quaternion.Euler(45,-30,0);RenderSettings.ambientLight=Color.gray;
        Directory.CreateDirectory("Assets/Scenes/Warheart");EditorSceneManager.SaveScene(scene,ScenePath);
    }
    [MenuItem("Tools/Warheart/Open Kingrush demo")]
    public static void OpenDemo()
    {
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.OpenScene(ScenePath);
    }
    [MenuItem("Tools/Warheart/Prepare selected player's Animator")]
    public static void PrepareSelectedPlayer()
    {
        var player=Selection.activeGameObject?Selection.activeGameObject.GetComponentInParent<PlayerMovement>():null;
        var console=Object.FindAnyObjectByType<WarheartInteraction>();
        if(!player||!player.animator||!console){Debug.LogWarning("Select the existing player and place the Warheart prefab in the scene first.");return;}
        string source=AssetDatabase.GetAssetPath(player.animator.runtimeAnimatorController);
        string path=AssetDatabase.GenerateUniqueAssetPath("Assets/Animators/Warheart/PlayerWarheart.controller");
        var controller=PrepareAnimator(source,path);Set(console,"interactionAnimator",controller);
        EditorSceneManager.MarkSceneDirty(console.gameObject.scene);AssetDatabase.SaveAssets();
        Debug.Log("Prepared a separate controller for this Warheart. The player's controller asset is unchanged.");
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
