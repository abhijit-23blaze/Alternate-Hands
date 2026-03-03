// XRAccessibilityManager.cs - Enhanced Version
// Based on working implementation with improvements for robustness and features
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using System;

namespace Accessibility
{
    /// <summary>
    /// Advanced XR Accessibility Manager for Unity 2023+ with TrackedPoseDriver
    /// Supports Default, Switch, and Mirror modes with proper rotation mirroring
    /// Uses both LateUpdate and Application.onBeforeRender for maximum override reliability
    /// </summary>
    public class XRAccessibilityManager : MonoBehaviour
    {
        [Header("Scene References (Required)")]
        [Tooltip("XR Origin transform - used as reference for mirroring across body midline")]
        public Transform xrOrigin;
        
        [Tooltip("Left hand TrackedPoseDriver - pose will be overridden in Switch/Mirror modes")]
        public UnityEngine.InputSystem.XR.TrackedPoseDriver leftTrackedDriver;
        
        [Tooltip("Right hand TrackedPoseDriver - pose will be frozen in Switch mode")]
        public UnityEngine.InputSystem.XR.TrackedPoseDriver rightTrackedDriver;

        [Header("Input Actions (Optional - for VR controller input)")]
        [Tooltip("Button to cycle through Default → Switch → Mirror modes")]
        public InputActionProperty modeToggle;
        
        [Tooltip("Button to cycle through mirror axis modes")]
        public InputActionProperty mirrorToggle;

        [Header("Configuration")]
        [Tooltip("Enable rotation mirroring (properly flips orientation)")]
        public bool mirrorRotation = true;
        
        [Tooltip("Debug logs (warning: logs every frame in non-Default modes)")]
        public bool debugLogs = false;
        
        [Tooltip("Show gizmos in Scene view")]
        public bool showGizmos = true;

        [Header("Mirror Fine-Tuning")]
        [Tooltip("Additional position offset to apply to mirrored controller")]
        public Vector3 mirrorPositionOffset = Vector3.zero;
        
        [Tooltip("Additional rotation offset (euler angles) to apply to mirrored controller")]
        public Vector3 mirrorRotationOffset = Vector3.zero;

        [Header("State (Runtime)")]
        public ControlMode currentMode = ControlMode.Default;
        public MirrorAxisMode mirrorAxisMode = MirrorAxisMode.None;

        // Enums
        public enum ControlMode { Default, Switch, Mirror }
        public enum MirrorAxisMode { None, Horizontal, Vertical, Both }

        // Events
        public event Action<ControlMode> OnModeChanged;
        public event Action<MirrorAxisMode> OnMirrorAxisChanged;

        // Frozen pose (captured when entering Switch mode)
        private Vector3 frozenRightLocalPos;
        private Quaternion frozenRightLocalRot;

        // Live right pose (captured before override in Switch mode)
        private Vector3 liveRightLocalPos;
        private Quaternion liveRightLocalRot;

        // State
        private bool actionsEnabled = false;
        private bool isInitialized = false;

        #region Unity Lifecycle

        void OnEnable()
        {
            EnableActions();
            // Register onBeforeRender for maximum-late override (after LateUpdate)
            Application.onBeforeRender += OnBeforeRenderApply;
        }

        void OnDisable()
        {
            DisableActions();
            Application.onBeforeRender -= OnBeforeRenderApply;
        }

        void Start()
        {
            ValidateReferences();
            isInitialized = true;
        }

        void Update()
        {
            if (!isInitialized || !ValidateReferences())
                return;

            HandleInputToggles();
        }

        void LateUpdate()
        {
            if (!isInitialized)
                return;

            // Apply after all Update() calls (including TrackedPoseDriver)
            ApplyMode();
        }

        void OnBeforeRenderApply()
        {
            if (!isInitialized)
                return;

            // Apply again just before rendering for extra reliability
            // This ensures override happens even if something else modifies transforms in LateUpdate
            ApplyMode();
        }

        #endregion

        #region Validation

        bool ValidateReferences()
        {
            if (leftTrackedDriver == null || rightTrackedDriver == null || xrOrigin == null)
            {
                if (debugLogs && Time.frameCount % 120 == 0) // Log once per ~2 seconds
                {
                    Debug.LogWarning("[XRAccessibility] Missing references! Assign leftTrackedDriver, rightTrackedDriver, and xrOrigin in inspector.");
                }
                return false;
            }
            return true;
        }

        #endregion

        #region Input Action Management

        void EnableActions()
        {
            try
            {
                if (modeToggle.action != null && !modeToggle.action.enabled)
                {
                    modeToggle.action.Enable();
                }
                if (mirrorToggle.action != null && !mirrorToggle.action.enabled)
                {
                    mirrorToggle.action.Enable();
                }
                actionsEnabled = true;
                if (debugLogs) Debug.Log("[XRAccessibility] Input actions enabled.");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[XRAccessibility] Exception enabling actions: {e.Message}");
            }
        }

