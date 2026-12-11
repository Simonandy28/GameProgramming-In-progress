using UnityEngine;

// Add this only to enemies the Storm Engine should attack. Shared Health stays unchanged.
[DisallowMultipleComponent]
public class StormEngineTarget : MonoBehaviour
{
    public Health health;
    private float pendingDamage;
    public float currentHP => health ? health.currentHealth : 0f;
    public Vector3 AimPosition {
        get { var body = GetComponentInChildren<Collider>(); return body ? body.bounds.center : transform.position + Vector3.up; }
    }
    void Awake() { if (!health) health = GetComponentInParent<Health>(); }
    public void Damaged(float amount) {
        if (!health || !health.IsAlive || amount <= 0f) return;
        pendingDamage += amount;
        int wholeDamage = Mathf.FloorToInt(pendingDamage);
        if (wholeDamage == 0) return;
        pendingDamage -= wholeDamage;
        health.TakeDamage(wholeDamage);
    }
}
