using UnityEngine;

public class StormCrystalShooter : MonoBehaviour
{
    // Crystal and mechanism references.
    public StormCrystal crystal;
    public StormEngineCore core;
    public Transform source;

    // Crystal lighting.
    public Renderer crystalBody;
    public Material chargedMaterial;
    public Light glow;

    // Electric ball settings.
    public Transform shootPoint;
    public StormElectricBall ballPrefab;

    [Min(0.1f)] public float shotInterval = 1f;
    [Min(0.1f)] public float attackRange = 8f;

    public bool IsLit { get; private set; }

    private float timer;

    // Disable the crystal light initially.
    void Start()
    {
        glow.enabled = false;
    }

    // Activate shooting once the crystal is fully pushed.
    void Update()
    {
        if (Time.timeScale == 0f)
            return;

        if (!crystal.IsComplete || crystal.IsMoving)
            return;

        if (!IsLit)
            LightUp();

        timer -= Time.deltaTime;

        if (timer <= 0f)
            Shoot();
    }

    // Activate the crystal's glowing material and light.
    void LightUp()
    {
        IsLit = true;
        crystalBody.sharedMaterial = chargedMaterial;
        glow.enabled = true;
    }

    // Create an electric ball and assign its target.
    void Shoot()
    {
        StormElectricBall ball = Instantiate(
            ballPrefab, shootPoint.position, shootPoint.rotation);

        ball.launcher = this;
        ball.target = FindTarget();
        ball.source = source;
        ball.range = attackRange * 2f;

        timer = shotInterval;
    }

    // Find the nearest enemy within the attack radius.
    public Collider FindTarget()
    {
        Collider closestEnemy = null;
        float nearestDistance = attackRange;

        // Detect nearby objects within the attack radius.
        Collider[] nearbyObjects = Physics.OverlapSphere(
            transform.position, attackRange,
            ~0, QueryTriggerInteraction.Ignore);

        foreach (Collider body in nearbyObjects)
        {
            // Ignore objects that are not valid enemies.
            if (StormEngineCore.GetEnemy(body) == null)
                continue;

            // Calculate the distance to the enemy.
            float distance = Vector3.Distance(
                transform.position,
                body.ClosestPoint(transform.position));

            // Select the enemy closest to the crystal.
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                closestEnemy = body;
            }
        }

        return closestEnemy;
    }
}
