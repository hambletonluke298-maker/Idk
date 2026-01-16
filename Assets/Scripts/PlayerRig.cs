using UnityEngine;

public class PlayerRig : MonoBehaviour
{
	public Transform playerHead;

	public Transform leftController;

	public Transform rightController;

	public ConfigurableJoint headJoint;

	public ConfigurableJoint leftHandJoint;

	public ConfigurableJoint rightHandJoint;

	private void FixedUpdate()
	{
		headJoint.targetPosition = playerHead.localPosition;
		headJoint.targetRotation = playerHead.localRotation;
		leftHandJoint.targetPosition = leftController.localPosition;
		leftHandJoint.targetRotation = leftController.localRotation;
		rightHandJoint.targetPosition = rightController.localPosition;
		rightHandJoint.targetRotation = rightController.localRotation;
	}
}
