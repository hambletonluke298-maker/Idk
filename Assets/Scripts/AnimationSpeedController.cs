using UnityEngine;

public class AnimationSpeedController : MonoBehaviour
{
    public Transform objectTransform;

    private Vector3 previousPosition;

    public float maxSpeed = 10f;
    public float minSpeed = 0.1f; // Added minimum speed

    public Animator animator;

    private void Start()
    {
        previousPosition = objectTransform.position;
    }

    private void Update()
    {
        float speed = (objectTransform.position - previousPosition).magnitude / Time.deltaTime / maxSpeed;
        speed = Mathf.Max(minSpeed, speed); // Ensure speed is at least minSpeed
        animator.speed = speed;
        previousPosition = objectTransform.position;
    }
}