        void DisableActions()
        {
            try
            {
                if (modeToggle.action != null && modeToggle.action.enabled)
                {
                    modeToggle.action.Disable();
                }
                if (mirrorToggle.action != null && mirrorToggle.action.enabled)
                {
                    mirrorToggle.action.Disable();
                }
                actionsEnabled = false;
                if (debugLogs) Debug.Log("[XRAccessibility] Input actions disabled.");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[XRAccessibility] Exception disabling actions: {e.Message}");
            }
        }

        void HandleInputToggles()
        {
            // Mode toggle
            if (modeToggle.action != null && modeToggle.action.WasPressedThisFrame())
            {
                CycleMode();
            }

            // Mirror axis toggle
            if (mirrorToggle.action != null && mirrorToggle.action.WasPressedThisFrame())
            {
                CycleMirrorAxis();
            }
        }

        #endregion

        #region Public API

        /// <summary>
        /// Cycle through control modes: Default → Switch → Mirror → Default
        /// </summary>
        public void CycleMode()
        {
            switch (currentMode)
            {
                case ControlMode.Default:
                    SetMode(ControlMode.Switch);
                    break;
                case ControlMode.Switch:
                    SetMode(ControlMode.Mirror);
                    break;
                case ControlMode.Mirror:
                    SetMode(ControlMode.Default);
                    break;
            }
        }

        /// <summary>
        /// Set control mode directly
        /// </summary>
        public void SetMode(ControlMode newMode)
        {
            if (currentMode == newMode)
                return;

            ControlMode previousMode = currentMode;
            currentMode = newMode;

            // Capture frozen pose when entering Switch mode
            if (currentMode == ControlMode.Switch)
            {
                CaptureFrozenRightPose();
                Debug.Log("[XRAccessibility] Entered SWITCH mode (frozen pose captured).");
            }
            else if (currentMode == ControlMode.Mirror)
            {
                Debug.Log("[XRAccessibility] Entered MIRROR mode.");
            }
            else
            {
                Debug.Log("[XRAccessibility] Returned to DEFAULT mode.");
            }

            // Invoke event
            OnModeChanged?.Invoke(currentMode);
        }

        /// <summary>
        /// Cycle through mirror axis modes: None → Horizontal → Vertical → Both
        /// </summary>
        public void CycleMirrorAxis()
        {
            mirrorAxisMode = (MirrorAxisMode)(((int)mirrorAxisMode + 1) % 4);
            Debug.Log($"[XRAccessibility] Mirror axis mode: {mirrorAxisMode}");
            OnMirrorAxisChanged?.Invoke(mirrorAxisMode);
        }

        /// <summary>
        /// Get current control mode
        /// </summary>
        public ControlMode GetMode() => currentMode;

        /// <summary>
        /// Get current mirror axis mode
        /// </summary>
        public MirrorAxisMode GetMirrorAxisMode() => mirrorAxisMode;

        #endregion

        #region Core Logic

        void CaptureFrozenRightPose()
        {
            if (rightTrackedDriver == null)
                return;

            frozenRightLocalPos = rightTrackedDriver.transform.localPosition;
            frozenRightLocalRot = rightTrackedDriver.transform.localRotation;

            if (debugLogs)
            {
                Debug.Log($"[XRAccessibility] Captured frozen pose: pos={frozenRightLocalPos:F3}, rot={frozenRightLocalRot.eulerAngles:F1}");
            }
        }

        void ApplyMode()
        {
            if (!ValidateReferences())
                return;

            switch (currentMode)
            {
                case ControlMode.Default:
                    // Do nothing - let TrackedPoseDriver control transforms naturally
                    break;

                case ControlMode.Switch:
                    ApplySwitchMode();
                    break;

                case ControlMode.Mirror:
                    ApplyMirrorMode();
                    break;
            }
        }

        void ApplySwitchMode()
        {
            // IMPORTANT: Capture live right pose BEFORE we override it
            // This is the pose that TrackedPoseDriver just set this frame
            liveRightLocalPos = rightTrackedDriver.transform.localPosition;
            liveRightLocalRot = rightTrackedDriver.transform.localRotation;

            // Override right controller to frozen pose (user sees it frozen)
            rightTrackedDriver.transform.localPosition = frozenRightLocalPos;
            rightTrackedDriver.transform.localRotation = frozenRightLocalRot;

            // Mirror the LIVE (actual tracked) right pose to left controller
            // This way left hand mirrors what the right hand is actually doing
            Vector3 mirroredLeftPos = MirrorPositionAcrossBody(liveRightLocalPos);
            mirroredLeftPos = ApplyMirrorAxisModifier(mirroredLeftPos);
            mirroredLeftPos += mirrorPositionOffset;

            Quaternion mirroredLeftRot = mirrorRotation 
                ? MirrorRotation(liveRightLocalRot) 
                : liveRightLocalRot;

            if (mirrorRotationOffset != Vector3.zero)
            {
                mirroredLeftRot *= Quaternion.Euler(mirrorRotationOffset);
            }

            // Apply to left controller
            leftTrackedDriver.transform.localPosition = mirroredLeftPos;
            leftTrackedDriver.transform.localRotation = mirroredLeftRot;

            if (debugLogs)
            {
                Debug.Log($"[Switch] Live right: {liveRightLocalPos:F3} → Frozen: {frozenRightLocalPos:F3} | Mirrored left: {mirroredLeftPos:F3}");
            }
        }

