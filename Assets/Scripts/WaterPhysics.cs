using UnityEngine;

public class WaterPhysics : MonoBehaviour
{
	public Vector3 force;
	public float metalFloatStrength = 5f;
	public float hoverDamp = 2f;
	public float hoverHeight = 0.5f; // How high above the water surface the boat should hover

	private void OnTriggerStay(Collider other)
	{
		Rigidbody rb = other.attachedRigidbody;
		if (rb == null) return;

		// Only apply special floating physics to objects tagged "Metal"
		if (other.CompareTag("Metal"))
		{
			float waterSurfaceY = transform.position.y;
			float targetY = waterSurfaceY + hoverHeight;
			float currentY = rb.position.y;

			// Calculate how far the boat is from the target hover height
			float displacement = targetY - currentY;

			// Upward force proportional to how far below the hover height the boat is
			Vector3 floatForce = new Vector3(0, displacement * metalFloatStrength, 0);

			// Damping force to reduce oscillation and simulate water drag
			Vector3 velocity = rb.linearVelocity; // Use rb.velocity, not rb.linearVelocity
			Vector3 dampingForce = new Vector3(0, -velocity.y * hoverDamp, 0);

			rb.AddForce(floatForce + dampingForce, ForceMode.Acceleration);
		}
		// Only apply the generic force to objects that are NOT tagged "Metal"
		else if (other.CompareTag("Moolah"))
		{
			rb.AddForce(force, ForceMode.Force);
		}
		// Otherwise, do nothing for other objects
	}
}
