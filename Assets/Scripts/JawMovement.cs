using UnityEngine;

public class JawMovement : MonoBehaviour
{
    private void Update()
    {
        if (audioSource != null && jaw != null)
        {
            float[] samples = new float[256];
            audioSource.GetOutputData(samples, 0);

            float sum = 0f;
            foreach (float sample in samples)
            {
                sum += Mathf.Abs(sample);
            }
            float averageVolume = sum / samples.Length;

            float volumeFactor = Mathf.Clamp(averageVolume * sensitivity, 0f, 1f);
            float jawAngle = Mathf.Lerp(minRotation, maxRotation, volumeFactor);

            jaw.transform.localRotation = Quaternion.Euler(jawAngle, 0f, 0f);
        }
    }

    public AudioSource audioSource;
    public GameObject jaw;
    public float minRotation;
    public float maxRotation;
    public float sensitivity;
    
    private float[] samples = new float[256];
}