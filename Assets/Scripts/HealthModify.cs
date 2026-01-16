using UnityEngine;

public class HealthModify : MonoBehaviour
{
    public float healthToGive;

    [Space]
    public AudioSource modifySound;
    public float minPitch;
    public float maxPitch;

    [Space]
    public Rigidbody playerRb;
    public Transform hitPoint;
    public float hitForce;

    // If true, this object heals; if false, it damages
    public bool isHealing = false;

    private void OnTriggerEnter(Collider collision)
    {
        PlayerHealth playerHealth = collision.GetComponent<PlayerHealth>();
        if (playerHealth != null)
        {
            if (isHealing)
            {
                playerHealth.health += Mathf.Abs(healthToGive);
                if (playerHealth.HealthText != null)
                    playerHealth.HealthText.text = playerHealth.health.ToString();
            }
            else
            {
                playerHealth.TakeDamage(healthToGive);
            }
            PlayModifySound();

            if (playerRb != null && hitPoint != null)
            {
                playerRb.AddForce(hitPoint.forward * hitForce, ForceMode.Impulse);
            }
        }
    }

    private void PlayModifySound()
    {
        if (modifySound != null)
        {
            modifySound.pitch = Random.Range(minPitch, maxPitch);
            modifySound.Play();
        }
    }
}