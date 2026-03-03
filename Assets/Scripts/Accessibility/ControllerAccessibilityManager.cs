using UnityEngine;
using UnityEngine.InputSystem;

namespace Accessibility
{
    /// <summary>
    /// Manages accessibility modes for VR controllers in Unity 2023 + XRI 3.x
    /// Uses LateUpdate to override TrackedPoseDriver transforms for accessibility features
    /// </summary>
    public enum AccessibilityMode
    {
        Default,    // Normal tracking - both controllers track naturally
        Switch,     // Right controller frozen at current position, left mirrors frozen pose
        Mirror      // Right controller tracks naturally, left mirrors right in real-time
    }

    public class ControllerAccessibilityManager : MonoBehaviour
    {
        [Header("Controller References")]
        [Tooltip("Reference to the Right Hand Controller Transform (with TrackedPoseDriver)")]
        [SerializeField] private Transform rightController;
        
        [Tooltip("Reference to the Left Hand Controller Transform (with TrackedPoseDriver)")]
        [SerializeField] private Transform leftController;
        
        [Header("Settings")]
        [SerializeField] private AccessibilityMode currentMode = AccessibilityMode.Default;
        
        [Tooltip("Key to cycle through modes (for testing)")]
        [SerializeField] private KeyCode toggleKey = KeyCode.M;
        
        [Header("Mirror Settings")]
        [Tooltip("Offset to apply to mirrored position (useful for adjusting mirror placement)")]
        [SerializeField] private Vector3 mirrorOffset = Vector3.zero;
        
        [Tooltip("Additional rotation offset for mirrored controller")]
        [SerializeField] private Vector3 mirrorRotationOffset = Vector3.zero;
        
        // Frozen pose for Switch mode
        private Vector3 frozenRightPosition;
        private Quaternion frozenRightRotation;
        private bool rightControllerFrozen = false;
        
        // Store actual tracked poses before we modify them
        private Vector3 rightTrackedPosition;
        private Quaternion rightTrackedRotation;
        
        // Events for mode changes
        public delegate void ModeChangedHandler(AccessibilityMode newMode);
        public event ModeChangedHandler OnModeChanged;

        private void Awake()
        {
            ValidateReferences();
        }

        private void ValidateReferences()
        {
            if (rightController == null)
            {
                Debug.LogError("[ControllerAccessibilityManager] Right Controller reference is missing! Please assign it in the inspector.");
            }
            
            if (leftController == null)
            {
                Debug.LogError("[ControllerAccessibilityManager] Left Controller reference is missing! Please assign it in the inspector.");
            }
        }

        private void Update()
        {
            // Handle keyboard input for testing (remove in production or replace with UI)
            if (Keyboard.current != null && Keyboard.current[Key.M].wasPressedThisFrame)
            {
                CycleModes();
            }
            
            // Capture the real right controller pose BEFORE LateUpdate modifies it
            // TrackedPoseDriver updates in Update, so we capture the tracked pose here
            if (currentMode != AccessibilityMode.Default && rightController != null)
            {
                rightTrackedPosition = rightController.localPosition;
                rightTrackedRotation = rightController.localRotation;
            }
        }

        private void LateUpdate()
        {
            // Apply accessibility transformations AFTER TrackedPoseDriver has updated transforms
            // LateUpdate ensures we run after all Update() calls, including TrackedPoseDriver
            
            if (rightController == null || leftController == null)
                return;

            switch (currentMode)
            {
                case AccessibilityMode.Default:
                    ApplyDefaultMode();
                    break;
                    
                case AccessibilityMode.Switch:
                    ApplySwitchMode();
                    break;
                    
                case AccessibilityMode.Mirror:
                    ApplyMirrorMode();
                    break;
            }
        }

        private void ApplyDefaultMode()
        {
            // Do nothing - use native tracking from TrackedPoseDriver
            rightControllerFrozen = false;
        }

