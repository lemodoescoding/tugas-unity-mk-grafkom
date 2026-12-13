using UnityEngine;
using UnityEngine.AI;

public class EnemyMovement : MonoBehaviour
{
 // Reference to the player's transform.
 public Transform player;

 // How far the player must move before the chase starts.
 public float moveThreshold = 0.1f;

 // Reference to the NavMeshAgent component for pathfinding.
 private NavMeshAgent navMeshAgent;

 private Vector3 playerStartPosition;
 private bool hasStartedChasing;

 // Start is called before the first frame update
 void Start()
    {
 // Get and store the NavMeshAgent component attached to this object.
        navMeshAgent = GetComponent<NavMeshAgent>();

 // Remember where the player started so the enemy can wait.
 if (player != null)
        {
            playerStartPosition = player.position;
        }

 // Hold still until the player moves.
        navMeshAgent.isStopped = true;
    }

 // Update is called once per frame.
 void Update()
    {
 // If there's no player reference, do nothing.
 if (player == null)
        {
            return;
        }

 // Wait until the player has moved away from the start position.
 if (!hasStartedChasing)
        {
 if (Vector3.Distance(player.position, playerStartPosition) < moveThreshold)
            {
                return;
            }

            hasStartedChasing = true;
            navMeshAgent.isStopped = false;
        }

 // Set the enemy's destination to the player's current position.
        navMeshAgent.SetDestination(player.position);
    }
}
