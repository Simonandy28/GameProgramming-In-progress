using UnityEngine;
using UnityEngine.InputSystem;

public class WarheartControls : MonoBehaviour
{
    // Mechanism references.
    [SerializeField] private WarheartController machine;
    [SerializeField] private WarheartInteraction interaction;

    // Moving mechanical parts.
    [SerializeField] private Transform pump, button, leverHinge;

    // Player animation clips.
    [SerializeField] private AnimationClip pullClip, buttonClip;

    // Original positions and rotation.
    private Vector3 pumpPosition, buttonPosition;
    private Quaternion pumpRotation;

    // Current action.
    private float actionTime;
    private float actionLength;
    private bool busy;
    private bool pumping;

    // Save the original positions of the lever and button.
    void Awake()
    {
        pumpPosition = pump.position;
        pumpRotation = pump.rotation;
        buttonPosition = button.position;
    }

    // Handle player input and mechanical animations.
    void Update()
    {
        if (!interaction.Operating || Time.timeScale == 0f)
            return;

        Keyboard keys = Keyboard.current;

        if (keys == null)
            return;

        // A and D rotate the outer shutter.
        float turn = 0f;

        if (keys.aKey.isPressed)
            turn += 1f;

        if (keys.dKey.isPressed)
            turn -= 1f;

        machine.Turn(turn);

        // J presses the energy absorption button.
        if (keys.jKey.wasPressedThisFrame)
            BeginAction(true);

        if (busy)
            AnimateAction();
    }

    // Start either the lever pull or energy button action.
    public void BeginAction(bool addEnergy)
    {
        if (!interaction.Operating)
            return;

        // Allow repeated button presses, but do not interrupt the lever.
        if (busy && (!pumping || !addEnergy))
            return;

        busy = true;
        pumping = addEnergy;
        actionTime = 0f;

        actionLength = addEnergy ? 0.28f : 0.65f;

        AnimationClip clip = addEnergy ? buttonClip : pullClip;
        string animation = addEnergy ? "Button" : "Pull";

        interaction.Play(animation, clip.length / actionLength);

        if (addEnergy)
            machine.Pump();
    }

    // Animate the lever or button during the action.
    void AnimateAction()
    {
        actionTime += Time.deltaTime;

        float progress = Mathf.Clamp01(actionTime / actionLength);
        float stroke = Mathf.Sin(progress * Mathf.PI);

        if (pumping)
        {
            button.position =
                buttonPosition - transform.up * stroke * 0.025f;
        }
        else
        {
            pump.SetPositionAndRotation(pumpPosition, pumpRotation);

            pump.RotateAround(
                leverHinge.position, leverHinge.right, -35f * stroke);

            interaction.LeverProgress(progress);
        }

        if (progress >= 1f)
        {
            Cancel();
            interaction.Play("Ready");
        }
    }

    // Reset the mechanical parts to their original positions.
    public void Cancel()
    {
        busy = false;

        pump.SetPositionAndRotation(pumpPosition, pumpRotation);
        button.position = buttonPosition;

        interaction.LeverProgress(0f);
    }
}