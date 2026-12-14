using UnityEngine;

// Put this beside the crystal's collider so the shared raycast can find it.
public class StormCrystalInteraction : MonoBehaviour, IInteractable
{
    public StormCrystal crystal;
    public StormEngineInstaller installer;

    public string InteractMessage => "Press E to push the crystal";

    public bool CanInteract() => installer && installer.Interaction &&
        installer.Interaction.CanBeginInteraction(crystal);

    public bool Interact(InteractionController interactor) => CanInteract() &&
        interactor == installer.Interaction.interactor &&
        installer.Interaction.BeginInteraction(crystal);
}
