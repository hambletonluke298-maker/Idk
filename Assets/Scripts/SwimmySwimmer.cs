using System.Collections;
using UnityEngine;
using UnityEngine.XR;

public class SwimmySwimmer : MonoBehaviour
{
    private InputDevice egp;
    private InputDevice egq;

    public Rigidbody GorillaPlayer;
    public float Speed;
    public bool IsZeroG = true;
    public bool IsSwimming;
    public string TagToDetect;
    public float intensity;

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.CompareTag(TagToDetect))
        {
            IsSwimming = true;
            if (IsZeroG)
            {
                GorillaPlayer.useGravity = false;
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.gameObject.CompareTag(TagToDetect))
        {
            IsSwimming = false;
            if (IsZeroG)
            {
                GorillaPlayer.useGravity = true;
            }
        }
    }

    private void FixedUpdate()
    {
        if (IsSwimming)
        {
            GorillaPlayer.AddForce(Vector3.up * Speed * intensity * Time.fixedDeltaTime, ForceMode.Acceleration);
        }
    }
}
