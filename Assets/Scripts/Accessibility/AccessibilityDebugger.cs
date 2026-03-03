using UnityEngine;
using UnityEngine.InputSystem;

namespace Accessibility
{
    /// <summary>
    /// Debug utility for testing and visualizing the XR Accessibility System
    /// Shows controller positions, modes, and provides testing controls
    /// </summary>
    public class AccessibilityDebugger : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private XRAccessibilityManager accessibilityManager;
        [SerializeField] private UnityEngine.InputSystem.XR.TrackedPoseDriver rightTrackedDriver;
        [SerializeField] private UnityEngine.InputSystem.XR.TrackedPoseDriver leftTrackedDriver;
        
        [Header("Debug Display")]
        [SerializeField] private bool showOnScreenDebug = true;
        [SerializeField] private bool showGizmos = true;
        [SerializeField] private KeyCode debugToggleKey = KeyCode.F1;
        
        private bool debugEnabled = true;
        private GUIStyle guiStyle;

        private void Start()
        {
            // Auto-find references if not set
            if (accessibilityManager == null)
            {
                accessibilityManager = FindObjectOfType<XRAccessibilityManager>();
            }

            // Setup GUI style
            guiStyle = new GUIStyle();
            guiStyle.fontSize = 16;
            guiStyle.normal.textColor = Color.white;
            guiStyle.padding = new RectOffset(10, 10, 10, 10);
        }

        private void Update()
        {
            // Toggle debug display
            if (Keyboard.current != null && Keyboard.current[Key.F1].wasPressedThisFrame)
            {
                debugEnabled = !debugEnabled;
            }
        }

        private void OnGUI()
        {
            if (!showOnScreenDebug || !debugEnabled)
                return;

            if (accessibilityManager == null)
            {
                GUI.Label(new Rect(10, 10, 400, 30), "XRAccessibilityManager not found!", guiStyle);
                return;
            }

            // Display current mode and instructions
            float y = 10;
            float lineHeight = 25;
            
            GUI.Label(new Rect(10, y, 400, 30), $"=== XR Accessibility Debug ===", guiStyle);
            y += lineHeight;
            
            GUI.Label(new Rect(10, y, 400, 30), $"Mode: {accessibilityManager.GetMode()}", guiStyle);
            y += lineHeight;
            
            GUI.Label(new Rect(10, y, 400, 30), $"Mirror Axis: {accessibilityManager.GetMirrorAxisMode()}", guiStyle);
            y += lineHeight;
            
            GUI.Label(new Rect(10, y, 400, 30), "---", guiStyle);
            y += lineHeight;
            
            // Controller positions
            if (rightTrackedDriver != null)
            {
                Transform right = rightTrackedDriver.transform;
                GUI.Label(new Rect(10, y, 550, 30), 
                    $"Right: Pos={right.localPosition:F2} Rot={right.localRotation.eulerAngles:F0}", 
                    guiStyle);
                y += lineHeight;
            }
            
            if (leftTrackedDriver != null)
            {
                Transform left = leftTrackedDriver.transform;
                GUI.Label(new Rect(10, y, 550, 30), 
                    $"Left: Pos={left.localPosition:F2} Rot={left.localRotation.eulerAngles:F0}", 
                    guiStyle);
                y += lineHeight;
            }
            
            GUI.Label(new Rect(10, y, 400, 30), "---", guiStyle);
            y += lineHeight;
            
            // Controls
            GUI.Label(new Rect(10, y, 400, 30), "Controls:", guiStyle);
            y += lineHeight;
            
            GUI.Label(new Rect(10, y, 450, 30), "  VR Button - Cycle modes (if action assigned)", guiStyle);
            y += lineHeight;
            
            GUI.Label(new Rect(10, y, 400, 30), "  F1 - Toggle this debug display", guiStyle);
            y += lineHeight;
            
            // Mode descriptions
            GUI.Label(new Rect(10, y, 400, 30), "---", guiStyle);
            y += lineHeight;
            
            GUI.Label(new Rect(10, y, 400, 30), "Modes:", guiStyle);
            y += lineHeight;
            
            GUI.Label(new Rect(10, y, 400, 30), "  Default - Normal tracking", guiStyle);
            y += lineHeight;
            
            GUI.Label(new Rect(10, y, 450, 30), "  Switch - Right frozen, Left mirrors live right", guiStyle);
            y += lineHeight;
            
            GUI.Label(new Rect(10, y, 400, 30), "  Mirror - Right normal, Left mirrors right", guiStyle);
        }

        private void OnDrawGizmos()
        {
            if (!showGizmos || !debugEnabled)
                return;

            // Draw controller indicators
            if (rightTrackedDriver != null)
            {
                Transform right = rightTrackedDriver.transform;
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(right.position, 0.03f);
                Gizmos.DrawRay(right.position, right.forward * 0.1f);
            }

            if (leftTrackedDriver != null)
            {
                Transform left = leftTrackedDriver.transform;
                Gizmos.color = Color.blue;
                Gizmos.DrawWireSphere(left.position, 0.03f);
                Gizmos.DrawRay(left.position, left.forward * 0.1f);
            }

            // Draw connection line when mirroring
            if (accessibilityManager != null && 
                accessibilityManager.GetMode() != XRAccessibilityManager.ControlMode.Default &&
                rightTrackedDriver != null && leftTrackedDriver != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawLine(rightTrackedDriver.transform.position, leftTrackedDriver.transform.position);
            }
        }
    }
}
