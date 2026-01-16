using UnityEngine;

public class DisableIfObjectIsFurtherThan20Meterrs : MonoBehaviour
{
    [Tooltip("The target GameObject to check distance from this GameObject.")]
    public GameObject targetObject;

    [Tooltip("The GameObject used as a reference point to guess if it's 20m away.")]
    public GameObject referenceObject;

    [Tooltip("Distance threshold in meters.")]
    public float distanceThreshold = 20f;

    void Update()
    {
        // If either the target or reference object is not assigned, do nothing
        if (targetObject == null || referenceObject == null)
            return;

        // Calculate the distance between the reference object and the target object
        float distance = Vector3.Distance(referenceObject.transform.position, targetObject.transform.position);

        // If the distance is greater than the threshold, disable this GameObject
        if (distance > distanceThreshold)
        {
            gameObject.SetActive(false);
        }
        else
        {
            gameObject.SetActive(true);
        }
    }
}
