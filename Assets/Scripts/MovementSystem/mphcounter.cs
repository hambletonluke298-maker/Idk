using UnityEngine;
using TMPro;

public class mphcounter : MonoBehaviour
{
    [Header("Target to Track")]
    public Rigidbody targetRigidbody; // Assign the Rigidbody of the object to track

    [Header("MPH Display")]
    public TMP_Text mphText; // Assign the TMP_Text in worldspace

    void Update()
    {
        if (targetRigidbody != null && mphText != null)
        {
            // Get velocity in meters per second
            float speedMps = targetRigidbody.linearVelocity.magnitude;
            // Convert to miles per hour (1 m/s = 2.23694 mph)
            float speedMph = speedMps * 2.23694f;
            mphText.text = $"{speedMph:F1} MPH";
        }
    }
}
