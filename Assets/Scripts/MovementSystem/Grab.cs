using UnityEngine;
using UnityEngine.InputSystem;
using easyInputs;

public class Grab : MonoBehaviour
{
    public InputActionProperty grabInputSource;
    public float radius;
    public LayerMask grabLayer;
    public AudioSource source;
    public float minPitch;
    public float maxPitch;

    public bool testGrab = false;

    private FixedJoint fixedJoint;
    private bool wasGripPressed;
    private Transform grabbedTransform;
    private Vector3 grabPositionOffset;
    private Rigidbody handRigidbody;

    private void Awake()
    {
        handRigidbody = GetComponent<Rigidbody>();
    }

    private void FixedUpdate()
    {
        float gripValue = grabInputSource.action.ReadValue<float>();
        bool isGripPressed = gripValue > 0.5f;

        if (testGrab) isGripPressed = true;

        if (isGripPressed && !wasGripPressed && fixedJoint == null && grabbedTransform == null)
        {
            Collider[] colliders = Physics.OverlapSphere(transform.position, radius, grabLayer);
            foreach (Collider collider in colliders)
            {
                if (collider.attachedRigidbody != null)
                {
                    fixedJoint = gameObject.AddComponent<FixedJoint>();
                    fixedJoint.connectedBody = collider.attachedRigidbody;

                    source.pitch = Random.Range(minPitch, maxPitch);
                    source.Play();
                    break;
                }
                else
                {
                    grabbedTransform = collider.transform;
                    grabPositionOffset = transform.position - grabbedTransform.position;
                    handRigidbody.isKinematic = true;
                    break;
                }
            }
        }
        else if (!isGripPressed && wasGripPressed)
        {
            if (fixedJoint != null)
            {
                Destroy(fixedJoint);
                fixedJoint = null;
            }

            if (grabbedTransform != null)
            {
                grabbedTransform = null;
                handRigidbody.isKinematic = false;
            }
        }

        if (grabbedTransform != null && fixedJoint == null)
        {
            handRigidbody.position = grabbedTransform.position + grabPositionOffset;
        }

        wasGripPressed = isGripPressed;
    }

    private void OnEnable() => grabInputSource.action.Enable();
    private void OnDisable() => grabInputSource.action.Disable();
}
