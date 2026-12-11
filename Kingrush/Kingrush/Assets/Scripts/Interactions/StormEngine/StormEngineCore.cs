using UnityEngine;
using GlowKeeper;

public class StormEngineCore : MonoBehaviour
{
    public StormCrystal[] crystals;
    public Renderer[] bodyParts;
    public Material chargedBody;
    public Renderer platform;
    public Material chargedPlatform;
    public Light glow;
    public LineRenderer beam;
    public LineRenderer shockwave;
    public CrystalFluxFloatingBlock[] fragments;
    [Min(0.1f)] public float pulseInterval = 3f;
    [Min(0.1f)] public float waveTime = 0.8f;
    [Min(0.1f)] public float damageRadius = 8f;
    [Min(0f)] public float damage = 1.5f;
    public bool IsActive { get; private set; }
    private float sincePulse;

    void Start()
    {
        glow.enabled = false;
        beam.enabled = false;
        shockwave.enabled = false;
        foreach (var fragment in fragments) fragment.enabled = false;
    }

    void Update()
    {
        if (!IsActive)
        {
            if (!AllCrystalsReady()) return;
            Activate();
        }
        sincePulse += Time.deltaTime;
        if (sincePulse >= pulseInterval) Pulse();
        DrawShockwave();
    }

    bool AllCrystalsReady()
    {
        foreach (var crystal in crystals)
            if (!crystal.IsComplete || crystal.IsMoving) return false;
        return true;
    }

    void Activate()
    {
        IsActive = true;
        foreach (var part in bodyParts) part.sharedMaterial = chargedBody;
        platform.sharedMaterial = chargedPlatform;
        glow.enabled = true;
        beam.enabled = true;
        foreach (var fragment in fragments) fragment.enabled = true;
        Pulse();
    }

    void DrawShockwave()
    {
        float progress = Mathf.Clamp01(sincePulse / waveTime);
        shockwave.enabled = progress < 1f;
        Color color = new Color(0.1f, 2f, 3f, 1f - progress);
        shockwave.startColor = color;
        shockwave.endColor = color;
        for (int i = 0; i < shockwave.positionCount; i++)
        {
            float angle = i * Mathf.PI * 2f / shockwave.positionCount;
            Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            shockwave.SetPosition(i, direction * damageRadius * progress);
        }
    }

    public void Pulse()
    {
        if (!IsActive) return;
        sincePulse = 0f;
        foreach (var enemy in Object.FindObjectsByType<StormEngineTarget>())
            if (Vector3.Distance(transform.position, enemy.transform.position) <= damageRadius)
                enemy.Damaged(damage);
    }
}
