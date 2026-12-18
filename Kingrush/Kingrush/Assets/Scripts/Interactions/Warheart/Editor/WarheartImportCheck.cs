using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Reflection;
using System.Collections.Generic;

[InitializeOnLoad]
public static class WarheartImportCheck
{
    static WarheartController machine;static WarheartInteraction interaction;static WarheartControls controls;
    static PlayerMovement player;static InteractionController shared;static Animator actor;
    static Health hp,enemy,ally;static WarheartBottle bottle;
    static RuntimeAnimatorController originalAnimator;static float originalRadius;
    static InputSettings originalInput;
    static Transform rail,center,gap,cover,outer,button,lever;static Vector3 buttonRest,coverStart;
    static Quaternion leverRest;static float mark,nextTap,previousEnergy,greenBefore;
    static int phase;static bool sampled,drain;static string log;static double deadline;
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static WarheartImportCheck()
    {
        EditorApplication.playModeStateChanged+=state=>{
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("WarheartImportCheck",false)){
                originalInput=InputSystem.settings;InputSystem.settings=Object.Instantiate(originalInput);
                InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                Time.captureFramerate=30;Time.timeScale=1;EditorApplication.isPaused=false;Random.InitState(73);Application.runInBackground=true;
                phase=0;log="";deadline=EditorApplication.timeSinceStartup+240;EditorApplication.update+=Tick;
            }
            if(state==PlayModeStateChange.EnteredEditMode&&SessionState.GetBool("WarheartExportAfterCheck",false)){
                SessionState.SetBool("WarheartExportAfterCheck",false);
                try{AssetDatabase.Refresh();WarheartImportSetup.ExportPackage();EditorApplication.Exit(0);}
                catch(System.Exception error){File.AppendAllText("Warheart-import-check.txt","\nFAIL export "+error);EditorApplication.Exit(1);}
            }
        };
    }
    public static void Run()
    {
        EditorSceneManager.OpenScene(WarheartImportSetup.ScenePath);
        SessionState.SetBool("WarheartImportCheck",true);EditorApplication.isPlaying=true;
    }
    static object Read(object target,string field)=>target.GetType().GetField(field,Flags).GetValue(target);
    static float Low=>(float)Read(machine,"targetLow");static float High=>(float)Read(machine,"targetHigh");
    static bool Busy=>(bool)Read(controls,"busy");
    static void Check(bool ok,string text){if(!ok)throw new System.Exception(text);log+="PASS "+text+"\n";File.WriteAllText("Warheart-import-check.txt",log);}
    static void Next(int step){phase=step;mark=Time.time;sampled=false;Release();}
    static void Keys(params Key[] keys){InputSystem.QueueStateEvent(Keyboard.current??InputSystem.AddDevice<Keyboard>(),new KeyboardState(keys));InputSystem.Update();}
    static void Release(){Keys();}
    static void Enter(){Release();Keys(Key.E);shared.Update();Release();}
    static void Align(){outer.RotateAround(rail.position,rail.forward,Vector3.SignedAngle(cover.position-rail.position,gap.position-center.position,rail.forward));}
    static void Finish(bool ok,string text)
    {
        SessionState.SetBool("WarheartImportCheck",false);EditorApplication.update-=Tick;
        File.WriteAllText("Warheart-import-check.txt",log+(ok?"PASS ":"FAIL ")+text);
        Time.captureFramerate=0;
        if(originalInput)InputSystem.settings=originalInput;
        if(!ok){EditorApplication.Exit(1);return;}
        EditorApplication.Exit(0);
    }
    static void Tick()
    {
        try {
            EditorApplication.isPaused=false;Time.timeScale=1;
            EditorApplication.QueuePlayerLoopUpdate();InputSystem.Update();
            if(EditorApplication.timeSinceStartup>deadline)throw new System.Exception("Timeout at phase "+phase);
            if(phase==0){
                machine=Object.FindAnyObjectByType<WarheartController>();interaction=Object.FindAnyObjectByType<WarheartInteraction>();controls=machine.GetComponent<WarheartControls>();
                player=Object.FindAnyObjectByType<PlayerMovement>();shared=player.GetComponent<InteractionController>();actor=player.animator;hp=player.GetComponent<Health>();bottle=Object.FindAnyObjectByType<WarheartBottle>();
                rail=(Transform)Read(machine,"railCenter");center=(Transform)Read(machine,"ringCenter");gap=(Transform)Read(machine,"gap");cover=(Transform)Read(machine,"cover");outer=(Transform)Read(machine,"outerShutter");
                button=(Transform)Read(controls,"button");lever=(Transform)Read(controls,"pump");buttonRest=button.position;leverRest=lever.rotation;
                var nearbyStorm=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/StormEngine/StormEngine.prefab"));nearbyStorm.transform.position=Vector3.right*30;
                Check(typeof(IInteractable).IsAssignableFrom(typeof(WarheartInteraction)),"Warheart implements the team's existing global IInteractable");
                Check(shared!=null,"Existing global InteractionController drives the console");
                foreach(var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())foreach(var part in root.GetComponentsInChildren<Transform>(true))
                    if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(part.gameObject)>0)throw new System.Exception("Missing script: "+part.name);
                Check(true,"Imported scene and world prefab have no missing components");Next(1);return;
            }
            if(phase==1){
                if(Time.time-mark<.8f)return;
                Check(Physics.CheckSphere(player.ground.position,player.distanceToGround,player.groundMask),"Runtime player detects the Ground floor");
                Check(actor.GetBool("IsGrounded"),"Normal Animator receives grounded state without forcing it");
                Check(actor.GetComponents<WarheartHands>().Length==1,"One hand component is already assigned before interaction");
                originalAnimator=actor.runtimeAnimatorController;originalRadius=player.GetComponent<CharacterController>().radius;
                Check(actor.GetLayerIndex("Warheart")>=0,"Player has the saved Warheart layer before interaction");
                Check(Mathf.Abs(originalRadius-.5f)<.001f,"Shared player prefab radius is unchanged");
                Physics.SyncTransforms();Check(Physics.Raycast(player.transform.position+Vector3.up,player.transform.forward,out var hit,5)&&hit.collider.GetComponent<IInteractable>()==interaction,"Shared raycast detects Warheart's console");
                shared.Update();var prompt=(GameObject)Read(shared,"_interactionUI");
                Check(prompt.activeSelf&&prompt.GetComponentInChildren<TMPro.TMP_Text>().text.Contains("lever"),"Existing general Canvas prompt shows the Warheart message");
                Enter();Next(2);return;
            }
            if(phase==2){
                if(!interaction.Operating)return;
                if(!sampled&&(float)Read(controls,"actionTime")>.25f){
                    sampled=true;
                    Check(actor.runtimeAnimatorController==originalAnimator&&actor.GetLayerIndex("Warheart")>=0,"Warheart keeps the same prepared Animator throughout interaction");
                    Check(!player.enabled&&!shared.enabled&&!player.GetComponent<PlayerAttack>().enabled,"Movement, combat and shared interaction pause while operating");
                    Check(Mathf.Abs(player.GetComponent<CharacterController>().radius-.3f)<.001f,"Temporary operating clearance matches the original demo");
                    Check(actor.GetCurrentAnimatorStateInfo(actor.GetLayerIndex("Warheart")).IsName("Warheart.Pull")&&Quaternion.Angle(lever.rotation,leverRest)>8,"E plays the original lever animation and physical motion");
                    Check(Vector3.Distance(actor.GetBoneTransform(HumanBodyBones.LeftHand).position,((Transform)Read(interaction,"leverGrip")).position)<.12f,"Shared player's left hand reaches the unchanged lever");
                }
                if(Busy)return;
                Check(machine.Energy==0,"Entry does not change energy mechanics");Keys(Key.E);Next(3);Keys(Key.E);return;
            }
            if(phase==3){
                if(Time.time-mark<.2f)return;Release();
                Check(!interaction.Operating&&player.enabled&&shared.enabled,"E exit restores normal shared controls");
                Check(actor.runtimeAnimatorController==originalAnimator&&Mathf.Abs(player.GetComponent<CharacterController>().radius-originalRadius)<.001f,"Exit restores the exact previous Animator and capsule radius");
                Check(actor.GetLayerIndex("Storm Engine Push")>=0,"Existing Storm animation layer remains available");Enter();Next(4);return;
            }
            if(phase==4){
                if(!interaction.Operating||Busy)return;Align();Keys(Key.J);Next(5);Keys(Key.J);return;
            }
            if(phase==5){
                Align();
                if(!sampled&&(float)Read(controls,"actionTime")>.09f){
                    sampled=true;Check(actor.GetCurrentAnimatorStateInfo(actor.GetLayerIndex("Warheart")).IsName("Warheart.Button")&&button.position.y<buttonRest.y-.005f,"J retains the original button animation and depression");
                    Check(Vector3.Distance(actor.GetBoneTransform(HumanBodyBones.RightHand).position,((Transform)Read(interaction,"buttonTop")).position)<.12f,"Shared player's right hand reaches the unchanged button");
                }
                if(Time.time-mark<.45f)return;Release();Check(machine.Energy>7.9f&&machine.Energy<=8,"Held J adds exactly one eight-unit charge");
                float before=machine.Energy;
                for(int i=0;i<3;i++){Keys(Key.J);controls.SendMessage("Update");Release();}
                Check(machine.Energy==before+24,"Rapid J presses retain the original immediate charging behaviour");Next(6);return;
            }
            if(phase==6){
                Align();if(Busy)return;coverStart=cover.position;Keys(Key.A);Next(7);Keys(Key.A);return;
            }
            if(phase==7){
                if(Time.time-mark<.2f)return;Release();Check(Vector3.SignedAngle(coverStart-rail.position,cover.position-rail.position,rail.forward)>5,"A still turns the arc anticlockwise");
                coverStart=cover.position;Keys(Key.D);Next(8);Keys(Key.D);return;
            }
            if(phase==8){
                if(Time.time-mark<.2f)return;Release();Check(Vector3.SignedAngle(coverStart-rail.position,cover.position-rail.position,rail.forward)<-5,"D still turns the arc clockwise");
                Align();previousEnergy=machine.Energy;Next(9);return;
            }
            if(phase==9){
                Align();if(Time.time-mark<.2f)return;Check(machine.Energy>previousEnergy-.1f,"Covering the gap still preserves energy");
                outer.RotateAround(rail.position,rail.forward,180);previousEnergy=machine.Energy;Next(10);return;
            }
            if(phase==10){
                if(Time.time-mark<.2f)return;var visual=machine.GetComponent<WarheartCore>();
                Check(machine.Energy<previousEnergy-1&&((ParticleSystem)Read(visual,"leak")).isEmitting,"Charged uncovered gap retains its leakage effect");
                enemy=new GameObject("Test global enemy health").AddComponent<Health>();enemy.transform.position=Vector3.right;enemy.tag="Enemy";enemy.gameObject.AddComponent<CapsuleCollider>();
                ally=new GameObject("Test global ally health").AddComponent<Health>();ally.transform.position=Vector3.left;ally.tag="Ally";ally.gameObject.AddComponent<CapsuleCollider>();Next(11);return;
            }
            if(phase==11){
                if(Time.time-mark<.1f)return;Physics.SyncTransforms();int before=hp.currentHealth;
                for(int i=0;i<14&&hp.currentHealth==before;i++)machine.Pump();
                Check(hp.currentHealth==before-25&&enemy.currentHealth==75&&ally.currentHealth==75&&machine.Energy==0,"Overcharge damages the team's real Health components once and resets");
                hp.destroyOnDeath=false;hp.TakeDamage(hp.currentHealth);Next(12);return;
            }
            if(phase==12){
                if(Time.time-mark<.2f)return;
                Check(!interaction.Operating&&shared.enabled&&actor.runtimeAnimatorController==originalAnimator,"Death safely restores the team's interaction and Animator");
                typeof(Health).GetField("<currentHealth>k__BackingField",Flags).SetValue(hp,hp.maxHealth);player.enabled=true;player.GetComponent<PlayerAttack>().enabled=true;
                Enter();Next(13);return;
            }
            if(phase==13){
                if(!interaction.Operating||Busy)return;greenBefore=Low;Next(14);return;
            }
            if(phase==14){
                if(Time.time-mark<3.2f)return;Check(Low!=greenBefore,"Green zone retains its three-second moving timing");Next(15);nextTap=0;return;
            }
            if(phase==15){
                if(machine.Activated){Next(16);return;}
                if(machine.Energy>High)drain=true;if(machine.Energy<=Low+8)drain=false;
                var keys=new List<Key>();float angle=Vector3.SignedAngle(cover.position-rail.position,gap.position-center.position,rail.forward);
                if(drain)angle=Mathf.DeltaAngle(0,angle+180);
                if(angle>4)keys.Add(Key.A);else if(angle< -4)keys.Add(Key.D);
                if(!drain&&machine.Energy<Low+6&&Time.time>=nextTap){keys.Add(Key.J);nextTap=Time.time+.3f;}
                Keys(keys.ToArray());return;
            }
            if(phase==16){
                if(Time.time-mark<.3f)return;
                Check(bottle.Full&&bottle.StoredSeconds>=5&&machine.Activated,"Original five-second bottle absorption completes through the existing controls");
                Check(player.enabled&&shared.enabled&&actor.runtimeAnimatorController==originalAnimator,"Completion restores the player's previous controller and interaction");
                Check(Mathf.Abs(player.GetComponent<CharacterController>().radius-originalRadius)<.001f,"Completion restores original capsule clearance");
                Finish(true,"ALL KINGRUSH WARHEART IMPORT CHECKS COMPLETE");
            }
        }catch(System.Exception error){Finish(false,error.ToString());}
    }
}
