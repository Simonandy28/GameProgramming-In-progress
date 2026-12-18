namespace WarheartKingdomDemo
{
using UnityEngine;
using UnityEngine.InputSystem;

public class WarheartControls : MonoBehaviour
{
    [SerializeField] private WarheartController machine;
    [SerializeField] private WarheartInteraction interaction;
    [SerializeField] private Transform pump, button, leverHinge;
    [SerializeField] private AnimationClip pullClip, buttonClip;
    private Vector3 pumpPosition, buttonPosition;
    private Quaternion pumpRotation;
    private float actionTime, actionLength;
    private bool busy, pumping;

    void Awake() { pumpPosition = pump.position; pumpRotation = pump.rotation; buttonPosition = button.position; }
    void Update()
    {
        if (!interaction.Operating || Time.timeScale == 0) return;
        var keys = Keyboard.current;
        if (keys == null) return;
        float turn = 0;
        if (keys.aKey.isPressed) turn += 1;
        if (keys.dKey.isPressed) turn -= 1;
        machine.Turn(turn);
        if (keys.jKey.wasPressedThisFrame) BeginAction(true);
        if (!busy) return;
        actionTime += Time.deltaTime;
        float progress = Mathf.Clamp01(actionTime / actionLength);
        float stroke = Mathf.Sin(progress * Mathf.PI);
        if (pumping) button.position = buttonPosition - transform.up * stroke * .025f;
        else {
            pump.SetPositionAndRotation(pumpPosition, pumpRotation);
            pump.RotateAround(leverHinge.position, leverHinge.right, -35 * stroke);
            interaction.LeverProgress(progress);
        }
        if (progress < 1) return;
        Cancel();
        interaction.Play("Ready");
    }
    // E pulls the lever on arrival. J presses the energy button.
    public void BeginAction(bool addEnergy)
    {
        if (!interaction.Operating || (busy && (!pumping || !addEnergy))) return;
        busy = true; pumping = addEnergy;
        actionTime = 0;
        actionLength = addEnergy ? .28f : .65f;
        interaction.Play(addEnergy ? "Button" : "Pull", (addEnergy ? buttonClip.length : pullClip.length) / actionLength);
        if (addEnergy) machine.Pump();
    }
    public void Cancel()
    {
        busy = false;
        pump.SetPositionAndRotation(pumpPosition, pumpRotation);
        button.position = buttonPosition;
        interaction.LeverProgress(0);
    }
}
}
