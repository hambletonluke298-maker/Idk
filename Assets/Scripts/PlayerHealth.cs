using TMPro;
using UnityEngine;
using System.Collections;

public class PlayerHealth : MonoBehaviour
{
    [Header("Health")]
    public float health = 100f;
    public TextMeshPro HealthText;
    private const float HEALTH_MIN = 0f;
    private const float HEALTH_MAX = 100f;

    [Header("Movement/Physics")]
    public Rigidbody playerRigidbody;
    public Transform respawnTransform;

    [Header("Respawn UX")]
    public GameObject[] objectsToDisable;

    // ---- Public API ----

    public void TakeDamage(float amount)
    {
        if (amount < 0) amount = -amount;

        health = Mathf.Clamp(health - amount, HEALTH_MIN, HEALTH_MAX);
        if (HealthText != null)
            HealthText.text = Mathf.RoundToInt(health).ToString();

        if (health <= 0f)
            OnDeath();
    }

    public void ApplyDamageRPC(float amount, Vector3 forceDir, float forceMagnitude)
    {
        TakeDamage(amount);

        if (playerRigidbody != null && forceMagnitude > 0f)
            playerRigidbody.AddForce(forceDir.normalized * forceMagnitude, ForceMode.Impulse);
    }

    public void SetHealth(float newHealth)
    {
        health = Mathf.Clamp(newHealth, HEALTH_MIN, HEALTH_MAX);
        if (HealthText != null)
            HealthText.text = Mathf.RoundToInt(health).ToString();
    }

    // ---- Internals ----

    private void OnDeath()
    {
        Respawn();
    }

    private void Respawn()
    {
        health = HEALTH_MAX;
        if (HealthText != null)
            HealthText.text = Mathf.RoundToInt(health).ToString();

        StartCoroutine(TeleportAndWait());
    }

    private IEnumerator TeleportAndWait()
    {
        if (objectsToDisable != null)
        {
            foreach (var obj in objectsToDisable)
                if (obj != null) obj.SetActive(false);
        }

        Vector3 targetPosition = respawnTransform != null ? respawnTransform.position : Vector3.zero;

        if (playerRigidbody != null)
        {
            playerRigidbody.isKinematic = true;
#if UNITY_6000_0_OR_NEWER
            playerRigidbody.linearVelocity = Vector3.zero;
#else
            playerRigidbody.velocity = Vector3.zero;
#endif
            playerRigidbody.angularVelocity = Vector3.zero;
            playerRigidbody.position = targetPosition;
            playerRigidbody.MovePosition(targetPosition);
        }
        else
        {
            transform.position = targetPosition;
        }

        yield return new WaitForSeconds(0.5f);

        if (objectsToDisable != null)
        {
            foreach (var obj in objectsToDisable)
                if (obj != null) obj.SetActive(true);
        }

        yield return new WaitForSeconds(0.5f);

        if (playerRigidbody != null)
            playerRigidbody.isKinematic = false;
    }
}
