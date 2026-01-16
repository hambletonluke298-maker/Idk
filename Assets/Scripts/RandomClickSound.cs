using System.Collections;
using UnityEngine;

public class RandomClickSound : MonoBehaviour
{
    [Header("CHECK TOOLTIPS")]
    public string HandTag = "HandTag";

    public AudioClip[] possibleSounds;

    public AudioSource source;

    public float cooldownTime; 

    private bool canClick = true;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(HandTag) && canClick)
        {
            if (possibleSounds != null && possibleSounds.Length > 0 && source != null)
            {
                AudioClip randomClip = possibleSounds[Random.Range(0, possibleSounds.Length)];
                source.PlayOneShot(randomClip);
            }
            
            StartCoroutine(Cooldown());
        }
    }

    private IEnumerator Cooldown()
    {
        canClick = false;
        yield return new WaitForSeconds(cooldownTime);
        canClick = true;
    }
}