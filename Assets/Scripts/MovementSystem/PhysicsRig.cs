using UnityEngine;

public class PhysicsRig : MonoBehaviour
{
	public Transform playerHead;

	public Transform leftController;

	public Transform rightController;

	public CapsuleCollider bodyCollider;

	public ConfigurableJoint leftHandJoint;

	public ConfigurableJoint rightHandJoint;

	private float bodyHeightMin;

	private float bodyHeightMax;

	private void FixedUpdate()
	{
            Vector3 headLocalPos = playerHead.localPosition;
            
            leftHandJoint.targetPosition = leftController.localPosition;
            leftHandJoint.targetRotation = leftController.localRotation;
            
            rightHandJoint.targetPosition = rightController.localPosition;
            rightHandJoint.targetRotation = rightController.localRotation;
            
            float clampedHeight = Mathf.Clamp(headLocalPos.y, bodyHeightMin, bodyHeightMax);
            bodyCollider.height = clampedHeight;
            bodyCollider.center = new Vector3(0f, clampedHeight * 0.5f, 0f);
	}
}
