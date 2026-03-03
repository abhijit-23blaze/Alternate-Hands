using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Accessibility
{
    /// <summary>
    /// UI Controller for the XR Accessibility System
    /// Displays current mode and provides buttons to change modes
    /// Compatible with XRAccessibilityManager
    /// </summary>
    public class AccessibilityUI : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Reference to the XRAccessibilityManager in the scene")]
        [SerializeField] private XRAccessibilityManager accessibilityManager;
        
        [Header("UI Elements")]
        [Tooltip("Text display showing current accessibility mode")]
        [SerializeField] private TextMeshProUGUI modeText;
        
        [Tooltip("Button to cycle through modes")]
        [SerializeField] private Button cycleButton;
        
        [Tooltip("Button to set Default mode")]
        [SerializeField] private Button defaultButton;
        
        [Tooltip("Button to set Switch mode")]
        [SerializeField] private Button switchButton;
        
        [Tooltip("Button to set Mirror mode")]
        [SerializeField] private Button mirrorButton;
        
        [Tooltip("Button to cycle mirror axis modes")]
        [SerializeField] private Button mirrorAxisButton;

        [Header("Display Options")]
        [SerializeField] private bool showModeDescription = true;
        [SerializeField] private bool showMirrorAxisInfo = true;
        [SerializeField] private Color defaultColor = Color.white;
        [SerializeField] private Color switchColor = Color.red;
        [SerializeField] private Color mirrorColor = Color.cyan;

        private void Start()
        {
            ValidateReferences();
            SetupButtons();
            
            // Subscribe to mode changes
            if (accessibilityManager != null)
            {
                accessibilityManager.OnModeChanged += OnModeChanged;
            }
            
            UpdateUI();
        }

        private void OnDestroy()
        {
            // Unsubscribe from events
            if (accessibilityManager != null)
            {
                accessibilityManager.OnModeChanged -= OnModeChanged;
            }
        }

        private void ValidateReferences()
        {
            if (accessibilityManager == null)
            {
                // Try to find it in the scene
                accessibilityManager = FindObjectOfType<XRAccessibilityManager>();
                
                if (accessibilityManager == null)
                {
                    Debug.LogError("[AccessibilityUI] XRAccessibilityManager not found! Please assign it in the inspector.");
                }
            }
        }

        private void SetupButtons()
        {
            if (cycleButton != null)
            {
                cycleButton.onClick.AddListener(OnCycleClicked);
            }
            
            if (defaultButton != null)
            {
                defaultButton.onClick.AddListener(() => OnModeButtonClicked(XRAccessibilityManager.ControlMode.Default));
            }
            
            if (switchButton != null)
            {
                switchButton.onClick.AddListener(() => OnModeButtonClicked(XRAccessibilityManager.ControlMode.Switch));
            }
            
            if (mirrorButton != null)
            {
                mirrorButton.onClick.AddListener(() => OnModeButtonClicked(XRAccessibilityManager.ControlMode.Mirror));
            }
            
            if (mirrorAxisButton != null)
            {
                mirrorAxisButton.onClick.AddListener(OnMirrorAxisClicked);
            }
        }

        private void Update()
        {
            // Update UI every frame to reflect current state
            UpdateUI();
        }

        private void OnCycleClicked()
        {
            if (accessibilityManager != null)
            {
                accessibilityManager.CycleMode();
            }
        }

        private void OnModeButtonClicked(XRAccessibilityManager.ControlMode mode)
        {
            if (accessibilityManager != null)
            {
                accessibilityManager.SetMode(mode);
            }
        }

        private void OnMirrorAxisClicked()
        {
            if (accessibilityManager != null)
            {
                accessibilityManager.CycleMirrorAxis();
            }
        }

        private void OnModeChanged(XRAccessibilityManager.ControlMode newMode)
        {
            UpdateUI();
        }

        private void UpdateUI()
        {
            if (modeText != null && accessibilityManager != null)
            {
                XRAccessibilityManager.ControlMode currentMode = accessibilityManager.GetMode();
                XRAccessibilityManager.MirrorAxisMode mirrorAxis = accessibilityManager.GetMirrorAxisMode();
                
                // Update text
                string modeString = GetModeDisplayText(currentMode, mirrorAxis);
                modeText.text = modeString;
                
                // Update color
                modeText.color = GetModeColor(currentMode);
            }
        }

        private string GetModeDisplayText(XRAccessibilityManager.ControlMode mode, XRAccessibilityManager.MirrorAxisMode mirrorAxis)
        {
            string baseText = "";
            
            switch (mode)
            {
                case XRAccessibilityManager.ControlMode.Default:
                    baseText = showModeDescription 
                        ? "Mode: Default\n<size=50%>Normal tracking</size>" 
                        : "Mode: Default";
                    break;
                    
                case XRAccessibilityManager.ControlMode.Switch:
                    baseText = showModeDescription 
                        ? "Mode: Switch\n<size=50%>Right frozen, Left mirrors</size>" 
                        : "Mode: Switch";
                    break;
                    
                case XRAccessibilityManager.ControlMode.Mirror:
                    baseText = showModeDescription 
                        ? "Mode: Mirror\n<size=50%>Right normal, Left mirrors</size>" 
                        : "Mode: Mirror";
                    break;
            }
            
            // Add mirror axis info if enabled
            if (showMirrorAxisInfo && mirrorAxis != XRAccessibilityManager.MirrorAxisMode.None)
            {
                baseText += $"\n<size=40%>Axis: {mirrorAxis}</size>";
            }
            
            return baseText;
        }

        private Color GetModeColor(XRAccessibilityManager.ControlMode mode)
        {
            switch (mode)
            {
                case XRAccessibilityManager.ControlMode.Default:
                    return defaultColor;
                    
                case XRAccessibilityManager.ControlMode.Switch:
                    return switchColor;
                    
                case XRAccessibilityManager.ControlMode.Mirror:
                    return mirrorColor;
                    
                default:
                    return defaultColor;
            }
        }

        // Public methods for use with UnityEvents in inspector
        public void SetDefaultMode()
        {
            OnModeButtonClicked(XRAccessibilityManager.ControlMode.Default);
        }

        public void SetSwitchMode()
        {
            OnModeButtonClicked(XRAccessibilityManager.ControlMode.Switch);
        }

        public void SetMirrorMode()
        {
            OnModeButtonClicked(XRAccessibilityManager.ControlMode.Mirror);
        }
        
        public void CycleMirrorAxis()
        {
            OnMirrorAxisClicked();
        }
    }
}
