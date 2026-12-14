using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

[DefaultExecutionOrder(-100)]
public class StormEngine : MonoBehaviour
{
    [Header("Existing player")]
    public PlayerMovement movement;
    public PlayerAttack combat;
    public Health health;
    public MouseMovement look;
    public Animator animator;
    public CharacterController capsule;
    public InteractionController interactor;
    [Header("Storm Engine")]
    public StormEngineCore core;
    [Min(0.1f)] public float interactionDistance = 2f;
    [Min(1f)] public float pointerSpeed = 140f;
    [Range(10f, 160f)] public float targetZoneSize = 40f;
    [Min(0.1f)] public float targetChangeInterval = 1.5f;
    public float connectTime = 0.83f;
    public float releaseTime = 1.33f;
    public float approachStepHeight = 0.75f;
    [Range(0f, 0.5f)] public float crouchAmount = 0.3f;
    [Header("UI")]
    public GameObject timingPanel;
    public RectTransform pointer;
    public Image targetZone;
    public TMP_Text progressText;
    public TMP_Text feedback;
    [HideInInspector] public float pointerAngle;
    [HideInInspector] public float targetAngle;
    public StormCrystal CurrentCrystal => current;
    public bool IsTiming => current && phase == Phase.Timing && !current.IsMoving;

    private enum Phase { Walking, Connecting, Timing, Sliding, Releasing }
    private Phase phase;
    private StormCrystal current;
    private Transform player;
    private Vector3 offset;
    private Quaternion facing;
    private Vector3[] path;
    private int waypoint, pushLayer;
    private float elapsed, targetTimer, weight, feetWeight, fallSpeed, oldStep;
    private bool combatWasOn, lookWasOn, capsuleWasOn, rootWasOn, interactorWasOn;

    void Start() {
        // Ignore an unconfigured component; the installer supplies these references.
        if (!movement || !animator || !capsule || !core || !timingPanel) { enabled = false; return; }
        player = movement.transform;
        pushLayer = animator.GetLayerIndex("Storm Engine Push");
        timingPanel.SetActive(false);
    }
    bool CanInteract() => (!health || health.IsAlive) && movement.enabled && (!combat || !combat.attackArea || !combat.attackArea.activeSelf) && !animator.GetCurrentAnimatorStateInfo(1).IsName("HumanM@Attack2H01");

    void Update() {
        if (Time.timeScale == 0f) return;
        var keys = Keyboard.current;
        if (current && health && !health.IsAlive) { EndInteraction(); return; }
        if (current && keys != null && keys.escapeKey.wasPressedThisFrame) CancelInteraction();
        if (!current) return;
        elapsed += Time.deltaTime;
        if (phase == Phase.Walking) { Walk(); return; }
        if (phase == Phase.Connecting || phase == Phase.Releasing) {
            bool releasing = phase == Phase.Releasing;
            float progress = Mathf.Clamp01(elapsed / (releasing ? releaseTime : connectTime));
            weight = releasing ? 1f - progress : progress;
            player.rotation = Quaternion.RotateTowards(player.rotation, facing, 360f * Time.deltaTime);
            animator.SetLayerWeight(pushLayer, releasing ? weight : 1f);
            if (progress >= 1f) { if (releasing) EndInteraction(); else StartTiming(); }
            return;
        }
        player.SetPositionAndRotation(current.transform.position + offset, facing);
        progressText.text = current.CompletedStages + "/3";
        if (current.IsMoving) return;
        if (phase == Phase.Sliding) {
            if (current.IsComplete) { Release(); return; }
            StartTiming();
        }
        targetTimer += Time.deltaTime;
        if (targetTimer >= targetChangeInterval) NewTarget();
        pointerAngle = Mathf.Repeat(pointerAngle + pointerSpeed * Time.deltaTime, 360f);
        pointer.localRotation = Quaternion.Euler(0, 0, -pointerAngle);
        if (keys != null && keys.spaceKey.wasPressedThisFrame) TryTimingInput();
    }

    // The shared InteractionController handles detection, the E key and the prompt.
    public bool CanBeginInteraction(StormCrystal crystal) => isActiveAndEnabled && Time.timeScale > 0f && player && !current && crystal &&
        !crystal.IsComplete && !crystal.IsMoving && CanInteract() &&
        Vector3.Distance(player.position, crystal.transform.position) <= interactionDistance;

