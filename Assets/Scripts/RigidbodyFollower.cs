using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(Rigidbody))]
public class RigidbodyFollower : MonoBehaviour
{
    public NavMeshAgent agent;          // The AI agent to follow
    public float wallCheckDistance = 0.5f;
    public float wallAvoidStrength = 3f;
    public LayerMask wallMask;          // Assign to your "Wall" layer or Default

    private Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
    }

    void FixedUpdate()
    {
        if (agent == null) return;

        // Desired movement toward agent
        Vector3 desiredDir = (agent.nextPosition - rb.position).normalized;
        Vector3 moveDir = desiredDir;

        // Wall check: raycast forward from the Rigidbody
        if (Physics.Raycast(rb.position, rb.rotation * Vector3.forward, out RaycastHit hit, wallCheckDistance, wallMask))
        {
            // Steer slightly away from wall
            Vector3 avoidDir = Vector3.Cross(hit.normal, Vector3.up).normalized;
            moveDir = (desiredDir + avoidDir * wallAvoidStrength).normalized;
        }

        // Move Rigidbody toward agent
        Vector3 targetPos = rb.position + moveDir * agent.speed * Time.fixedDeltaTime;
        rb.MovePosition(targetPos);

        // Keep the current rotation - don't change it
        // The rotation is preserved as set in the constraints
    }
}
