using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SetActives : MonoBehaviour
{
    public GameObject[] Enable;
    public GameObject[] Disable;

    [Tooltip("If true, use 'MainCamera' tag instead of 'HandTag'")]
    public bool useMainCameraTag = false;

    void OnTriggerEnter(Collider other)
    {
        string tagToCheck = useMainCameraTag ? "MainCamera" : "HandTag";
        if (other.gameObject.CompareTag(tagToCheck))
        {
            foreach (GameObject e in Enable)
            {
                e.SetActive(true);
            }
            foreach (GameObject d in Disable)
            {
                d.SetActive(false);
            }
        }
    }

    void Update()
    {

    }
}
