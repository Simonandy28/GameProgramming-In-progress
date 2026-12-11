using UnityEngine;

public class StormCrystalShooter : MonoBehaviour
{
    public StormCrystal crystal;
    public Renderer crystalBody;
    public Material chargedMaterial;
    public Light glow;
    public Transform shootPoint;
    public StormElectricBall ballPrefab;
    [Min(0.1f)] public float shotInterval = 1f;
    [Min(0.1f)] public float attackRange = 8f;
    public bool IsLit { get; private set; }
    private float timer;

    void Start() { glow.enabled = false; }

    void Update()
    {
        if (Time.timeScale == 0f || !crystal.IsComplete || crystal.IsMoving) return;
        if (!IsLit) LightUp();
        timer -= Time.deltaTime;
        if (timer <= 0f) Shoot();
    }

    void LightUp()
    {
        IsLit = true;
        crystalBody.sharedMaterial = chargedMaterial;
        glow.enabled = true;
    }

    void Shoot()
    {
        var ball = Instantiate(ballPrefab, shootPoint.position, shootPoint.rotation);
        ball.launcher = this;
        ball.target = FindTarget();
        var owner = GetComponentInParent<StormEngineInstaller>();
        ball.source = owner ? owner.transform : transform.parent;
        ball.range = attackRange * 2f;
        timer = shotInterval;
    }

    public StormEngineTarget FindTarget()
    {
        StormEngineTarget closestEnemy = null;
        float closestDistance = attackRange;
        foreach (var enemy in Object.FindObjectsByType<StormEngineTarget>())
        {
            if (enemy.currentHP <= 0f) continue;
            float distance = Vector3.Distance(transform.position, enemy.transform.position);
            if (distance >= closestDistance) continue;
            closestDistance = distance;
            closestEnemy = enemy;
        }
        return closestEnemy;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
