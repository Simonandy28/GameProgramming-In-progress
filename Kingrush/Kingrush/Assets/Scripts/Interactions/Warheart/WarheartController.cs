using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class WarheartController : MonoBehaviour
{
    // Mechanism components and positioning markers.
    [SerializeField] private Transform innerRing, outerShutter;
    [SerializeField] private Transform ringCenter, railCenter;
    [SerializeField] private Transform gap, cover;

    // Rotation settings.
    [SerializeField] private float shutterSpeed = 95f;
    [SerializeField] private float gapWidth = 45f;
    [SerializeField] private float shutterWidth = 184f;

    // Mechanism references.
    [SerializeField] private WarheartCore core;
    [SerializeField] private WarheartBottle bottle;

    // Puzzle UI.
    [SerializeField] private Slider meter;
    [SerializeField] private RectTransform greenZone;
    [SerializeField] private TMP_Text message;

    [SerializeField] private WarheartInteraction interaction;

    // Energy and green zone.
    private const float GreenZoneHoldTime = 3f;

    private float energy;
    private float targetLow, targetHigh;
    private float zoneTimer;

    // Inner ring rotation.
    private float ringSpeed = 25f;
    private float wantedSpeed = 25f;
    private float changeTimer;

    // Puzzle state.
    private bool running;
    private bool activated;

    public float Energy => energy;
    public bool Activated => activated;

    public bool InGreenZone =>
        energy >= targetLow && energy <= targetHigh;

    public bool Unstable =>
        running && energy > targetHigh;

    // Check whether the shutter covers the gap.
    public bool Sealed
    {
        get
        {
            Vector3 gapDirection = gap.position - ringCenter.position;
            Vector3 coverDirection = cover.position - railCenter.position;

            float angle = Vector3.Angle(gapDirection, coverDirection);
            float tolerance = (shutterWidth - gapWidth) / 2f;

            return tolerance >= 0f && angle <= tolerance;
        }
    }

    // Start a new absorption attempt.
    public void BeginAttempt()
    {
        if (activated)
            return;

        energy = 0f;
        zoneTimer = 0f;
        running = true;

        MoveGreenZone();
    }

    // Update the mechanism.
    void Update()
    {
        if (Time.timeScale == 0f)
            return;

        if (!activated)
        {
            RotateRing();
            UpdateEnergy();
            UpdateBottle();
        }

        UpdateUI();

        core.ShowEnergy(
            energy,
            running && energy > 0f && !Sealed && !activated,
            activated,
            Unstable);
    }

    // Rotate the inner ring with changing speed and direction.
    void RotateRing()
    {
        changeTimer -= Time.deltaTime;

        if (changeTimer <= 0f)
        {
            wantedSpeed = Mathf.Lerp(25f, 70f, energy / 100f);
            wantedSpeed *= Random.Range(0.75f, 1.1f);

            if (Random.value < 0.5f)
                wantedSpeed = -wantedSpeed;

            changeTimer = Random.Range(1f, 2f);
        }

        ringSpeed = Mathf.MoveTowards(
            ringSpeed, wantedSpeed, 60f * Time.deltaTime);

        innerRing.RotateAround(
            ringCenter.position,
            ringCenter.forward,
            ringSpeed * Time.deltaTime);
    }

    // Lose energy when the gap is uncovered.
    void UpdateEnergy()
    {
        if (running && !Sealed)
            energy = Mathf.Max(0f, energy - 12f * Time.deltaTime);
    }

    // Randomly reposition the green zone.
    void MoveGreenZone()
    {
        float previousTarget = targetLow;

        do
        {
            targetLow = Random.Range(2, 10) * 8f;
        }
        while (targetLow == previousTarget);

        targetHigh = targetLow + 16f;

        greenZone.anchorMin = new Vector2(targetLow / 100f, 0f);
        greenZone.anchorMax = new Vector2(targetHigh / 100f, 1f);
    }

    // Fill the bottle when energy is stable and the gap is sealed.
    void UpdateBottle()
    {
        if (!running || interaction == null || !interaction.Operating)
            return;

        zoneTimer += Time.deltaTime;

        while (zoneTimer >= GreenZoneHoldTime)
        {
            zoneTimer -= GreenZoneHoldTime;
            MoveGreenZone();
        }

        if (bottle == null || !InGreenZone || !Sealed)
            return;

        bottle.AddEnergy(Time.deltaTime);

        if (bottle.Full)
            Activate();
    }

    // Rotate the outer shutter.
    public void Turn(float direction)
    {
        if (activated)
            return;

        outerShutter.RotateAround(
            railCenter.position,
            railCenter.forward,
            direction * shutterSpeed * Time.deltaTime);
    }

    // Generate energy through the pump.
    public void Pump()
    {
        if (activated)
            return;

        energy = Mathf.Min(100f, energy + 8f);

        core.PlayPump();

        if (energy >= 100f)
            Overcharge();
    }

    // Damage nearby enemies, allies and players during overcharge.
    void Overcharge()
    {
        core.Burst(false);

        Collider[] nearbyObjects = Physics.OverlapSphere(
            transform.position, 8f,
            ~0, QueryTriggerInteraction.Ignore);

        // Prevent multiple damage from the same character's colliders.
        HashSet<IDamageable> damagedTargets = new HashSet<IDamageable>();

        foreach (Collider body in nearbyObjects)
        {
            IDamageable target = body.GetComponentInParent<IDamageable>();
            Component owner = target as Component;

            if (owner == null || !target.IsAlive)
                continue;

            // Only damage valid battlefield targets.
            if (!HasCombatTag(owner.gameObject) &&
                !HasCombatTag(owner.transform.root.gameObject))
                continue;

            // Damage each target only once.
            if (damagedTargets.Add(target))
                target.TakeDamage(25);
        }

        BeginAttempt();
    }

    // Identify enemies, allies and players using tags.
    bool HasCombatTag(GameObject target)
    {
        return target.CompareTag("Enemy") ||
               target.CompareTag("Ally") ||
               target.CompareTag("Player");
    }

    // Display energy, instructions and bottle progress.
    void UpdateUI()
    {
        meter.value = energy;

        if (activated)
            return;

        string state = "ABSORBING";

        if (!running)
            state = "EMPTY";
        else if (Unstable)
            state = "UNSTABLE - ENERGY TOO HIGH";
        else if (energy < targetLow)
            state = "ENERGY TOO LOW";
        else if (!Sealed)
            state = "SEAL THE GAP";

        int filled = bottle == null
            ? 0
            : Mathf.RoundToInt(bottle.Fill * 100f);

        message.text =
            $"Energy {Mathf.RoundToInt(energy)}/100 | {state} | Bottle {filled}%";
    }

    // Complete the mechanism when the bottle is full.
    void Activate()
    {
        if (activated || bottle == null || !bottle.Full)
            return;

        activated = true;
        running = false;

        message.text = "BOTTLE FULL - ENERGY READY";

        core.Burst(true);

        if (interaction != null)
            interaction.Exit();
    }
}
