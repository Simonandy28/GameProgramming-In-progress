using UnityEngine;
using System.Collections.Generic;

public class StormEngineCore : MonoBehaviour
{
    // Crystals required to activate the mechanism.
    public StormCrystal[] crystals;

    // Charged materials.
    public Renderer[] bodyParts;
    public Material chargedBody;
    public Renderer platform;
    public Material chargedPlatform;

    // Visual effects.
    public Light glow;
    public LineRenderer beam;
    public LineRenderer shockwave;
    public CrystalFluxFloatingBlock[] fragments;

    // Shockwave settings.
    [Min(0.1f)] public float pulseInterval = 3f;
    [Min(0.1f)] public float waveTime = 0.8f;
    [Min(0.1f)] public float damageRadius = 8f;
    [Min(0f)] public float damage = 1.5f;

    public bool IsActive { get; private set; }

    private float sincePulse;

    // Store fractional damage because Health accepts integers.
    private static Dictionary<IDamageable, float> remainingDamage =
        new Dictionary<IDamageable, float>();


    // Disable all activation effects at the beginning.
    void Start()
    {
        glow.enabled = false;
        beam.enabled = false;
        shockwave.enabled = false;

        foreach (CrystalFluxFloatingBlock fragment in fragments)
            fragment.enabled = false;
    }


    // Wait for crystal completion and generate repeated shockwaves.
    void Update()
    {
        if (!IsActive)
        {
            if (!AllCrystalsReady())
                return;

            Activate();
        }

        sincePulse += Time.deltaTime;

        if (sincePulse >= pulseInterval)
            Pulse();

        DrawShockwave();
    }


    // Check whether every crystal has finished moving.
    bool AllCrystalsReady()
    {
        foreach (StormCrystal crystal in crystals)
        {
            if (!crystal.IsComplete || crystal.IsMoving)
                return false;
        }

        return true;
    }


    // Activate the central Storm Engine structure.
    void Activate()
    {
        IsActive = true;

        foreach (Renderer part in bodyParts)
            part.sharedMaterial = chargedBody;

        platform.sharedMaterial = chargedPlatform;

        glow.enabled = true;
        beam.enabled = true;

        foreach (CrystalFluxFloatingBlock fragment in fragments)
            fragment.enabled = true;

        // Generate the first shockwave immediately.
        Pulse();
    }


    // Draw an expanding and fading circular shockwave.
    void DrawShockwave()
    {
        float progress = Mathf.Clamp01(sincePulse / waveTime);

        shockwave.enabled = progress < 1f;

        if (!shockwave.enabled)
            return;

        float radius = damageRadius * progress;

        Color color = new Color(0.1f, 2f, 3f, 1f - progress);

        shockwave.startColor = color;
        shockwave.endColor = color;

        for (int i = 0; i < shockwave.positionCount; i++)
        {
            float angle = i * 2f * Mathf.PI / shockwave.positionCount;

            Vector3 direction = new Vector3(
                Mathf.Cos(angle), 0f, Mathf.Sin(angle));

            shockwave.SetPosition(i, direction * radius);
        }
    }


    // Damage all enemies within the shockwave radius.
    public void Pulse()
    {
        if (!IsActive)
            return;

        sincePulse = 0f;

        // Prevent enemies with multiple colliders from taking extra damage.
        HashSet<IDamageable> damagedEnemies = new HashSet<IDamageable>();

        Collider[] nearbyObjects = Physics.OverlapSphere(
            transform.position, damageRadius,
            ~0, QueryTriggerInteraction.Ignore);

        foreach (Collider body in nearbyObjects)
        {
            IDamageable enemy = GetEnemy(body);

            if (enemy != null && damagedEnemies.Add(enemy))
                DamageEnemy(enemy, damage);
        }
    }


    // Identify living enemies using the team's tag and health system.
    public static IDamageable GetEnemy(Collider body)
    {
        IDamageable enemy = body.GetComponentInParent<IDamageable>();
        Component owner = enemy as Component;

        // Ignore objects without health and enemies that are already dead.
        if (owner == null || !enemy.IsAlive)
            return null;

        // Never target allies or players.
        if (owner.CompareTag("Ally") || owner.CompareTag("Player"))
            return null;

        // Handle towers using the team's existing tower system.
        TowerBehavior tower = body.GetComponentInParent<TowerBehavior>();

        if (tower != null)
        {
            if (tower.IsDestroyed || body != tower.activeCollider)
                return null;

            return tower.CompareTag("Enemy") ? enemy : null;
        }

        // Check the enemy tag on the health object or its root.
        if (owner.CompareTag("Enemy") ||
            owner.transform.root.CompareTag("Enemy"))
        {
            return enemy;
        }

        return null;
    }


    // Convert fractional damage into whole-number damage.
    public static void DamageEnemy(IDamageable enemy, float amount)
    {
        remainingDamage.TryGetValue(enemy, out float remainder);

        float totalDamage = remainder + amount;
        int wholeDamage = Mathf.FloorToInt(totalDamage);

        remainingDamage[enemy] = totalDamage - wholeDamage;

        if (wholeDamage > 0)
            enemy.TakeDamage(wholeDamage);

        // Remove stored damage when the enemy dies.
        if (!enemy.IsAlive)
            remainingDamage.Remove(enemy);
    }
}