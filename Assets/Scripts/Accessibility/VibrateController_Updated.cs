using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

/// <summary>
/// Vibrate the XR Controller - Updated for Unity 2023 + XRI 3.x
/// This version works with both XRController and XRBaseController
/// </summary>
public class VibrateController_Updated : MonoBehaviour
{
    [Header("Vibration Settings")]
    public float strongVibrate = 0.75f;
    public float weakVibrate = 0.25f;

    private XRBaseController controller = null;

    private void Awake()
    {
        // In XRI 3.x, XRController inherits from XRBaseController
        // This works with both the legacy XRController and the new architecture
        controller = GetComponent<XRBaseController>();
        
        if (controller == null)
        {
            Debug.LogWarning($"[VibrateController] No XRBaseController found on {gameObject.name}. " +
                           "Haptic feedback will not work. Add an XRController component.");
        }
    }

    /// <summary>
    /// Send haptic impulse with custom amplitude and duration
    /// </summary>
    /// <param name="amplitude">Vibration strength (0-1)</param>
    /// <param name="duration">Duration in seconds</param>
    public void Vibrate(float amplitude, float duration)
    {
        if (controller != null)
        {
            controller.SendHapticImpulse(amplitude, duration);
        }
    }

    /// <summary>
    /// Send a weak vibration pulse
    /// </summary>
    public void VibrateWeak(float duration)
    {
        Vibrate(weakVibrate, duration);
    }

    /// <summary>
    /// Send a strong vibration pulse
    /// </summary>
    public void VibrateStrong(float duration)
    {
        Vibrate(strongVibrate, duration);
    }

    /// <summary>
    /// Quick weak pulse (useful for UI feedback)
    /// </summary>
    public void QuickPulseWeak()
    {
        VibrateWeak(0.1f);
    }

    /// <summary>
    /// Quick strong pulse (useful for action confirmation)
    /// </summary>
    public void QuickPulseStrong()
    {
        VibrateStrong(0.2f);
    }
}
