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
    static AnimationClip Clip(string file, string name) => AssetDatabase.LoadAllAssetsAtPath("Assets/Animators/StormEngine/Clips/"+file+".fbx").OfType<AnimationClip>().First(c=>c.name==name);
    static Transform Child(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).First(t=>t.name==name);
    [MenuItem("Tools/Storm Engine/Build and verify transferred assets")]
    public static void Build() {
        try {
            SeparatePrompt();
            if (!File.Exists(Controller) && !AssetDatabase.CopyAsset("Assets/Animators/PlayerAnimator.controller", Controller)) throw new Exception("Cannot make a separate Storm Engine animator");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Controller);
            if (!controller.layers.Any(l=>l.name=="Storm Engine Push")) {
                var machine = new AnimatorStateMachine {name="Storm Engine Push"};
                AssetDatabase.AddObjectToAsset(machine, controller);
                var inactive = machine.AddState("Inactive"); machine.defaultState=inactive;
                var connect = machine.AddState("Connect"); connect.motion=Clip("PushSequence","StormConnect");
                var push = machine.AddState("Push"); push.motion=Clip("PushLoop","StormPush");
                var hold = machine.AddState("Hold"); hold.motion=push.motion; hold.speed=0;
                controller.AddLayer(new AnimatorControllerLayer {name="Storm Engine Push",stateMachine=machine,defaultWeight=0,iKPass=true,blendingMode=AnimatorLayerBlendingMode.Override});
                EditorUtility.SetDirty(controller);
            }
            var root=PrefabUtility.LoadPrefabContents(Prefab);
            try {
                var install=root.GetComponent<StormEngineInstaller>();if(!install)install=root.AddComponent<StormEngineInstaller>();
                install.core=root.GetComponentInChildren<StormEngineCore>();install.interactionController=controller;
                install.timingPanel=Child(root.transform,"Timing Minigame").gameObject;
                install.pointer=Child(root.transform,"Pointer").GetComponent<RectTransform>();
                install.targetZone=Child(root.transform,"Target Zone").GetComponent<UnityEngine.UI.Image>();
                install.progressText=Child(root.transform,"Progress").GetComponent<TMP_Text>();
                install.feedback=Child(root.transform,"Instructions").GetComponent<TMP_Text>();
                foreach (var crystal in install.core.crystals) {
                    foreach (var collider in crystal.GetComponentsInChildren<Collider>(true)) {
                        var interactable = collider.GetComponent<StormCrystalInteraction>();
                        if (!interactable) interactable = collider.gameObject.AddComponent<StormCrystalInteraction>();
                        interactable.crystal = crystal;
                        interactable.installer = install;
                    }
                }
                foreach(var c in install.core.crystals)if(!c.target||!c.pushPosition||!c.leftHand||!c.rightHand||!c.GetComponent<StormCrystalShooter>().ballPrefab)throw new Exception("Missing crystal reference "+c.name);
                foreach(var t in root.GetComponentsInChildren<Transform>(true))if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0)throw new Exception("Missing script on "+t.name);
                foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))foreach(var material in renderer.sharedMaterials)if(!material||!material.shader)throw new Exception("Missing material/shader on "+renderer.name);
                PrefabUtility.SaveAsPrefabAsset(root,Prefab);
            } finally { PrefabUtility.UnloadPrefabContents(root); }
            CreateDemo();AssetDatabase.SaveAssets();AssetDatabase.Refresh();
            File.WriteAllText("StormEngine-transfer-build.txt","PASS compiled, separate controller created, prefab wired, dependency references checked, demonstration scene and collider NavMesh generated.\n");
            Debug.Log("PASS Storm Engine transfer build complete.");
        } catch(Exception ex) {File.WriteAllText("StormEngine-transfer-build.txt","FAIL "+ex);Debug.LogException(ex);EditorApplication.Exit(1);}
    }
    public static void BuildAndTest() { Build(); EditorApplication.delayCall += StormEngineTransferSmokeTest.Run; }

    static void SeparatePrompt() {
        const string hudPath = "Assets/Prefabs/StormEngine/UI/StormEngineHUD.prefab";
        var hud = PrefabUtility.LoadPrefabContents(hudPath);
        try {
            var oldPrompt = hud.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.name == "Interaction Prompt");
            if (!File.Exists(SharedPrompt)) {
                if (!oldPrompt) throw new Exception("Cannot find the original interaction prompt");
                Directory.CreateDirectory("Assets/Prefabs/UI");
                var copy = UnityEngine.Object.Instantiate(oldPrompt.gameObject);
                copy.name = "InteractionPrompt";
                copy.layer = 5;
                copy.GetComponent<TMP_Text>().text = "Press E to interact";
                copy.SetActive(true);
                PrefabUtility.SaveAsPrefabAsset(copy, SharedPrompt);
                UnityEngine.Object.DestroyImmediate(copy);
            }
            if (oldPrompt) {
                UnityEngine.Object.DestroyImmediate(oldPrompt.gameObject);
                PrefabUtility.SaveAsPrefabAsset(hud, hudPath);
            }
        } finally { PrefabUtility.UnloadPrefabContents(hud); }
    }
    static void CreateDemo() {
        Directory.CreateDirectory("Assets/Scenes/StormEngine");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var geometry=new GameObject("Storm Engine walkable geometry");
        var assembly=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab));assembly.transform.SetParent(geometry.transform,true);
        var core=assembly.GetComponentInChildren<StormEngineCore>();var center=core.platform.bounds.center;
        var ramps=Child(assembly.transform,"AccessRamps").GetComponentsInChildren<MeshCollider>();float floor=core.crystals.Min(c=>c.transform.position.y)-0.5f;
        var ground=GameObject.CreatePrimitive(PrimitiveType.Plane);ground.name="Demo Ground";ground.transform.SetParent(geometry.transform);ground.transform.position=new Vector3(center.x,floor,center.z);ground.transform.localScale=Vector3.one*5;
        Physics.SyncTransforms();
        var surface=geometry.AddComponent<NavMeshSurface>();surface.collectObjects=CollectObjects.Children;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;surface.overrideVoxelSize=true;surface.voxelSize=.06f;surface.BuildNavMesh();
        Directory.CreateDirectory("Assets/ImportedAssets/StormEngine/Navigation/Demo");
        var data=surface.navMeshData;if(!AssetDatabase.Contains(data))AssetDatabase.CreateAsset(data,"Assets/ImportedAssets/StormEngine/Navigation/Demo/StormEngineDemoNavMesh.asset");
        var player=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/PlayerCharacter.prefab"));
        var move=player.GetComponent<PlayerMovement>();if(!move)throw new Exception("Kingrush player has no PlayerMovement");
        // The shared prefab leaves this mask empty; configure only this demo instance.
        int groundLayer = LayerMask.NameToLayer("Ground");
        if (groundLayer < 0) throw new Exception("The demo needs the existing Ground layer");
        move.groundMask = 1 << groundLayer;
        foreach (var collider in geometry.GetComponentsInChildren<Collider>())
            if (!collider.GetComponentInParent<StormCrystal>()) collider.gameObject.layer = groundLayer;
        // Configure scene instances only: the shared player and health Canvas prefabs stay untouched.
        var canvas = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/Canvas.prefab"));
        var originalPrompt = canvas.transform.Find("InteractionUI");
        if (originalPrompt) UnityEngine.Object.DestroyImmediate(originalPrompt.gameObject);
        var prompt = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(SharedPrompt), canvas.transform);
        var health = player.GetComponent<Health>(); if (!health) health = player.AddComponent<Health>();
        canvas.GetComponent<PlayerHealthUI>().playerHealth = health;
        var shared = player.GetComponent<InteractionController>(); if (!shared) shared = player.AddComponent<InteractionController>();
        var settings = new SerializedObject(shared);
        settings.FindProperty("_interactionUI").objectReferenceValue = prompt;
        settings.ApplyModifiedPropertiesWithoutUndo();
        var marker=core.crystals[0].pushPosition;player.transform.SetPositionAndRotation(marker.position,marker.rotation);
        if(!move.animator||!move.animator.isHuman)throw new Exception("The existing player needs a humanoid Animator for the supplied push clips");
        // Use the team's existing third-person rig instead of a fixed overview camera.
        var cameraGO=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/CameraHolder.prefab"));
        var follow=cameraGO.GetComponent<CameraMovement>();
        follow.playerBody=player.transform;follow.cameraPivot=Child(player.transform,"CameraPosition");
        var look=cameraGO.GetComponentInChildren<MouseMovement>();look.playerBody=player.transform;
        cameraGO.transform.SetPositionAndRotation(follow.cameraPivot.position,Quaternion.Euler(0,player.transform.eulerAngles.y,0));
        look.transform.localRotation=Quaternion.Euler(15,0,0);
        look.transform.localPosition=look.transform.localRotation*Vector3.back*look.distance;
        var sun=new GameObject("Demo Sun",typeof(Light));sun.GetComponent<Light>().type=LightType.Directional;sun.GetComponent<Light>().intensity=1.5f;sun.transform.rotation=Quaternion.Euler(45,-25,0);
        RenderSettings.ambientLight=new Color(.65f,.7f,.8f);
        for(int i=0;i<3;i++) {
            var enemy=GameObject.CreatePrimitive(PrimitiveType.Capsule);enemy.name="Demo Enemy "+(i+1);var candidate=center+Quaternion.AngleAxis(i*120,Vector3.up)*Vector3.forward*9;NavMeshHit hit;if(NavMesh.SamplePosition(candidate,out hit,10,NavMesh.AllAreas))enemy.transform.position=hit.position;
            enemy.AddComponent<Health>().maxHealth=12;enemy.AddComponent<StormEngineTarget>();var agent=enemy.AddComponent<NavMeshAgent>();agent.radius=.3f;agent.height=2;agent.baseOffset=1;agent.stoppingDistance=1;agent.speed=2;
            enemy.AddComponent<StormEngineDemoEnemy>();
        }
        EditorSceneManager.SaveScene(scene,"Assets/Scenes/StormEngine/StormEngineDemo.unity");
    }
}
