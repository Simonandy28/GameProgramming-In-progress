using UnityEngine;
using UnityEngine.AI;

// A simple enemy for the optional demonstration scene; no shared enemy/player files change.
[RequireComponent(typeof(NavMeshAgent), typeof(Health), typeof(StormEngineTarget))]
public class StormEngineDemoEnemy : MonoBehaviour
{
    private NavMeshAgent agent;
    private PlayerMovement player;
    private Health health;
    private float nextAttack;
    void Start() { agent = GetComponent<NavMeshAgent>(); health = GetComponent<Health>(); player = FindAnyObjectByType<PlayerMovement>(); }
    void Update() {
        if (!player || !health.IsAlive || !agent.isOnNavMesh) return;
        agent.SetDestination(player.transform.position);
        if (Vector3.Distance(transform.position, player.transform.position) > 2.5f || Time.time < nextAttack) return;
        var hp = player.GetComponent<Health>();
        if (hp) hp.TakeDamage(1);
        nextAttack = Time.time + 2f;
    }
}
