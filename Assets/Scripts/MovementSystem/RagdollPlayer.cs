using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using easyInputs;

public class RagdollPlayer : MonoBehaviour
{
    private Quaternion originalRotation;
    
    private void Start()
    {
        originalRotation = transform.rotation;
    }

    private void Update()
    {
        if (EasyInputs.GetPrimaryButtonDown(HAND))
        {
            rb.freezeRotation = false;
           // rb.constraints = RigidbodyConstraints.None;
        }
        else
        {
            transform.rotation = originalRotation;
            rb.freezeRotation = true;
           // rb.constraints = RigidbodyConstraints.FreezeAll;
        }
    }

    public Rigidbody rb;
    public EasyHand HAND;
}