    public bool BeginInteraction(StormCrystal crystal) {
        if (!CanBeginInteraction(crystal)) return false;
        Vector3 direction = crystal.target.position - crystal.StartPosition;
        direction.y = 0;
        facing = Quaternion.LookRotation(direction);
        offset = crystal.pushPosition.position - crystal.StartPosition;
        // Always stand behind the movement direction, never beside the crystal.
        Vector3 rear = -direction.normalized * new Vector2(offset.x, offset.z).magnitude;
        offset = new Vector3(rear.x, offset.y, rear.z);
        if (!FindPath(crystal.transform.position + offset)) return false;
        current = crystal;
        ControlPlayer(false);
        phase = Phase.Walking;
        waypoint = 0;
        elapsed = fallSpeed = weight = feetWeight = 0;
        capsule.enabled = true;
        capsule.stepOffset = Mathf.Max(oldStep, approachStepHeight);
        animator.SetFloat("Speed", 1f);
        StartCoroutine(PauseSharedInteraction());
        return true;
    }

    System.Collections.IEnumerator PauseSharedInteraction() {
        // Let the shared controller hide its prompt before pausing its E input.
        yield return null;
        if (current && interactor) interactor.enabled = false;
    }

    bool FindPath(Vector3 destination) {
        Vector3 gap = destination - player.position; gap.y = 0;
        if (gap.magnitude < 0.1f) { path = new[] { destination }; return true; }
        var route = new NavMeshPath();
        if (NavMesh.CalculatePath(player.position, destination, NavMesh.AllAreas, route) &&
            route.status == NavMeshPathStatus.PathComplete && route.corners.Length > 0) {
            gap = route.corners[route.corners.Length - 1] - destination; gap.y = 0;
            if (gap.magnitude < 0.3f) { path = route.corners; path[path.Length - 1] = destination; return true; }
        }
        // A broad navigation agent can erase the small rear standing patch.
        // Approach from farther behind, then let the solid capsule check the last segment.
        foreach (float back in new[] { 0.4f, 0.8f, 1.2f, 1.6f, 2f }) {
            NavMeshHit entry;
            if (!NavMesh.SamplePosition(destination - facing * Vector3.forward * back, out entry, 1.25f, NavMesh.AllAreas)) continue;
            gap = entry.position - destination; gap.y = 0;
            if (Vector3.Dot(gap, facing * Vector3.forward) > -0.1f) continue;
            if (!NavMesh.CalculatePath(player.position, entry.position, NavMesh.AllAreas, route) ||
                route.status != NavMeshPathStatus.PathComplete || route.corners.Length == 0) continue;
            path = new Vector3[route.corners.Length + 1];
            route.corners.CopyTo(path, 0); path[path.Length - 1] = destination;
            return true;
        }
        return false;
    }

    void Walk() {
        if (elapsed > 10f) { CancelInteraction(); return; }
        Vector3 direction = path[waypoint] - player.position;
        direction.y = 0;
        if (direction.magnitude < 0.1f) {
            if (waypoint == path.Length - 1 && !capsule.isGrounded) {
                fallSpeed += movement.gravity * Time.deltaTime;
                capsule.Move(Vector3.up * fallSpeed * Time.deltaTime);
                return;
            }
            if (++waypoint < path.Length) return;
            capsule.stepOffset = oldStep;
            capsule.enabled = false;
            offset.y = player.position.y - current.transform.position.y;
            player.position = current.transform.position + offset;
            animator.SetFloat("Speed", 0f);
            animator.SetLayerWeight(pushLayer, 1);
            animator.Play("Storm Engine Push.Connect", pushLayer, 0);
            phase = Phase.Connecting;
            elapsed = 0;
            return;
        }
        float step = Mathf.Min(direction.magnitude, movement.moveSpeed * Time.deltaTime);
        fallSpeed = capsule.isGrounded ? -2f : fallSpeed + movement.gravity * Time.deltaTime;
        capsule.Move(direction.normalized * step + Vector3.up * fallSpeed * Time.deltaTime);
        player.rotation = Quaternion.RotateTowards(player.rotation, Quaternion.LookRotation(direction), 360f * Time.deltaTime);
    }

