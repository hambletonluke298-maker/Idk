using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class LegProceduralAnims : MonoBehaviour
{
    public Transform hips;
    [Space(5)]
    public Transform leftTarg;
    public Transform rightTarg;
    [Space(5)]
    public Transform leftRay;
    public Transform rightRay;

    [Header("Movement Settings")]
    public float moveSpeed = 5f;
    public float accelerationTime = 0.3f;
    public float decelerationTime = 0.2f;
    public bool isLStepping;

    [Header("Step Settings")]
    public float stepHeight = 0.3f;
    public float rayDistance = 2f;
    public float stepDistance = 0.5f;
    public float heightAdditive = 0.2f;
    public LayerMask groundLayer;

    [Header("Natural Movement")]
    public float footGlueStrength = 8f;
    public float stepRandomization = 0.1f;
    public float weightShiftAmount = 0.15f;
    public float balanceAdjustSpeed = 3f;
    public AnimationCurve stepCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    public AnimationCurve heightCurve = new AnimationCurve(
        new Keyframe(0, 0),
        new Keyframe(0.5f, 1),
        new Keyframe(1, 0)
    );

    private Vector3 leftFootPosition;
    private Vector3 rightFootPosition;
    private Quaternion leftFootRotation;
    private Quaternion rightFootRotation;
    private Vector3 leftFootOffset;
    private Vector3 rightFootOffset;
    private Vector3 leftFootVelocity;
    private Vector3 rightFootVelocity;
    private float leftFootAngleOffset;
    private float rightFootAngleOffset;
    private bool isMoving;
    private float currentVelocity;
    private Vector3 lastHipsPosition;
    private float timeSinceLastStep;
    private float weightBalance = 0.5f;
    private RaycastHit leftHit;
    private RaycastHit rightHit;

    private void Start()
    {
        leftFootPosition = leftTarg.transform.position;
        rightFootPosition = rightTarg.transform.position;
        lastHipsPosition = hips.position;
        leftFootOffset = Vector3.zero;
        rightFootOffset = Vector3.zero;
        leftFootAngleOffset = Vector3.SignedAngle(hips.forward, leftTarg.transform.forward, Vector3.up);
        rightFootAngleOffset = Vector3.SignedAngle(hips.forward, rightTarg.transform.forward, Vector3.up);
        UpdateFootRotations();
    }

    private void Update()
    {
        Vector3 hipsMovement = (hips.position - lastHipsPosition) / Time.deltaTime;
        float targetVelocity = hipsMovement.magnitude;
        float accelerationRate = targetVelocity > currentVelocity ? accelerationTime : decelerationTime;
        currentVelocity = Mathf.Lerp(currentVelocity, targetVelocity, Time.deltaTime / accelerationRate);

        bool leftGrounded = Physics.Raycast(leftRay.position, Vector3.down, out leftHit, rayDistance, groundLayer);
        bool rightGrounded = Physics.Raycast(rightRay.position, Vector3.down, out rightHit, rayDistance, groundLayer);

        float leftDistance = Vector3.Distance(leftHit.point + leftFootOffset, leftFootPosition);
        float rightDistance = Vector3.Distance(rightHit.point + rightFootOffset, rightFootPosition);

        UpdateWeightBalance();

        if (!isMoving)
        {
            timeSinceLastStep += Time.deltaTime;
            float stepThreshold = stepDistance * (1f + weightBalance * weightShiftAmount);

            if (leftGrounded && leftDistance > stepThreshold && !isLStepping && timeSinceLastStep > 0.1f)
            {
                StartCoroutine(MoveFoot(true, leftHit));
                timeSinceLastStep = 0f;
            }
            else if (rightGrounded && rightDistance > stepThreshold && isLStepping && timeSinceLastStep > 0.1f)
            {
                StartCoroutine(MoveFoot(false, rightHit));
                timeSinceLastStep = 0f;
            }
            else
            {
                UpdateFootRotations();
                ApplyFootGluing();
            }
        }

        leftTarg.transform.position = Vector3.SmoothDamp(leftTarg.transform.position, leftFootPosition, ref leftFootVelocity, 1f / moveSpeed);
        rightTarg.transform.position = Vector3.SmoothDamp(rightTarg.transform.position, rightFootPosition, ref rightFootVelocity, 1f / moveSpeed);

        leftTarg.transform.localRotation = Quaternion.Lerp(leftTarg.transform.localRotation, leftFootRotation, Time.deltaTime * moveSpeed);
        rightTarg.transform.localRotation = Quaternion.Lerp(rightTarg.transform.localRotation, rightFootRotation, Time.deltaTime * moveSpeed);

        lastHipsPosition = hips.position;
    }

    private void UpdateWeightBalance()
    {
        Vector3 hipsLocalPos = transform.InverseTransformPoint(hips.position);
        float targetBalance = Mathf.InverseLerp(-weightShiftAmount, weightShiftAmount, hipsLocalPos.x);
        weightBalance = Mathf.Lerp(weightBalance, targetBalance, Time.deltaTime * balanceAdjustSpeed);
    }

    private void ApplyFootGluing()
    {
        if (leftHit.collider != null)
        {
            Vector3 targetPos = leftHit.point + Vector3.up * heightAdditive + leftFootOffset;
            leftFootPosition = Vector3.Lerp(leftFootPosition, targetPos, Time.deltaTime * footGlueStrength);
        }

        if (rightHit.collider != null)
        {
            Vector3 targetPos = rightHit.point + Vector3.up * heightAdditive + rightFootOffset;
            rightFootPosition = Vector3.Lerp(rightFootPosition, targetPos, Time.deltaTime * footGlueStrength);
        }
    }

    private void UpdateFootRotations()
    {
        Quaternion leftBaseRotation = Quaternion.LookRotation(hips.forward);
        leftFootRotation = leftBaseRotation * Quaternion.Euler(0, leftFootAngleOffset, 0);
        Quaternion rightBaseRotation = Quaternion.LookRotation(hips.forward);
        rightFootRotation = rightBaseRotation * Quaternion.Euler(0, rightFootAngleOffset, 0);
    }

    private IEnumerator MoveFoot(bool isLeft, RaycastHit hit)
    {
        isMoving = true;
        float elapsedTime = 0f;

        Vector3 startPos = isLeft ? leftFootPosition : rightFootPosition;
        Quaternion startRot = isLeft ? leftFootRotation : rightFootRotation;

        Vector3 randomOffset = Random.insideUnitSphere * stepRandomization;
        randomOffset.y = 0;

        if (isLeft) leftFootOffset = randomOffset;
        else rightFootOffset = randomOffset;

        Vector3 movementDirection = (hips.position - lastHipsPosition).normalized;
        Vector3 momentumOffset = movementDirection * (currentVelocity * 0.1f);
        Vector3 targetPos = hit.point + randomOffset + momentumOffset;

        Quaternion surfaceRotation = Quaternion.FromToRotation(Vector3.up, hit.normal);
        Quaternion baseRotation = Quaternion.LookRotation(hips.forward);
        float angleOffset = isLeft ? leftFootAngleOffset : rightFootAngleOffset;
        Quaternion targetRotation = surfaceRotation * baseRotation * Quaternion.Euler(0, angleOffset, 0);

        while (elapsedTime < 1f)
        {
            elapsedTime += Time.deltaTime * moveSpeed;
            float horizontalT = stepCurve.Evaluate(elapsedTime);
            float heightT = heightCurve.Evaluate(elapsedTime);
            float dynamicStepHeight = stepHeight * (1f + currentVelocity * 0.1f);
            float height = heightT * dynamicStepHeight;

            Vector3 newPosition = Vector3.Lerp(startPos, targetPos, horizontalT) + Vector3.up * height;
            Quaternion newRotation = Quaternion.Lerp(startRot, targetRotation, horizontalT);

            if (isLeft)
            {
                leftFootPosition = newPosition + new Vector3(0, heightAdditive, 0);
                leftFootRotation = newRotation;
            }
            else
            {
                rightFootPosition = newPosition + new Vector3(0, heightAdditive, 0);
                rightFootRotation = newRotation;
            }

            yield return null;
        }

        isMoving = false;
        isLStepping = !isLStepping;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawLine(leftRay.position, leftRay.position + Vector3.down * rayDistance);
        Gizmos.DrawLine(rightRay.position, rightRay.position + Vector3.down * rayDistance);

        if (Application.isPlaying)
        {
            Gizmos.color = Color.yellow;
            Vector3 weightPos = Vector3.Lerp(leftTarg.transform.position, rightTarg.transform.position, weightBalance);
            Gizmos.DrawWireSphere(weightPos, 0.1f);
        }
    }
}