using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Generates a looping Humanoid upper-body 2H sword block animation clip
/// (Assets/Animators/Clips/PlayerBlock2H.anim) and wires it into PlayerAnimator.controller.
/// </summary>
[InitializeOnLoad]
public static class PlayerBlockAnimationGenerator
{
    private const string OutputFolder = "Assets/Animators/Clips";
    private const string OutputClipPath = "Assets/Animators/Clips/PlayerBlock2H.anim";
    private const string ControllerPath = "Assets/Animators/PlayerAnimator.controller";
    private const string BasePoseFbxPath =
        "Assets/ImportedAssets/Human Animations/Animations/Female/Combat/2H/HumanF@CombatIdle2H01.fbx";

    private const float ClipLength = 1.2f;

    static PlayerBlockAnimationGenerator()
    {
        EditorApplication.delayCall += EnsureBlockAnimationExists;
    }

    private static void EnsureBlockAnimationExists()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        var existingClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(OutputClipPath);
        if (existingClip == null)
        {
            GenerateAndWireBlockAnimation(overwriteExisting: false);
            return;
        }

        WireIntoController(existingClip);
    }

    [MenuItem("Tools/Player/Generate 2H Block Animation")]
    public static void GenerateBlockAnimationMenu()
    {
        GenerateAndWireBlockAnimation(overwriteExisting: true);
        Debug.Log($"[PlayerBlock] Generated {OutputClipPath} and wired it to {ControllerPath} (UpperBody > Block).");
    }

    private static void GenerateAndWireBlockAnimation(bool overwriteExisting)
    {
        if (!AssetDatabase.IsValidFolder(OutputFolder))
        {
            Directory.CreateDirectory(OutputFolder);
            AssetDatabase.Refresh();
        }

        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(OutputClipPath);
        bool isNew = clip == null;
        if (!isNew && !overwriteExisting)
        {
            WireIntoController(clip);
            return;
        }

        if (isNew)
        {
            clip = new AnimationClip { name = "PlayerBlock2H" };
        }
        else
        {
            clip.ClearCurves();
        }

        clip.frameRate = 30f;

        // Start from the existing 2H combat idle's upper-body + finger grip muscles
        // so the hands remain naturally closed around the sword hilt.
        CopyUpperBodyGripFromBasePose(clip);

        // Spine & Chest: brace slightly forward and angle the torso into the guard.
        SetBreathingCurve(clip, "Spine Front-Back", -0.10f, -0.02f);
        SetFlatCurve(clip, "Spine Left-Right", 0.04f);
        SetFlatCurve(clip, "Spine Twist Left-Right", -0.18f);

        SetBreathingCurve(clip, "Chest Front-Back", -0.08f, -0.02f);
        SetFlatCurve(clip, "Chest Left-Right", 0.05f);
        SetFlatCurve(clip, "Chest Twist Left-Right", -0.22f);

        // Right arm (sword hand): raise hilt across upper chest so the blade angles diagonally
        // across the torso/shoulder line as a defensive guard.
        SetBreathingCurve(clip, "Right Shoulder Down-Up", 0.25f, 0.03f);
        SetFlatCurve(clip, "Right Shoulder Front-Back", 0.35f);

        SetBreathingCurve(clip, "Right Arm Down-Up", 0.08f, 0.03f);
        SetFlatCurve(clip, "Right Arm Front-Back", 0.72f);
        SetFlatCurve(clip, "Right Arm Twist In-Out", -0.25f);

        SetBreathingCurve(clip, "Right Forearm Stretch", -0.55f, 0.02f);
        SetFlatCurve(clip, "Right Forearm Twist In-Out", 0.35f);

        SetFlatCurve(clip, "Right Hand Down-Up", 0.20f);
        SetFlatCurve(clip, "Right Hand In-Out", -0.35f);

        // Left arm (support hand): raise across the chest to brace the lower hilt/pommel.
        SetBreathingCurve(clip, "Left Shoulder Down-Up", 0.18f, 0.03f);
        SetFlatCurve(clip, "Left Shoulder Front-Back", 0.42f);

        SetBreathingCurve(clip, "Left Arm Down-Up", -0.08f, 0.03f);
        SetFlatCurve(clip, "Left Arm Front-Back", 0.78f);
        SetFlatCurve(clip, "Left Arm Twist In-Out", 0.30f);

        SetBreathingCurve(clip, "Left Forearm Stretch", -0.58f, 0.02f);
        SetFlatCurve(clip, "Left Forearm Twist In-Out", -0.25f);

        SetFlatCurve(clip, "Left Hand Down-Up", 0.15f);
        SetFlatCurve(clip, "Left Hand In-Out", 0.20f);

        // Loop smoothly while the player holds Block.
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        settings.loopBlend = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        if (isNew)
        {
            AssetDatabase.CreateAsset(clip, OutputClipPath);
        }
        else
        {
            EditorUtility.SetDirty(clip);
        }

        AssetDatabase.SaveAssets();
        WireIntoController(clip);
    }

    private static void CopyUpperBodyGripFromBasePose(AnimationClip targetClip)
    {
        AnimationClip sourceClip = null;
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(BasePoseFbxPath))
        {
            if (asset is AnimationClip c && !c.name.StartsWith("__"))
            {
                sourceClip = c;
                break;
            }
        }

        if (sourceClip == null)
            return;

        foreach (var binding in AnimationUtility.GetCurveBindings(sourceClip))
        {
            if (binding.type != typeof(Animator))
                continue;

            if (!IsUpperBodyOrFingerMuscle(binding.propertyName))
                continue;

            var sourceCurve = AnimationUtility.GetEditorCurve(sourceClip, binding);
            if (sourceCurve == null)
                continue;

            float baseValue = sourceCurve.Evaluate(0f);
            SetFlatCurve(targetClip, binding.propertyName, baseValue);
        }
    }

    private static bool IsUpperBodyOrFingerMuscle(string prop)
    {
        return prop.StartsWith("LeftHand.")
            || prop.StartsWith("RightHand.")
            || prop.StartsWith("Neck ")
            || prop.StartsWith("Head ");
    }

    private static void SetFlatCurve(AnimationClip clip, string muscleName, float value)
    {
        var curve = new AnimationCurve(
            new Keyframe(0f, value, 0f, 0f),
            new Keyframe(ClipLength, value, 0f, 0f)
        );
        var binding = EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), muscleName);
        AnimationUtility.SetEditorCurve(clip, binding, curve);
    }

    private static void SetBreathingCurve(AnimationClip clip, string muscleName, float baseValue, float amplitude)
    {
        var curve = new AnimationCurve(
            new Keyframe(0f, baseValue, 0f, 0f),
            new Keyframe(ClipLength * 0.5f, baseValue + amplitude, 0f, 0f),
            new Keyframe(ClipLength, baseValue, 0f, 0f)
        );
        var binding = EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), muscleName);
        AnimationUtility.SetEditorCurve(clip, binding, curve);
    }

    private static void WireIntoController(AnimationClip clip)
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null || clip == null)
            return;

        bool dirty = false;

        bool hasParam = false;
        foreach (var p in controller.parameters)
        {
            if (p.name == "IsBlocking")
            {
                hasParam = true;
                break;
            }
        }
        if (!hasParam)
        {
            controller.AddParameter("IsBlocking", AnimatorControllerParameterType.Bool);
            dirty = true;
        }

        AnimatorStateMachine upperBody = null;
        foreach (var layer in controller.layers)
        {
            if (layer.name == "UpperBody")
            {
                upperBody = layer.stateMachine;
                break;
            }
        }
        if (upperBody == null)
            return;

        AnimatorState emptyState = null;
        AnimatorState blockState = null;
        foreach (var child in upperBody.states)
        {
            if (child.state.name == "Empty") emptyState = child.state;
            if (child.state.name == "Block") blockState = child.state;
        }

        if (blockState == null)
        {
            blockState = upperBody.AddState("Block", new Vector3(290f, 220f, 0f));
            dirty = true;
        }

        if (blockState.motion == null)
        {
            blockState.motion = clip;
            dirty = true;
        }

        if (emptyState != null)
        {
            if (!HasTransitionTo(emptyState, blockState))
            {
                var toBlock = emptyState.AddTransition(blockState);
                toBlock.hasExitTime = false;
                toBlock.duration = 0.12f;
                toBlock.AddCondition(AnimatorConditionMode.If, 0f, "IsBlocking");
                dirty = true;
            }

            if (!HasTransitionTo(blockState, emptyState))
            {
                var toEmpty = blockState.AddTransition(emptyState);
                toEmpty.hasExitTime = false;
                toEmpty.duration = 0.15f;
                toEmpty.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsBlocking");
                dirty = true;
            }
        }

        if (dirty)
        {
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
        }
    }

    private static bool HasTransitionTo(AnimatorState from, AnimatorState to)
    {
        foreach (var t in from.transitions)
        {
            if (t.destinationState == to)
                return true;
        }
        return false;
    }
}
