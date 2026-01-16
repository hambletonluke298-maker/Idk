using UnityEngine;
using easyInputs;

public class FlashlightMnagewr : MonoBehaviour
{
    [Header("Flashlight Settings")]
    [Tooltip("The flashlight GameObject to toggle on/off")]
    public GameObject flashlightObject;
    
    [Header("Button Settings")]
    [Tooltip("Use Primary Button (X on left controller)")]
    public bool usePrimaryButton = true;
    
    [Tooltip("Use Secondary Button (Y on left controller)")]
    public bool useSecondaryButton = true;
    
    // Private variables to track button states
    private bool previousPrimaryState = false;
    private bool previousSecondaryState = false;
    
    void Start()
    {
        // Validate flashlight object assignment
        if (flashlightObject == null)
        {
            Debug.LogWarning("FlashlightMnagewr: No flashlight object assigned! Please assign a GameObject in the inspector.");
        }
    }
    
    void Update()
    {
        // Check for button presses on left hand controller
        CheckForToggleInput();
    }
    
    void CheckForToggleInput()
    {
        bool toggleRequested = false;
        
        // Check Primary Button (X) - only if enabled
        if (usePrimaryButton)
        {
            bool currentPrimaryState = EasyInputs.GetPrimaryButtonDown(EasyHand.LeftHand);
            
            // Detect button press (transition from false to true)
            if (currentPrimaryState && !previousPrimaryState)
            {
                toggleRequested = true;
                Debug.Log("Primary button (X) pressed on left controller - toggling flashlight");
            }
            
            previousPrimaryState = currentPrimaryState;
        }
        
        // Check Secondary Button (Y) - only if enabled
        if (useSecondaryButton)
        {
            bool currentSecondaryState = EasyInputs.GetSecondaryButtonDown(EasyHand.LeftHand);
            
            // Detect button press (transition from false to true)
            if (currentSecondaryState && !previousSecondaryState)
            {
                toggleRequested = true;
                Debug.Log("Secondary button (Y) pressed on left controller - toggling flashlight");
            }
            
            previousSecondaryState = currentSecondaryState;
        }
        
        // Toggle flashlight if button was pressed
        if (toggleRequested)
        {
            ToggleFlashlight();
        }
    }
    
    void ToggleFlashlight()
    {
        if (flashlightObject != null)
        {
            bool newState = !flashlightObject.activeSelf;
            flashlightObject.SetActive(newState);
            
            Debug.Log($"Flashlight toggled: {(newState ? "ON" : "OFF")}");
        }
        else
        {
            Debug.LogError("FlashlightMnagewr: Cannot toggle flashlight - no GameObject assigned!");
        }
    }
    
    /// <summary>
    /// Public method to manually toggle the flashlight (can be called from other scripts)
    /// </summary>
    public void ManualToggle()
    {
        ToggleFlashlight();
    }
    
    /// <summary>
    /// Public method to turn the flashlight on
    /// </summary>
    public void TurnOn()
    {
        if (flashlightObject != null)
        {
            flashlightObject.SetActive(true);
            Debug.Log("Flashlight turned ON");
        }
    }
    
    /// <summary>
    /// Public method to turn the flashlight off
    /// </summary>
    public void TurnOff()
    {
        if (flashlightObject != null)
        {
            flashlightObject.SetActive(false);
            Debug.Log("Flashlight turned OFF");
        }
    }
    
    /// <summary>
    /// Check if the flashlight is currently on
    /// </summary>
    public bool IsFlashlightOn()
    {
        return flashlightObject != null && flashlightObject.activeSelf;
    }
}