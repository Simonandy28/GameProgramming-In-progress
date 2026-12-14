using UnityEngine;
using UnityEngine.UI;
using TMPro;

// A world-prefab add-on: no edits to PlayerCharacter.prefab or the shared player scripts.
[DefaultExecutionOrder(100)]
public class StormEngineInstaller : MonoBehaviour
{
    public StormEngineCore core;
    public RuntimeAnimatorController interactionController;
    public TMP_Text progressText, feedback;
    public GameObject timingPanel;
    public RectTransform pointer;
    public Image targetZone;
    public float interactionDistance = 2.7f;
    public float crouchAmount = 0.08f;
    private StormEngine interaction;
    private Animator actorAnimator;
    private RuntimeAnimatorController originalController;
    public StormEngine Interaction => interaction;

    void Start() {
        var movement = FindAnyObjectByType<PlayerMovement>();
        if (!movement || !movement.animator || !interactionController) {
            Debug.LogError("Storm Engine needs the existing Kingrush PlayerMovement and its Animator.", this);
            return;
        }
        actorAnimator = movement.animator;
        originalController = actorAnimator.runtimeAnimatorController;
        actorAnimator.runtimeAnimatorController = interactionController;
        interaction = actorAnimator.gameObject.AddComponent<StormEngine>();
        interaction.movement = movement;
        interaction.combat = movement.GetComponent<PlayerAttack>();
        interaction.health = movement.GetComponent<Health>();
        interaction.animator = actorAnimator;
        interaction.capsule = movement.GetComponent<CharacterController>();
        interaction.interactor = movement.GetComponent<InteractionController>();
        foreach (var look in FindObjectsByType<MouseMovement>())
            if (look.playerBody == movement.transform) interaction.look = look;
        interaction.core = core;
        interaction.timingPanel = timingPanel;
        interaction.pointer = pointer;
        interaction.targetZone = targetZone;
        interaction.progressText = progressText;
        interaction.feedback = feedback;
        interaction.interactionDistance = interactionDistance;
        interaction.crouchAmount = crouchAmount;
    }
    void OnDestroy() {
        if (interaction) { interaction.enabled = false; Destroy(interaction); }
        if (actorAnimator) actorAnimator.runtimeAnimatorController = originalController;
    }
}
