using UnityEngine;
using UnityEngine.AI;

// Temporary enemy for testing the Storm Engine.
[RequireComponent(typeof(NavMeshAgent), typeof(Health))]
public class StormEngineDemoEnemy : MonoBehaviour
{
    // Enemy components.
    private NavMeshAgent agent;
    private Health health;

    // Player references.
    private PlayerMovement player;
    private Health playerHealth;

    // Attack timing.
    private float nextAttackTime;

    // Get the required components and locate the player.
    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<Health>();

        player = FindAnyObjectByType<PlayerMovement>();

        if (player != null)
            playerHealth = player.GetComponent<Health>();
    }

    // Follow and attack the player.
    void Update()
    {
        // Stop if the player is missing or the enemy is dead.
        if (player == null || !health.IsAlive || !agent.isOnNavMesh)
            return;

        // Move towards the player.
        agent.SetDestination(player.transform.position);

        // Calculate the distance to the player.
        float distance = Vector3.Distance(
            transform.position, player.transform.position);

        // Attack when close enough and the cooldown has finished.
        if (distance <= 2.5f && Time.time >= nextAttackTime)
        {
            if (playerHealth != null)
                playerHealth.TakeDamage(1);

            nextAttackTime = Time.time + 2f;
        }
    }
}