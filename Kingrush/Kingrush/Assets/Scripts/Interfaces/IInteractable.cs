public interface IInteractable
{
    public bool CanInteract();
    public bool Interact(InteractionController interactor);
    string InteractMessage { get; }
}
