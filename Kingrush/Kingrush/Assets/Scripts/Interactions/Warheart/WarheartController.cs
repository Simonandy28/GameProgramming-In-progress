namespace WarheartKingdomDemo
{
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class WarheartController : MonoBehaviour
{
    // Each green zone stays in place for three seconds.
    private const float GreenZoneHoldTime = 3f;
    [SerializeField] private Transform innerRing, outerShutter;
    [SerializeField] private Transform ringCenter, railCenter, gap, cover;
    [SerializeField] private float shutterSpeed = 95f;
    [SerializeField] private float gapWidth = 45, shutterWidth = 184;
    [SerializeField] private WarheartCore core;
    [SerializeField] private Slider meter;
    [SerializeField] private RectTransform greenZone;
    [SerializeField] private TMP_Text message;
    [SerializeField] private WarheartBottle bottle;
    private WarheartInteraction interaction;
    private float energy, targetLow, targetHigh, zoneTimer;
    private bool running, activated;
    private float ringSpeed = 25, wantedSpeed = 25, changeTimer;
    public float Energy => energy;
    public bool Activated => activated;
    public bool InGreenZone => energy >= targetLow && energy <= targetHigh;
    public bool Unstable => running && energy > targetHigh;
    public bool Sealed => Vector3.Angle(gap.position - ringCenter.position,
        cover.position - railCenter.position) <= Mathf.Max(0, (shutterWidth - gapWidth) / 2);

    void Awake() { interaction = GetComponentInChildren<WarheartInteraction>(true); }

    void MoveGreenZone()
    {
        float oldLow = targetLow;
        do { targetLow = Random.Range(2, 10) * 8; } while (targetLow == oldLow);
        targetHigh = targetLow + 16;
        greenZone.anchorMin = new Vector2(targetLow / 100, 0);
        greenZone.anchorMax = new Vector2(targetHigh / 100, 1);
    }

    public void BeginAttempt()
    {
        if (activated) return;
        energy = 0;
        zoneTimer = 0;
        MoveGreenZone();
        running = true;
    }
    void Update()
    {
        if (Time.timeScale == 0) return;
        if (!activated) {
            changeTimer -= Time.deltaTime;
            if (changeTimer <= 0) {
                wantedSpeed = Random.Range(.75f, 1.1f) * Mathf.Lerp(25, 70, energy / 100);
                if (Random.value < .5f) wantedSpeed = -wantedSpeed;
                changeTimer = Random.Range(1f, 2f);
            }
            ringSpeed = Mathf.MoveTowards(ringSpeed, wantedSpeed, 60 * Time.deltaTime);
            innerRing.RotateAround(ringCenter.position, ringCenter.forward, ringSpeed * Time.deltaTime);
            if (running && !Sealed) energy = Mathf.Max(0, energy - 12 * Time.deltaTime);
        }
        if (running && !activated && interaction != null && interaction.Operating) {
            zoneTimer += Time.deltaTime;
            while (zoneTimer >= GreenZoneHoldTime) {
                zoneTimer -= GreenZoneHoldTime;
                MoveGreenZone();
            }
            if (bottle != null && InGreenZone && Sealed) {
                bottle.AddEnergy(Time.deltaTime);
                if (bottle.Full) Activate();
            }
        }
        meter.value = energy;
        if (!activated) {
            string state = "ABSORBING";
            if (!running) state = "EMPTY";
            else if (Unstable) state = "UNSTABLE - ENERGY TOO HIGH";
            else if (energy < targetLow) state = "ENERGY TOO LOW";
            else if (!Sealed) state = "SEAL THE GAP";
            int filled = bottle == null ? 0 : Mathf.RoundToInt(bottle.Fill * 100);
            message.text = "Energy " + Mathf.RoundToInt(energy) + "/100 | " + state + " | Bottle " + filled + "%";
        }
        core.ShowEnergy(energy, running && energy > 0 && !Sealed && !activated, activated, Unstable);
    }
    public void Turn(float direction)
    {
        // Use the rail's centre and axis, regardless of the model's own tilted pivot.
        if (!activated) outerShutter.RotateAround(railCenter.position, railCenter.forward, direction * shutterSpeed * Time.deltaTime);
    }
    public void Pump()
    {
        if (activated) return;
        energy = Mathf.Min(100, energy + 8);
        core.PlayPump();
        if (energy >= 100) {
            core.Burst(false);
            // Use each Health once, even if its character has several colliders.
            foreach (Health health in FindObjectsByType<Health>(FindObjectsSortMode.None))
                if (Vector3.Distance(transform.position, health.transform.position) < 8) health.TakeDamage(25);
            BeginAttempt();
        }
    }
    void Activate()
    {
        if (activated || bottle == null || !bottle.Full) return;
        activated = true;
        running = false;
        message.text = "BOTTLE FULL - ENERGY READY";
        core.Burst(true);
        if (interaction != null) interaction.Exit();
    }
}

}
