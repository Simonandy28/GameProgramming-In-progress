using UnityEngine;

public class StormElectricBall : MonoBehaviour
{
    public StormCrystalShooter launcher;
    public Collider target;
    public Transform source;
    [Min(0.1f)] public float speed = 12f;
    [Min(0.1f)] public float range = 16f;
    [Min(0f)] public float damage = 1.5f;
    [Min(0.01f)] public float radius = 0.18f;
    private float travelled;
    private Vector3 direction;

    void Start()
    {
        direction = transform.forward;
    }

    void Update()
    {
        if (Time.timeScale == 0f)
            return;
        UpdateDirection();
        float step = Mathf.Min(speed * Time.deltaTime, range - travelled);
        if (TryHit(step))
        {
            Destroy(gameObject);
            return;
        }
        transform.position += direction * step;
        transform.Rotate(0f, 0f, 500f * Time.deltaTime);
        travelled += step;
        if (travelled >= range)
            Destroy(gameObject);
    }

    void UpdateDirection()
    {
        if (!target || StormEngineCore.GetEnemy(target) == null)
        {
            if (launcher)
                target = launcher.FindTarget();
            else
                target = null;
        }
        // No enemy: continue along the previous straight direction.
        if (!target)
            return;
        direction = (target.bounds.center - transform.position).normalized;
    }

    bool TryHit(float step)
    {
        var closest = new RaycastHit { distance = step + 1f };
        foreach (var hit in Physics.SphereCastAll(transform.position, radius,
                     direction, step, ~0, QueryTriggerInteraction.Ignore))
        {
            // Ignore the firing mechanism and the player.
            if (source && hit.transform.IsChildOf(source))
                continue;
            if (hit.collider.GetComponentInParent<PlayerMovement>())
                continue;
            if (hit.distance < closest.distance)
                closest = hit;
        }
        if (!closest.collider)
            return false;
        IDamageable enemy = StormEngineCore.GetEnemy(closest.collider);
        if (enemy != null)
            StormEngineCore.DamageEnemy(enemy, damage);
        return true;
    }
}
