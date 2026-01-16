using UnityEngine;

public class trainlerptopointlikefollow : MonoBehaviour
{
    public float speed = 2f;
    public float rotationSpeed = 5f;
    public Transform targetPoint;
    public float obstacleAvoidDistance = 1.0f; // How far to check for obstacles
    public float avoidStrength = 2.0f; // How strongly to avoid obstacles
    public float stuckTimeThreshold = 0.5f; // How long to consider being stuck before "bumping"
    public float bumpTurnAngle = 90f; // How much to turn when bumping (degrees)
    public float bumpDuration = 0.5f; // How long to keep bumping before retrying target

    private float stuckTimer = 0f;
    private bool isBumping = false;
    private float bumpTimer = 0f;
    private Vector3 bumpDirection;

    void Update()
    {
        if (targetPoint == null) return;

        Vector3 directionToTarget = (targetPoint.position - transform.position).normalized;
        float distanceToTarget = Vector3.Distance(transform.position, targetPoint.position);

        // If currently bumping, continue bumping for bumpDuration
        if (isBumping)
        {
            bumpTimer += Time.deltaTime;
            Vector3 newPosition = transform.position + bumpDirection * speed * Time.deltaTime;
            transform.position = newPosition;

            // Rotate towards bump direction
            Quaternion bumpRot = Quaternion.LookRotation(bumpDirection, Vector3.up);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                bumpRot,
                rotationSpeed * Time.deltaTime
            );

            if (bumpTimer >= bumpDuration)
            {
                isBumping = false;
                bumpTimer = 0f;
            }
            return;
        }

        // Raycast to check for obstacles between current position and target
        RaycastHit hit;
        Vector3 moveDirection = directionToTarget;

        bool blocked = Physics.Raycast(transform.position, directionToTarget, out hit, Mathf.Min(obstacleAvoidDistance, distanceToTarget));

        if (blocked)
        {
            // Try to steer around like a Roomba: pick a random side if both are blocked, or the clear side
            Vector3 right = Vector3.Cross(Vector3.up, directionToTarget).normalized;
            Vector3 left = -right;

            bool rightClear = !Physics.Raycast(transform.position, right, obstacleAvoidDistance * 0.5f);
            bool leftClear = !Physics.Raycast(transform.position, left, obstacleAvoidDistance * 0.5f);

            if (rightClear && !leftClear)
            {
                moveDirection = Quaternion.AngleAxis(bumpTurnAngle, Vector3.up) * directionToTarget;
            }
            else if (leftClear && !rightClear)
            {
                moveDirection = Quaternion.AngleAxis(-bumpTurnAngle, Vector3.up) * directionToTarget;
            }
            else if (rightClear && leftClear)
            {
                // Pick a random side to turn
                float sign = Random.value > 0.5f ? 1f : -1f;
                moveDirection = Quaternion.AngleAxis(sign * bumpTurnAngle, Vector3.up) * directionToTarget;
            }
            else
            {
                // Both sides blocked, start bumping (back up and turn)
                stuckTimer += Time.deltaTime;
                if (stuckTimer > stuckTimeThreshold)
                {
                    isBumping = true;
                    stuckTimer = 0f;
                    bumpTimer = 0f;
                    // Back up and turn randomly
                    float sign = Random.value > 0.5f ? 1f : -1f;
                    bumpDirection = Quaternion.AngleAxis(sign * bumpTurnAngle, Vector3.up) * -directionToTarget;
                }
                // Don't move forward while stuck
                moveDirection = Vector3.zero;
            }
        }
        else
        {
            stuckTimer = 0f; // Reset stuck timer if not blocked
        }

        // Always prioritize moving toward the target if possible
        if (moveDirection != Vector3.zero)
        {
            Vector3 newPosition = transform.position + moveDirection.normalized * speed * Time.deltaTime;
            // Clamp movement so we don't overshoot the target
            if (Vector3.Distance(newPosition, targetPoint.position) > distanceToTarget)
                newPosition = targetPoint.position;

            transform.position = newPosition;

            // Slerp rotation towards the direction we're moving
            Quaternion targetRot = Quaternion.LookRotation(moveDirection, Vector3.up);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRot,
                rotationSpeed * Time.deltaTime
            );
        }
        else
        {
            // If blocked, still try to rotate towards the target
            Quaternion lookAtTarget = Quaternion.LookRotation(directionToTarget, Vector3.up);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                lookAtTarget,
                rotationSpeed * Time.deltaTime
            );
        }
    }
}