        private void ApplySwitchMode()
        {
            // Freeze right controller on first frame entering this mode
            if (!rightControllerFrozen)
            {
                frozenRightPosition = rightController.localPosition;
                frozenRightRotation = rightController.localRotation;
                rightControllerFrozen = true;
                Debug.Log($"[Accessibility] Right controller frozen at position: {frozenRightPosition}");
            }
            
            // Keep right controller at frozen position (override TrackedPoseDriver)
            rightController.localPosition = frozenRightPosition;
            rightController.localRotation = frozenRightRotation;
            
            // Mirror the frozen right pose to left controller
            MirrorPoseToLeft(frozenRightPosition, frozenRightRotation);
        }

        private void ApplyMirrorMode()
        {
            // Right controller continues to track normally (TrackedPoseDriver updates it)
            rightControllerFrozen = false;
            
            // Mirror current right pose to left controller in real-time
            MirrorPoseToLeft(rightTrackedPosition, rightTrackedRotation);
        }

        private void MirrorPoseToLeft(Vector3 rightPos, Quaternion rightRot)
        {
            // Mirror position across the X axis (left/right flip)
            // Assumes XR Rig forward is +Z, right is +X
            Vector3 mirroredPosition = new Vector3(-rightPos.x, rightPos.y, rightPos.z) + mirrorOffset;
            
            // Mirror rotation: flip around Y and Z axes to mirror the orientation
            Vector3 rightEuler = rightRot.eulerAngles;
            Quaternion mirroredRotation = Quaternion.Euler(
                rightEuler.x,
                -rightEuler.y + 180f,  // Flip Y axis
                -rightEuler.z          // Flip Z axis
            );
            
            // Apply additional rotation offset if configured
            if (mirrorRotationOffset != Vector3.zero)
            {
                mirroredRotation *= Quaternion.Euler(mirrorRotationOffset);
            }
            
            // Apply mirrored pose to left controller
            leftController.localPosition = mirroredPosition;
            leftController.localRotation = mirroredRotation;
        }

        /// <summary>
        /// Set the accessibility mode programmatically
        /// </summary>
        public void SetMode(AccessibilityMode mode)
        {
            if (currentMode != mode)
            {
                AccessibilityMode previousMode = currentMode;
                currentMode = mode;
                rightControllerFrozen = false; // Reset frozen state when changing modes
                
                Debug.Log($"[Accessibility] Mode changed: {previousMode} → {mode}");
                
                // Invoke event
                OnModeChanged?.Invoke(mode);
            }
        }

        /// <summary>
        /// Cycle to the next accessibility mode (for testing/UI)
        /// </summary>
        public void CycleModes()
        {
            int nextModeIndex = ((int)currentMode + 1) % System.Enum.GetValues(typeof(AccessibilityMode)).Length;
            SetMode((AccessibilityMode)nextModeIndex);
        }

        /// <summary>
        /// Get the current accessibility mode
        /// </summary>
        public AccessibilityMode GetCurrentMode()
        {
            return currentMode;
        }

        /// <summary>
        /// Manually freeze the right controller at its current position (for Switch mode)
        /// </summary>
        public void FreezeRightController()
        {
            SetMode(AccessibilityMode.Switch);
        }

        /// <summary>
        /// Unfreeze and return to default tracking
        /// </summary>
        public void ResetToDefault()
        {
            SetMode(AccessibilityMode.Default);
        }

        // Gizmos for debugging in Scene view
        private void OnDrawGizmos()
        {
            if (!Application.isPlaying || currentMode == AccessibilityMode.Default)
                return;

            // Draw frozen position indicator
            if (rightControllerFrozen && rightController != null)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(rightController.position, 0.02f);
            }

            // Draw mirror connection line
            if (currentMode != AccessibilityMode.Default && rightController != null && leftController != null)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawLine(rightController.position, leftController.position);
            }
        }
    }
}
