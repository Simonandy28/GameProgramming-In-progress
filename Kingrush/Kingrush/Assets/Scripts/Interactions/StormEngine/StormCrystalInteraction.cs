using UnityEngine;

// Connects the shared E interaction system to the Storm Engine.
public class StormCrystalInteraction : MonoBehaviour, IInteractable
{
    public StormCrystal crystal;

    // Message displayed by the shared interaction system.
    public string InteractMessage => "Press E to interact";

    // Check whether the crystal is available for interaction.
    public bool CanInteract()
    {
        return crystal != null && !crystal.IsComplete && !crystal.IsMoving;
    }

    // Start the puzzle when the player presses E.
    public bool Interact(InteractionController player)
    {
        if (!CanInteract())
            return false;

        StormEngine engine = player.GetComponentInChildren<StormEngine>();

        if (engine == null)
            return false;

        // Make sure the crystal belongs to the correct Storm Engine.
        StormCrystalShooter shooter = crystal.GetComponent<StormCrystalShooter>();

        if (shooter == null || engine.core != shooter.core)
            return false;

        return engine.BeginInteraction(crystal);
    }
}