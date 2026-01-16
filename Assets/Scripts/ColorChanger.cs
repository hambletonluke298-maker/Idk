using UnityEngine;

public class ColorChanger : MonoBehaviour
{
    public Color color1;
    public Color color2;
    
    private Renderer renderer;

    void Start()
    {
        renderer = GetComponent<Renderer>();
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("HandTag"))
        {
            renderer.material.SetColor("_BaseColor", color1);
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("HandTag"))
        {
            renderer.material.SetColor("_BaseColor", color2);
        }
    }
}