    void StartTiming() {
        phase = Phase.Timing;
        weight = 1;
        animator.CrossFadeInFixedTime("Storm Engine Push.Hold", 0.12f, pushLayer, 0.34f);
        timingPanel.SetActive(true);
        NewTarget();
    }
    void NewTarget() {
        targetTimer = 0;
        targetAngle = Mathf.Repeat(targetAngle + Random.Range(100f, 260f), 360f);
        targetZone.fillAmount = targetZoneSize / 360f;
        targetZone.rectTransform.localRotation = Quaternion.Euler(0, 0, -(targetAngle - targetZoneSize * 0.5f));
        progressText.text = current.CompletedStages + "/3";
        feedback.text = "SPACE in the cyan zone  |  ESC to leave";
    }
    public bool TryTimingInput() {
        if (!IsTiming) return false;
        if (Mathf.Abs(Mathf.DeltaAngle(pointerAngle, targetAngle)) > targetZoneSize * 0.5f) {
            feedback.text = "Miss - try again";
            return false;
        }
        current.Advance();
        phase = Phase.Sliding;
        feedback.text = "Good! Pushing...";
        animator.CrossFadeInFixedTime("Storm Engine Push.Push", 0.12f, pushLayer, 0);
        return true;
    }

    void ControlPlayer(bool allow) {
        if (!allow) {
            combatWasOn = combat && combat.enabled;
            lookWasOn = look && look.enabled;
            capsuleWasOn = capsule.enabled;
            rootWasOn = animator.applyRootMotion;
            interactorWasOn = interactor && interactor.enabled;
            oldStep = capsule.stepOffset;
        }
        movement.enabled = allow && (!health || health.IsAlive);
        if (combat) { combat.enabled = allow && combatWasOn && (!health || health.IsAlive); combat.EndAttack(); }
        if (look) look.enabled = allow && lookWasOn;
        if (allow && interactor) interactor.enabled = interactorWasOn;
        capsule.enabled = allow && capsuleWasOn;
        capsule.stepOffset = oldStep;
        animator.applyRootMotion = allow && rootWasOn;
        animator.SetFloat("Speed", 0f);
        animator.SetBool("IsGrounded", true);
        animator.SetLayerWeight(pushLayer, 0);
        if (allow && (!health || health.IsAlive)) animator.CrossFadeInFixedTime("Base Layer.Locomotion", 0.15f, 0);
    }
    void Release() {
        phase = Phase.Releasing;
        elapsed = 0;
        timingPanel.SetActive(false);
        animator.CrossFadeInFixedTime("Storm Engine Push.Hold", 0.12f, pushLayer, 0.34f);
        animator.CrossFadeInFixedTime("Base Layer.Locomotion", 0.15f, 0);
    }
    public void CancelInteraction() {
        if (!current || phase == Phase.Releasing) return;
        if (phase == Phase.Walking) EndInteraction();
        else Release();
    }
    void EndInteraction() {
        ControlPlayer(true);
        timingPanel.SetActive(false);
        current = null;
    }

    void OnAnimatorIK(int layer) {
        if (!current || phase == Phase.Walking || layer != pushLayer) return;
        feetWeight = Mathf.MoveTowards(feetWeight, phase == Phase.Sliding ? 0f : weight, Time.deltaTime * 8f);
        float crouch = crouchAmount + Mathf.Min(0.27f, Mathf.Max(0, offset.y));
        float lean = Mathf.Clamp(new Vector2(offset.x, offset.z).magnitude - 0.8f, 0.2f, 0.35f);
        animator.bodyPosition += (player.forward * lean - Vector3.up * crouch) * weight;
        // Plant the feet while holding; let the push animation move them while sliding.
        PlaceLimb(AvatarIKGoal.LeftFoot, player.TransformPoint(-0.15f, 0.1f, -0.1f));
        PlaceLimb(AvatarIKGoal.RightFoot, player.TransformPoint(0.15f, 0.1f, 0.1f));
        PlaceLimb(AvatarIKGoal.LeftHand, current.leftHand.position);
        PlaceLimb(AvatarIKGoal.RightHand, current.rightHand.position);
    }
    void PlaceLimb(AvatarIKGoal limb, Vector3 position) {
        bool foot = limb == AvatarIKGoal.LeftFoot || limb == AvatarIKGoal.RightFoot;
        float limbWeight = foot ? feetWeight : weight;
        if (foot) {
            if (Physics.Raycast(position + Vector3.up * 0.5f, Vector3.down, out var ground, 2f, ~0, QueryTriggerInteraction.Ignore))
                position.y = ground.point.y + 0.08f;
            animator.SetIKRotationWeight(limb, limbWeight);
            animator.SetIKRotation(limb, player.rotation);
        }
        animator.SetIKPositionWeight(limb, limbWeight);
        animator.SetIKPosition(limb, position);
    }
    void OnDisable() {
        if (current) EndInteraction();
    }
}


