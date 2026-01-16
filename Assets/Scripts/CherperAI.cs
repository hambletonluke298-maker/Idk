using UnityEngine;
using UnityEngine.AI;

public class CherperAI : MonoBehaviour
{
    public GameObject[] points;
    private int destPoint = 0;
    public NavMeshAgent agent;
    public string tagString;
    private bool chasing = false;
    public float chaseDistance = 10f;
    private float minDistance = float.MaxValue;
    public AudioSource chasingSound;
    private float lastAudioPlayTime = 0f;

    public float walkingSpeed = 3.5f;
    public float chaseSpeed = 6f;

    [Header("AI Settings")]
    public float increasedVisibilityFactor = 1.5f;
    public float fieldOfViewAngle = 60f;

    private Transform lastKnownPlayerPosition;
    private bool audioPlayed = false;
    private Vector3 lastSeenPlayerPosition;

    // Stuck detection variables
    private Vector3 lastPosition;
    private float stuckTimer = 0f;
    private const float stuckThreshold = 0.1f; // How little the AI must move to be considered stuck
    private const float stuckTimeLimit = 10f;  // How long before we consider it stuck

    void Start()
    {
        agent.speed = walkingSpeed;
        GotoNextPoint();
        lastPosition = transform.position;
        stuckTimer = 0f;
    }

    void GotoNextPoint()
    {
        if (points.Length == 0)
            return;

        destPoint = Random.Range(0, points.Length);
        agent.destination = points[destPoint].transform.position;
    }

    public void Chase(Transform targetObject)
    {
        if (targetObject != null)
        {
            lastKnownPlayerPosition = targetObject;
            lastSeenPlayerPosition = targetObject.position;
            chasing = true;
            agent.speed = chaseSpeed;

            if (Time.time - lastAudioPlayTime >= 5f)
            {
                chasingSound.Play();
                lastAudioPlayTime = Time.time;
            }
        }
        else
        {
            audioPlayed = false;
        }
    }

    bool IsPlayerVisible(GameObject targetObject)
    {
        Vector3 rayDirection = targetObject.transform.position - transform.position;

        float angleToTarget = Vector3.Angle(rayDirection, transform.forward);

        if (angleToTarget <= fieldOfViewAngle * 0.5f)
        {
            RaycastHit hit;
            if (Physics.Raycast(transform.position, rayDirection, out hit, chaseDistance * increasedVisibilityFactor))
            {
                if (hit.collider.gameObject == targetObject)
                {
                    return true;
                }
            }
        }

        return false;
    }

    void Update()
    {
        // --- Stuck detection logic ---
        float distanceMoved = Vector3.Distance(transform.position, lastPosition);
        if (distanceMoved < stuckThreshold)
        {
            stuckTimer += Time.deltaTime;
            if (stuckTimer >= stuckTimeLimit)
            {
                // Restart AI: reset path, pick new point, reset chasing, etc.
                agent.ResetPath();
                chasing = false;
                audioPlayed = false;
                agent.speed = walkingSpeed;
                GotoNextPoint();
                stuckTimer = 0f;
            }
        }
        else
        {
            stuckTimer = 0f;
        }
        lastPosition = transform.position;
        // --- End stuck detection ---

        GameObject[] targets = GameObject.FindGameObjectsWithTag(tagString);
        if (targets.Length > 0)
        {
            minDistance = float.MaxValue;
            foreach (GameObject targetObj in targets)
            {
                float distance = Vector3.Distance(transform.position, targetObj.transform.position);
                if (distance < minDistance && IsPlayerVisible(targetObj))
                {
                    minDistance = distance;
                    Chase(targetObj.transform);
                }
            }
        }

        if (chasing)
        {
            Vector3 rayDirection = lastKnownPlayerPosition.position - transform.position;
            RaycastHit hit;
            if (Physics.Raycast(transform.position, rayDirection, out hit, chaseDistance))
            {
                if (hit.collider.gameObject == lastKnownPlayerPosition.gameObject)
                {
                    agent.destination = lastKnownPlayerPosition.position;
                    if (!audioPlayed)
                    {
                        chasingSound.Play();
                        audioPlayed = true;
                    }
                }
                else
                {
                    if (!agent.pathPending && !agent.hasPath)
                    {
                        chasing = false;
                        audioPlayed = false;
                        agent.speed = walkingSpeed;
                        GotoNextPoint();
                    }
                }
            }
        }
        else if (!agent.pathPending && agent.remainingDistance < 0.5f)
        {
            GotoNextPoint();
        }
    }
}