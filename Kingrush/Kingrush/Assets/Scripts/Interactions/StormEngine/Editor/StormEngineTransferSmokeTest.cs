using UnityEngine;
using UnityEngine.AI;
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
    static StormEngineTransferSmokeTest() { EditorApplication.playModeStateChanged += state => { if(state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("StormTransferSmoke",false)) Begin(); }; }
    public static void Run() {
        EditorSceneManager.OpenScene("Assets/Scenes/StormEngine/StormEngineDemo.unity");
        SessionState.SetBool("StormTransferSmoke",true);EditorApplication.isPlaying=true;
    }
    static void Begin() {
        if(!EditorApplication.isPlaying)return;log=new StringBuilder();Note("RUNNING Kingrush integration smoke test");index=phase=0;e=null;target=null;Application.runInBackground=true;Time.timeScale=1;EditorApplication.isPaused=false;deadline=EditorApplication.timeSinceStartup+180;EditorApplication.update+=Tick;
    }
    static void Note(string s){log.AppendLine(s);File.WriteAllText("StormEngine-transfer-playcheck.txt",log.ToString());}
    static void Check(bool ok,string s){if(!ok)throw new Exception(s);Note("PASS "+s);}
    static void Finish(bool ok,string detail){SessionState.SetBool("StormTransferSmoke",false);EditorApplication.update-=Tick;Note((ok?"PASS ":"FAIL ")+detail);EditorApplication.Exit(ok?0:1);}
    static void PlaceAndBegin() {
        var c=e.core.crystals[index];var rear=c.pushPosition.position-c.StartPosition;rear.y=0;bool found=false;
        foreach(float angle in new[]{180f,150f,210f,120f,240f,90f,270f}) { if(found)break;foreach(float radius in new[]{1.1f,1.4f,1.7f,2f,2.3f}) {
            var candidate=c.transform.position+Quaternion.AngleAxis(angle,Vector3.up)*rear.normalized*radius;NavMeshHit start;
            if(!NavMesh.SamplePosition(candidate,out start,1f,NavMesh.AllAreas)){ if(index==1)Note("TRACE no nav sample near "+candidate); continue;}
            e.capsule.enabled=false;e.movement.transform.SetPositionAndRotation(start.position+Vector3.up*.12f,c.pushPosition.rotation);e.capsule.enabled=true;
            if(!e.BeginInteraction(c)){ if(index==1)Note("TRACE rejected at "+e.movement.transform.position+" distance="+Vector3.Distance(e.movement.transform.position,c.transform.position)+" move="+e.movement.enabled+" hp="+(e.health?e.health.currentHealth:100)+" attack="+(e.combat&&e.combat.attackArea.activeSelf)); continue;}found=true;break;
        }}
        if(!found)Note("TRACE destination="+c.pushPosition.position+" ground="+GameObject.Find("Demo Ground").transform.position);Check(found,"Approach route accepted for "+c.name);mark=Time.time;phase=1;
    }

    static void Tick() {try {
        EditorApplication.QueuePlayerLoopUpdate();if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Timed out in phase "+phase);
        if(!e){e=UnityEngine.Object.FindAnyObjectByType<StormEngine>();if(!e){ if(EditorApplication.timeSinceStartup>deadline-170) throw new Exception("Installer did not bind the existing player"); return;}foreach(var enemy in UnityEngine.Object.FindObjectsByType<StormEngineDemoEnemy>())UnityEngine.Object.Destroy(enemy.gameObject);mark=Time.time;return;}
        var c=e.core.crystals[Mathf.Min(index,2)];
        if(phase==0){if(Time.time-mark<.3f)return;Check(e.animator.isHuman,"Kingrush player supports push IK");Check(e.targetChangeInterval==1.5f&&e.targetZoneSize==40f,"1.5-second, 40-degree timing retained");PlaceAndBegin();return;}
        if(phase==1){if(!e.CurrentCrystal)throw new Exception("Rear walk cancelled before holding "+c.name);if(!e.IsTiming)return;Check(!e.movement.enabled&&!e.capsule.enabled,"Kingrush controls locked while holding");if(index==0&&c.CompletedStages==0){e.pointerAngle=e.targetAngle+180;Check(!e.TryTimingInput()&&c.CompletedStages==0,"A miss retains progress");}e.pointerAngle=e.targetAngle;Check(e.TryTimingInput(),"Successful push "+c.name+" stage "+c.CompletedStages);phase=2;return;}
        if(phase==2){if(c.IsMoving)return;if(!c.IsComplete){phase=1;return;}if(e.CurrentCrystal)return;Check(e.movement.enabled&&e.capsule.enabled,"Controls restored after "+c.name);Check(c.GetComponent<StormCrystalShooter>().IsLit,"Completed crystal lit and firing");index++;if(index<3){PlaceAndBegin();return;}Check(e.core.IsActive&&e.core.beam.enabled&&e.core.fragments.All(f=>f.enabled),"Core, beam and all fragments activated");mark=Time.time;phase=3;return;}
        if(phase==3){if(Time.time-mark<.4f)return;var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name="Isolated guided-ball target";go.transform.position=new Vector3(1000,10,1000);var hp=go.AddComponent<Health>();hp.maxHealth=20;hp.destroyOnDeath=false;target=go.AddComponent<StormEngineTarget>();mark=Time.time;phase=4;return;}
        if(phase==4){if(Time.time-mark<.2f)return;beforeDamage=target.health.currentHealth;target.Damaged(1.5f);target.Damaged(1.5f);Check(target.health.currentHealth==beforeDamage-3,"Fractional damage preserved through integer Health API");beforeDamage=target.health.currentHealth;var shooter=e.core.crystals[0].GetComponent<StormCrystalShooter>();var old=target.transform.position;target.transform.position=shooter.transform.position+Vector3.up*2;Check(shooter.FindTarget()==target,"Nearest marked living Kingrush enemy acquired");target.transform.position=old;ball=UnityEngine.Object.Instantiate(shooter.ballPrefab,new Vector3(999,10,990),Quaternion.identity);ball.launcher=shooter;ball.target=target;ball.source=e.core.transform.root;mark=Time.time;phase=5;return;}
        if(phase==5){if(Time.time-mark<.1f)return;if(ball&&target.health.currentHealth==beforeDamage)return;Check(target.health.currentHealth<beforeDamage,"Guided ball turns, reaches enemy and applies damage");Finish(true,"ALL KINGRUSH STORM ENGINE GAMEPLAY CHECKS COMPLETE");}
    } catch(Exception ex){Finish(false,ex.ToString());}}
}
