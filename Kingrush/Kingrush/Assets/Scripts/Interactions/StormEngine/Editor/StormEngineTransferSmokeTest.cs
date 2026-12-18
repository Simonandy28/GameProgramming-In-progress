using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

[InitializeOnLoad]
public static class StormEngineTransferSmokeTest
{
    static PlayerMovement player;
    static InteractionController shared;
    static StormEngineCore core;
    static StormEngine engine;
    static int index, stage;
    static bool cancelled;
    static double deadline;
    static string report;
    static Health guidedHealth;
    static StormElectricBall guidedBall;
    static int beforeHit;

    static StormEngineTransferSmokeTest() { EditorApplication.update += Tick; }
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/StormEngine/StormEngineDemo.unity");
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        SessionState.SetBool("StormUserFix", true);
        SessionState.SetBool("StormDirectTest", true);
        report = "Storm-direct-check.txt";
        File.WriteAllText(report, "RUNNING\n");
        deadline = EditorApplication.timeSinceStartup + 90;
        EditorApplication.isPlaying = true;
    }
    static void Check(bool condition, string text)
    {
        File.AppendAllText(report, (condition ? "PASS " : "FAIL ") + text + "\n");
        if (!condition) throw new Exception(text);
    }
    static void Finish(bool success, string message)
    {
        File.AppendAllText(report, (success ? "PASS " : "FAIL ") + message + "\n");
        SessionState.SetBool("StormDirectTest", false);
        EditorApplication.Exit(success ? 0 : 1);
    }
    static void PressE()
    {
        var keyboard = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
        InputSystem.Update();
        shared.Update();
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        InputSystem.Update();
    }
    static void BeginFromVisibleCrystal()
    {
        var crystal = core.crystals[index];
        var rear = crystal.pushPosition.position - crystal.StartPosition;
        rear.y = 0;
        foreach (float angle in new[] { 180f, 150f, 210f, 120f, 240f, 90f, 270f })
        foreach (float radius in new[] { 1.4f, 1.8f, 2.2f, 2.8f, 3.4f })
        {
            var candidate = crystal.transform.position + Quaternion.AngleAxis(angle, Vector3.up) * rear.normalized * radius;
            if (!NavMesh.SamplePosition(candidate, out var spot, 1f, NavMesh.AllAreas)) continue;
            var direction = crystal.transform.position - spot.position;
            direction.y = 0;
            var capsule = player.GetComponent<CharacterController>();
            capsule.enabled = false;
            player.transform.SetPositionAndRotation(spot.position + Vector3.up * 0.12f, Quaternion.LookRotation(direction));
            capsule.enabled = true;
            Physics.SyncTransforms();
            if (!Physics.Raycast(player.transform.position + Vector3.up, player.transform.forward, out var hit, 5f)) continue;
            var bridge = hit.collider.GetComponent<StormCrystalInteraction>();
            if (!bridge || bridge.crystal != crystal || !bridge.CanInteract()) continue;
            Vector3 rearDistance = player.transform.position - (crystal.transform.position + crystal.pushPosition.position - crystal.StartPosition);
            rearDistance.y = 0;
            if (rearDistance.magnitude <= 0.6f) continue;
            shared.Update();
            var prompt = new SerializedObject(shared).FindProperty("_interactionUI").objectReferenceValue as GameObject;
            Check(prompt && prompt.activeSelf, "Actual shared raycast displays the crystal prompt");
            PressE();

            Check(engine && engine.CurrentCrystal == crystal, "Actual E starts " + crystal.name + " through shared E input");
            return;
        }
        throw new Exception("No shared-raycast approach found for crystal " + index);
    }
    static void TestTags()
    {
        var enemy = GameObject.CreatePrimitive(PrimitiveType.Cube);
        enemy.tag = "Enemy";
        enemy.transform.position = core.crystals[0].transform.position + Vector3.up * 3;
        var health = enemy.AddComponent<Health>();
        health.destroyOnDeath = false;
        // Initialise Health immediately for this isolated synchronous assertion.
        health.SendMessage("Start");
        var body = enemy.GetComponent<Collider>();
        Physics.SyncTransforms();
        Check(StormEngineCore.GetEnemy(body) == health, "Enemy tag and existing IDamageable work with no marker component");
        enemy.tag = "Ally";
        Check(StormEngineCore.GetEnemy(body) == null, "Ally is never a valid target");
        enemy.tag = "Player";
        Check(StormEngineCore.GetEnemy(body) == null, "Player is never a valid target");
        enemy.tag = "Untagged";
        Check(StormEngineCore.GetEnemy(body) == null, "Untagged object is not an enemy");
        enemy.tag = "Enemy";
        int hp = health.currentHealth;
        StormEngineCore.DamageEnemy(health, 1.5f);
        StormEngineCore.DamageEnemy(health, 1.5f);
        Check(health.currentHealth == hp - 3, "Two 1.5 hits preserve three total damage");
        Check(core.crystals[0].GetComponent<StormCrystalShooter>().FindTarget() == body, "Shooter acquires tagged enemy without a marker");
        enemy.tag = "Ally";
        Check(core.crystals[0].GetComponent<StormCrystalShooter>().FindTarget() != body, "Shooter drops allied targets");
        UnityEngine.Object.Destroy(enemy);
    }
    static void TestPulse()
    {
        var enemy = new GameObject("Tagged root with two child colliders");
        enemy.tag = "Enemy";
        enemy.transform.position = core.transform.position + Vector3.up * 2;
        var health = enemy.AddComponent<Health>();
        health.destroyOnDeath = false;
        health.SendMessage("Start");
        for (int i = 0; i < 2; i++)
        {
            var child = GameObject.CreatePrimitive(PrimitiveType.Cube);
            child.transform.SetParent(enemy.transform, false);
            child.transform.localPosition = Vector3.right * i;
            Check(StormEngineCore.GetEnemy(child.GetComponent<Collider>()) == health, "Child collider uses tagged parent's damage interface");
        }
        Physics.SyncTransforms();
        int hp = health.currentHealth;
        core.Pulse();
        Check(health.currentHealth == hp - 1, "Pulse damages an enemy once even with multiple colliders");
        enemy.tag = "Ally";
        hp = health.currentHealth;
        core.Pulse();
        Check(health.currentHealth == hp, "Pulse never damages Ally");
        UnityEngine.Object.Destroy(enemy);
    }
    static void Tick()
    {
        if (!SessionState.GetBool("StormDirectTest", false) || !EditorApplication.isPlaying) return;
        EditorApplication.QueuePlayerLoopUpdate();
        EditorApplication.isPaused = false;
        Time.timeScale = 1;
        Time.captureFramerate = 30;
        Application.runInBackground = true;
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Interaction check timed out");
            if (Time.time < 0.6f) return;
            if (!player)
            {
                player = UnityEngine.Object.FindAnyObjectByType<PlayerMovement>();
                shared = player.GetComponent<InteractionController>();
                core = UnityEngine.Object.FindAnyObjectByType<StormEngineCore>();
                engine = UnityEngine.Object.FindAnyObjectByType<StormEngine>();
                foreach (var enemy in UnityEngine.Object.FindObjectsByType<StormEngineDemoEnemy>()) UnityEngine.Object.Destroy(enemy.gameObject);
                Check(player.GetComponent<Health>().IsAlive && player.animator.GetLayerIndex("Storm Engine Push") >= 0, "Existing demo player has Health and the prepared push layer");
            }
            if (stage == 0) { BeginFromVisibleCrystal(); stage = 1; return; }
            if (stage == 4)
            {
                if (guidedBall) return;
                Check(guidedHealth.currentHealth < beforeHit, "Guided electric ball reaches tagged enemy and applies shared damage");
                var shooter = core.crystals[0].GetComponent<StormCrystalShooter>();
                guidedBall = UnityEngine.Object.Instantiate(shooter.ballPrefab, new Vector3(1100, 10, 1000), Quaternion.identity);
                stage = 5;
                return;
            }
            if (stage == 5)
            {
                if (guidedBall.transform.position.z < 1002) return;
                Check(Mathf.Abs(guidedBall.transform.position.x - 1100) < 0.01f, "No target: ball continues straight");
                Finish(true, "ALL DIRECT INTERACTION AND TAG CHECKS COMPLETE");
                return;
            }
            var crystal = core.crystals[index];
            if (stage == 1)
            {
                if (!engine.IsTiming) return;
                Check(!player.enabled && !shared.enabled && engine.timingPanel.activeSelf, "Timing starts and shared controls pause correctly");
                if (!cancelled)
                {
                    cancelled = true;
                    engine.CancelInteraction();
                    stage = 3;
                    return;
                }
                if (index == 0 && crystal.CompletedStages == 0)
                {
                    engine.pointerAngle = engine.targetAngle + 180;
                    Check(!engine.TryTimingInput() && crystal.CompletedStages == 0, "Miss does not advance the crystal");
                }
                engine.pointerAngle = engine.targetAngle;
                Check(engine.TryTimingInput(), "Timed push accepted for " + crystal.name + " stage " + crystal.CompletedStages);
                stage = 2;
                return;
            }
            if (stage == 3)
            {
                if (engine.CurrentCrystal) return;
                Check(player.enabled && shared.enabled && player.GetComponent<CharacterController>().enabled, "Cancel restores the simplified player's controls");
                stage = 0;
                return;
            }
            if (stage == 2)
            {
                if (crystal.IsMoving) return;
                if (!crystal.IsComplete) { stage = 1; return; }
                if (engine.CurrentCrystal) return;
                Check(player.enabled && shared.enabled && player.GetComponent<CharacterController>().enabled, "Completion restores controls for " + crystal.name);
                Check(crystal.GetComponent<StormCrystalShooter>().IsLit, "Completed crystal still lights and fires");
                index++;
                if (index < 3) { stage = 0; return; }
                Check(core.IsActive && core.beam.enabled, "Central activation still works after all nine pushes");
                TestTags();
                TestPulse();
                var enemy = GameObject.CreatePrimitive(PrimitiveType.Cube);
                enemy.tag = "Enemy";
                enemy.transform.position = new Vector3(1002, 10, 1000);
                guidedHealth = enemy.AddComponent<Health>();
                guidedHealth.destroyOnDeath = false;
                guidedHealth.SendMessage("Start");
                beforeHit = guidedHealth.currentHealth;
                var shooter = core.crystals[0].GetComponent<StormCrystalShooter>();
                guidedBall = UnityEngine.Object.Instantiate(shooter.ballPrefab, new Vector3(1000, 10, 990), Quaternion.identity);
                guidedBall.target = enemy.GetComponent<Collider>();
                guidedBall.launcher = shooter;
                stage = 4;
            }
        }
        catch (Exception error) { Debug.LogException(error); Finish(false, error.ToString()); }
    }
}