        void ApplyMirrorMode()
        {
            // Read current right pose (TrackedPoseDriver updated it)
            Vector3 rightPos = rightTrackedDriver.transform.localPosition;
            Quaternion rightRot = rightTrackedDriver.transform.localRotation;

            // Mirror to left controller
            Vector3 mirroredLeftPos = MirrorPositionAcrossBody(rightPos);
            mirroredLeftPos = ApplyMirrorAxisModifier(mirroredLeftPos);
            mirroredLeftPos += mirrorPositionOffset;

            Quaternion mirroredLeftRot = mirrorRotation 
                ? MirrorRotation(rightRot) 
                : rightRot;

            if (mirrorRotationOffset != Vector3.zero)
            {
                mirroredLeftRot *= Quaternion.Euler(mirrorRotationOffset);
            }

            // Apply to left controller
            leftTrackedDriver.transform.localPosition = mirroredLeftPos;
            leftTrackedDriver.transform.localRotation = mirroredLeftRot;

            if (debugLogs)
            {
                Debug.Log($"[Mirror] Right: {rightPos:F3} → Left: {mirroredLeftPos:F3}");
            }
        }

        #endregion

        #region Mirroring Math

        /// <summary>
        /// Mirror position across body midline using XR Origin as reference
        /// Converts through world space to handle any hierarchy correctly
        /// </summary>
        Vector3 MirrorPositionAcrossBody(Vector3 rightLocalPos)
        {
            Transform rightParent = rightTrackedDriver.transform.parent;
            Transform leftParent = leftTrackedDriver.transform.parent;

            // Convert right local pos to world space
            Vector3 worldPos = rightParent.TransformPoint(rightLocalPos);

            // Convert to XR Origin local space
            Vector3 originLocalPos = xrOrigin.InverseTransformPoint(worldPos);

            // Mirror across X axis (body midline)
            originLocalPos.x *= -1f;

            // Convert back to world space
            Vector3 mirroredWorld = xrOrigin.TransformPoint(originLocalPos);

            // Convert to left parent's local space
            Vector3 mirroredLeftLocal = leftParent.InverseTransformPoint(mirroredWorld);

            return mirroredLeftLocal;
        }

        /// <summary>
        /// Mirror rotation properly by flipping across body midline
        /// Creates a true reflection of the orientation
        /// </summary>
        Quaternion MirrorRotation(Quaternion rightRot)
        {
            // Convert to euler angles for easier manipulation
            Vector3 euler = rightRot.eulerAngles;

            // Mirror rotation by flipping Y and Z axes
            // X (pitch): Keep same (forward/back tilt is symmetric)
            // Y (yaw): Flip and add 180° (left/right direction)
            // Z (roll): Flip (twist direction)
            Quaternion mirrored = Quaternion.Euler(
                euler.x,
                -euler.y + 180f,
                -euler.z
            );

            return mirrored;
        }

        /// <summary>
        /// Apply additional axis-specific mirroring based on mirrorAxisMode
        /// </summary>
        Vector3 ApplyMirrorAxisModifier(Vector3 position)
        {
            switch (mirrorAxisMode)
            {
                case MirrorAxisMode.Horizontal:
                    position.x *= -1f;
                    break;
                case MirrorAxisMode.Vertical:
                    position.y *= -1f;
                    break;
                case MirrorAxisMode.Both:
                    position.x *= -1f;
                    position.y *= -1f;
                    break;
            }
            return position;
        }

        #endregion

        #region Debug Visualization

        void OnDrawGizmos()
        {
            if (!showGizmos || !Application.isPlaying || currentMode == ControlMode.Default)
                return;

            if (leftTrackedDriver == null || rightTrackedDriver == null)
                return;

            // Draw right controller indicator
            Gizmos.color = currentMode == ControlMode.Switch ? Color.red : Color.yellow;
            Gizmos.DrawWireSphere(rightTrackedDriver.transform.position, 0.03f);
            Gizmos.DrawRay(rightTrackedDriver.transform.position, rightTrackedDriver.transform.forward * 0.1f);

            // Draw left controller indicator
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(leftTrackedDriver.transform.position, 0.03f);
            Gizmos.DrawRay(leftTrackedDriver.transform.position, leftTrackedDriver.transform.forward * 0.1f);

            // Draw connection line
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(rightTrackedDriver.transform.position, leftTrackedDriver.transform.position);

            // Draw frozen position marker in Switch mode
            if (currentMode == ControlMode.Switch)
            {
                Transform rightParent = rightTrackedDriver.transform.parent;
                Vector3 frozenWorldPos = rightParent.TransformPoint(frozenRightLocalPos);
                
                Gizmos.color = Color.red;
                Gizmos.DrawWireCube(frozenWorldPos, Vector3.one * 0.05f);
            }
        }

        #endregion
    }
}
