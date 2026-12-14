using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Text;

[InitializeOnLoad]
public static class StormEngineTransferSmokeTest
{
    static StormEngine e; static int index,phase; static float mark; static double deadline; static StringBuilder log;
    static StormEngineTarget target; static StormElectricBall ball; static int beforeDamage;
    static InteractionController shared; static GameObject prompt; static bool cancelledOnce;
    static Vector3 leftStart, rightStart;
    static float pushStarted, footMotion;
    static bool sampledFeet;
    static int capturedFrames;
    static Vector3 walkStart;
    static Vector3 expectedWalk, beforeTurn;
    static int directionIndex;
    static readonly Key[] directions = { Key.W, Key.S, Key.A, Key.D };
    static StormEngineTransferSmokeTest() { EditorApplication.playModeStateChanged += state => { if(state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("StormTransferSmoke",false)) Begin(); }; }
    public static void Run() {
        EditorSceneManager.OpenScene("Assets/Scenes/StormEngine/StormEngineDemo.unity");
        SessionState.SetBool("StormTransferSmoke",true);EditorApplication.isPlaying=true;
    }
    static void Begin() {
        if(!EditorApplication.isPlaying)return;log=new StringBuilder();Note("RUNNING Kingrush integration smoke test");index=phase=0;e=null;target=null;cancelledOnce=false;Application.runInBackground=true;Time.timeScale=1;EditorApplication.isPaused=false;deadline=EditorApplication.timeSinceStartup+180;EditorApplication.update+=Tick;
    }
    static void Note(string s){log.AppendLine(s);File.WriteAllText("StormEngine-transfer-playcheck.txt",log.ToString());}
    static void Check(bool ok,string s){if(!ok)throw new Exception(s);Note("PASS "+s);}
    static void Finish(bool ok,string detail){SessionState.SetBool("StormTransferSmoke",false);EditorApplication.update-=Tick;Note((ok?"PASS ":"FAIL ")+detail);EditorApplication.Exit(ok?0:1);}
    static Vector3 FootPosition(HumanBodyBones bone) => e.movement.transform.InverseTransformPoint(e.animator.GetBoneTransform(bone).position);
    static void BeginFootCheck() { pushStarted=Time.time;footMotion=0;sampledFeet=false;capturedFrames=0; }
    static void SampleFeet(StormCrystal crystal) {
        float elapsed=Time.time-pushStarted;
        if(!crystal.IsMoving || elapsed<.15f || elapsed>crystal.slideTime-.05f)return;
        var left=FootPosition(HumanBodyBones.LeftFoot);var right=FootPosition(HumanBodyBones.RightFoot);
        if(!sampledFeet){leftStart=left;rightStart=right;sampledFeet=true;}
        footMotion=Mathf.Max(footMotion,Vector3.Distance(left,leftStart)+Vector3.Distance(right,rightStart));
        if(index==0 && crystal.CompletedStages==1 && capturedFrames<3 && elapsed>=.2f+capturedFrames*.2f)CapturePushFrame(capturedFrames++);
    }
    static void CapturePushFrame(int frame) {
        var go=new GameObject("Push animation inspection camera");var camera=go.AddComponent<Camera>();
        var player=e.movement.transform;camera.fieldOfView=45;
        camera.transform.position=player.position+player.right*3-player.forward*2+Vector3.up*1.5f;
        camera.transform.LookAt(player.position+Vector3.up*.9f);
        var image=new Texture2D(960,720,TextureFormat.RGB24,false);var target=new RenderTexture(960,720,24);
        var old=RenderTexture.active;
        try {camera.targetTexture=target;camera.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,960,720),0,0);image.Apply();File.WriteAllBytes("StormEngine-push-frame-"+frame+".png",image.EncodeToPNG());}
        finally {RenderTexture.active=old;camera.targetTexture=null;UnityEngine.Object.Destroy(target);UnityEngine.Object.Destroy(image);UnityEngine.Object.Destroy(go);}
    }
    static void PressE() {
        var keyboard = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
        InputSystem.Update();
        shared.Update();
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        InputSystem.Update();
    }
    static void QueueKey(Key key) => InputSystem.QueueStateEvent(Keyboard.current ?? InputSystem.AddDevice<Keyboard>(), new KeyboardState(key));
    static void ReleaseKeys() => InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
    static Vector3 Flat(Vector3 direction) { direction.y=0;return direction.normalized; }
    static void BeginDirectionCheck() {
        walkStart=e.movement.transform.position;
        var camera=Camera.main.transform;
        expectedWalk=directionIndex==0?Flat(camera.forward):directionIndex==1?-Flat(camera.forward):directionIndex==2?-Flat(camera.right):Flat(camera.right);
        QueueKey(directions[directionIndex]);mark=Time.time;phase=8;
    }
    static void CheckThirdPersonCamera() {
        var follow=UnityEngine.Object.FindAnyObjectByType<CameraMovement>();
        Check(follow && follow.playerBody==e.movement.transform && follow.cameraPivot && e.look && e.look.playerBody==e.movement.transform,"Existing third-person follow and mouse-look rig connected");
        Check(UnityEngine.Object.FindObjectsByType<Camera>().Count(c=>c.enabled)==1,"Single active gameplay camera");
        Check(Vector3.Dot(Flat(Camera.main.transform.forward),Flat(e.movement.transform.forward))>.99f && Vector3.Dot(Camera.main.transform.position-follow.cameraPivot.position,e.movement.transform.forward)<-1f,"Camera sits behind and faces the same way as the soldier");
    }
    static void BeginNormalMovementCheck() {
        Check(e.movement.groundMask.value != 0 && e.animator.GetBool("IsGrounded"), "Demo player detects the platform as ground");
        var ground=GameObject.Find("Demo Ground");
        e.capsule.enabled=false;
        e.movement.transform.SetPositionAndRotation(ground.transform.position+Vector3.right*12+Vector3.up*.1f,Quaternion.identity);
        e.capsule.enabled=true;
        mark=Time.time;phase=7;
    }
    static void CheckSharedTowerInteraction() {
        shared = e.interactor;
        Check(shared && shared.enabled, "Existing shared InteractionController bound");
        var ui = UnityEngine.Object.FindAnyObjectByType<PlayerHealthUI>();
        prompt = ui.transform.Find("InteractionPrompt").gameObject;
        Check(prompt.GetComponentInParent<Canvas>() == ui.GetComponent<Canvas>(), "Generic prompt shares the health Canvas");
        Check(e.timingPanel.GetComponentInParent<Canvas>() != ui.GetComponent<Canvas>(), "Puzzle timing UI remains separate");
        var tower = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Tower/TowerPlacementSlot.prefab"));
        e.capsule.enabled = false;
        e.movement.transform.SetPositionAndRotation(new Vector3(1000, 10, 1000), Quaternion.identity);
        e.capsule.enabled = true;
        tower.transform.position = e.movement.transform.position + Vector3.forward * 4.5f;
        Physics.SyncTransforms();
        var slot = tower.GetComponent<TowerPlacementSlot>();
        shared.Update();
        Check(prompt.activeSelf && prompt.GetComponent<TMP_Text>().text == ((IInteractable)slot).InteractMessage, "Tower uses shared prompt and existing interface");
        PressE();
        Check(slot.IsTowerPlaced && slot.PlacedTower, "Existing tower placement still responds to E");
        UnityEngine.Object.Destroy(slot.PlacedTower);
        UnityEngine.Object.Destroy(tower);
    }
    static void PlaceAndBegin() {
        var c=e.core.crystals[index];var rear=c.pushPosition.position-c.StartPosition;rear.y=0;bool found=false;
        foreach(float angle in new[]{180f,150f,210f,120f,240f,90f,270f}) { if(found)break;foreach(float radius in new[]{1.1f,1.4f,1.7f,2f,2.3f}) {
            var candidate=c.transform.position+Quaternion.AngleAxis(angle,Vector3.up)*rear.normalized*radius;NavMeshHit start;
            if(!NavMesh.SamplePosition(candidate,out start,1f,NavMesh.AllAreas)){ if(index==1)Note("TRACE no nav sample near "+candidate); continue;}
            var facing = c.transform.position-start.position; facing.y=0;
            e.capsule.enabled=false;e.movement.transform.SetPositionAndRotation(start.position+Vector3.up*.12f,Quaternion.LookRotation(facing));e.capsule.enabled=true;
            Physics.SyncTransforms();
            RaycastHit hit;
            if (!Physics.Raycast(e.movement.transform.position+Vector3.up,e.movement.transform.forward,out hit,5f)) continue;
            var interactable=hit.collider.GetComponent<StormCrystalInteraction>();
            if(!interactable || interactable.crystal!=c || !interactable.CanInteract())continue;
            shared.Update();
            Check(prompt.activeSelf && prompt.GetComponent<TMP_Text>().text==interactable.InteractMessage,"Crystal displays generic interaction prompt");
            PressE();
            if(!e.CurrentCrystal)continue;found=true;break;
        }}
        if(!found)Note("TRACE destination="+c.pushPosition.position+" ground="+GameObject.Find("Demo Ground").transform.position);Check(found,"Approach route accepted for "+c.name);mark=Time.time;phase=1;
    }

    static void Tick() {try {
        EditorApplication.QueuePlayerLoopUpdate();if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Timed out in phase "+phase);
        if(!e){e=UnityEngine.Object.FindAnyObjectByType<StormEngine>();if(!e){ if(EditorApplication.timeSinceStartup>deadline-170) throw new Exception("Installer did not bind the existing player"); return;}foreach(var enemy in UnityEngine.Object.FindObjectsByType<StormEngineDemoEnemy>())UnityEngine.Object.Destroy(enemy.gameObject);mark=Time.time;return;}
        var c=e.core.crystals[Mathf.Min(index,2)];
        if(phase==0){if(Time.time-mark<.8f)return;Check(e.animator.isHuman,"Kingrush player supports push IK");Check(e.targetChangeInterval==1.5f&&e.targetZoneSize==40f,"1.5-second, 40-degree timing retained");BeginNormalMovementCheck();return;}
        if(phase==7){if(Time.time-mark<.6f)return;Check(e.animator.GetBool("IsGrounded")&&e.animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Locomotion"),"Normal idle uses locomotion instead of the airborne pose");CheckThirdPersonCamera();beforeTurn=e.movement.transform.forward;var mouse=Mouse.current??InputSystem.AddDevice<Mouse>();InputSystem.QueueDeltaStateEvent(mouse.delta,new Vector2(160,0));mark=Time.time;phase=11;return;}
        if(phase==11){if(Time.time-mark<.2f)return;Check(Vector3.Angle(beforeTurn,e.movement.transform.forward)>5f,"Mouse turns the soldier and camera together");CheckThirdPersonCamera();directionIndex=0;BeginDirectionCheck();return;}
        if(phase==8){if(Time.time-mark<.35f)return;var travel=e.movement.transform.position-walkStart;Check(travel.magnitude>.5f&&Vector3.Dot(Flat(travel),expectedWalk)>.98f&&Mathf.Abs(e.animator.GetFloat("Speed"))>.5f&&e.animator.GetBool("IsGrounded"),directions[directionIndex]+" movement matches the third-person view");if(++directionIndex<directions.Length){BeginDirectionCheck();return;}QueueKey(Key.Space);mark=Time.time;phase=9;return;}
        if(phase==9){if(Time.time-mark<.2f)return;ReleaseKeys();Check(!e.animator.GetBool("IsGrounded"),"Jump still enters the airborne animation");phase=10;return;}
        if(phase==10){if(Time.time-mark<1.9f)return;Check(e.animator.GetBool("IsGrounded")&&e.animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Locomotion"),"Landing returns to normal locomotion");CheckSharedTowerInteraction();PlaceAndBegin();return;}
        if(phase==1){if(!e.CurrentCrystal)throw new Exception("Rear walk cancelled before holding "+c.name);if(!e.IsTiming)return;Check(!e.movement.enabled&&!e.capsule.enabled&&!shared.enabled&&!e.look.enabled&&!prompt.activeSelf,"Player and shared E input paused; prompt hidden while holding");if(!cancelledOnce){cancelledOnce=true;e.CancelInteraction();phase=6;return;}if(index==0&&c.CompletedStages==0){e.pointerAngle=e.targetAngle+180;Check(!e.TryTimingInput()&&c.CompletedStages==0,"A miss retains progress");}e.pointerAngle=e.targetAngle;Check(e.TryTimingInput(),"Successful push "+c.name+" stage "+c.CompletedStages);BeginFootCheck();phase=2;return;}
        if(phase==6){if(e.CurrentCrystal)return;Check(e.movement.enabled&&e.capsule.enabled&&shared.enabled&&e.look.enabled,"Cancel restores movement and shared interaction");PlaceAndBegin();return;}
        if(phase==2){SampleFeet(c);if(c.IsMoving || (c.IsComplete && e.CurrentCrystal))return;Check(sampledFeet&&footMotion>.03f,"Feet move relative to the player during push ("+footMotion.ToString("F3")+" m)");if(!c.IsComplete){phase=1;return;}if(e.CurrentCrystal)return;Check(e.movement.enabled&&e.capsule.enabled&&shared.enabled&&e.look.enabled,"Controls and shared interaction restored after "+c.name);Check(c.GetComponent<StormCrystalShooter>().IsLit,"Completed crystal lit and firing");index++;if(index<3){PlaceAndBegin();return;}Check(e.core.IsActive&&e.core.beam.enabled&&e.core.fragments.All(f=>f.enabled),"Core, beam and all fragments activated");mark=Time.time;phase=3;return;}
        if(phase==3){if(Time.time-mark<.4f)return;var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name="Isolated guided-ball target";go.transform.position=new Vector3(1000,10,1000);var hp=go.AddComponent<Health>();hp.maxHealth=20;hp.destroyOnDeath=false;target=go.AddComponent<StormEngineTarget>();mark=Time.time;phase=4;return;}
        if(phase==4){if(Time.time-mark<.2f)return;beforeDamage=target.health.currentHealth;target.Damaged(1.5f);target.Damaged(1.5f);Check(target.health.currentHealth==beforeDamage-3,"Fractional damage preserved through integer Health API");beforeDamage=target.health.currentHealth;var shooter=e.core.crystals[0].GetComponent<StormCrystalShooter>();var old=target.transform.position;target.transform.position=shooter.transform.position+Vector3.up*2;Check(shooter.FindTarget()==target,"Nearest marked living Kingrush enemy acquired");target.transform.position=old;ball=UnityEngine.Object.Instantiate(shooter.ballPrefab,new Vector3(999,10,990),Quaternion.identity);ball.launcher=shooter;ball.target=target;ball.source=e.core.transform.root;mark=Time.time;phase=5;return;}
        if(phase==5){if(Time.time-mark<.1f)return;if(ball&&target.health.currentHealth==beforeDamage)return;Check(target.health.currentHealth<beforeDamage,"Guided ball turns, reaches enemy and applies damage");Finish(true,"ALL KINGRUSH STORM ENGINE GAMEPLAY CHECKS COMPLETE");}
    } catch(Exception ex){Finish(false,ex.ToString());}}
}
