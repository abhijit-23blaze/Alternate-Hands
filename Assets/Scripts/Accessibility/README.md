# Accessibility System for VR Controllers

This system provides accessibility features for VR controller tracking in Unity 2023 + XR Interaction Toolkit 3.x.

## Overview

The Accessibility System allows users to:
1. **Default Mode**: Use normal VR tracking for both controllers
2. **Switch Mode**: Freeze the right controller in place, with the left controller mirroring the frozen pose
3. **Mirror Mode**: Right controller tracks normally, left controller mirrors right in real-time

This is useful for:
- Accessibility research
- One-handed VR interaction testing
- Motion mirroring studies
- Assistive VR applications

## How It Works

### Architecture

In Unity 2023 + XRI 3.x, the tracking pipeline works like this:

```
OpenXR → TrackedPoseDriver (Update) → Transform → Accessibility Override (LateUpdate)
```

The `ControllerAccessibilityManager` runs in `LateUpdate()` to override transforms **after** `TrackedPoseDriver` has updated them. This allows clean interception of the tracking data without modifying Input Actions or the tracking system itself.

### Components

#### 1. ControllerAccessibilityManager
**Location**: `Assets/Scripts/Accessibility/ControllerAccessibilityManager.cs`

The core manager that handles the accessibility modes.

**Key Methods**:
- `SetMode(AccessibilityMode)` - Change accessibility mode
- `CycleModes()` - Cycle through Default → Switch → Mirror
- `GetCurrentMode()` - Get current mode

**Inspector Fields**:
- `rightController` - Transform of right hand controller (with TrackedPoseDriver)
- `leftController` - Transform of left hand controller (with TrackedPoseDriver)
- `currentMode` - Starting mode (usually Default)
- `toggleKey` - Keyboard key to cycle modes (default: M)
- `mirrorOffset` - Position offset for mirrored controller
- `mirrorRotationOffset` - Rotation offset for mirrored controller

**Events**:
- `OnModeChanged` - Fired when mode changes

#### 2. AccessibilityUI
**Location**: `Assets/Scripts/Accessibility/AccessibilityUI.cs`

UI controller for displaying and changing accessibility modes.

**Inspector Fields**:
- `accessibilityManager` - Reference to ControllerAccessibilityManager
- `modeText` - TextMeshProUGUI for displaying current mode
- `cycleButton` - Button to cycle modes
- `defaultButton` - Button to set Default mode
- `switchButton` - Button to set Switch mode
- `mirrorButton` - Button to set Mirror mode

#### 3. AccessibilityDebugger
**Location**: `Assets/Scripts/Accessibility/AccessibilityDebugger.cs`

Debug utility for testing and visualizing the system.

**Features**:
- On-screen debug display (F1 to toggle)
- Shows current mode and controller positions
- Displays control instructions
- Scene view gizmos for controller visualization

## Setup Instructions

### 1. Prerequisites
- Unity 2023.2 LTS or later
- XR Interaction Toolkit 3.0.3 or later
- OpenXR backend enabled
- TrackedPoseDriver components on controllers

### 2. Add to Scene

1. **Add Manager to XR Rig**:
   - Select your `XR Rig` GameObject
   - Add Component → `ControllerAccessibilityManager`
   - Drag your Right Hand Controller to `rightController`
   - Drag your Left Hand Controller to `leftController`

2. **Optional: Add Debug Display**:
   - Select your `XR Rig` GameObject
   - Add Component → `AccessibilityDebugger`
   - Wire up references
   - Enable `Show On Screen Debug`

3. **Optional: Add UI**:
   - Create a World Space Canvas
   - Add TextMeshProUGUI and Buttons
   - Add `AccessibilityUI` component
   - Wire up references

### 3. Controller Setup

Your controllers must have:
- ✅ `Transform`
- ✅ `TrackedPoseDriver (Input System)` - Provides tracking
- ✅ `XRController` (optional) - For haptics
- ✅ `XRRayInteractor` - For interactions
- ✅ Visual/Model child objects

**Do NOT use**:
- ❌ `XRActionBasedController` (old system)

## Usage

### In Editor
1. Enter Play Mode
2. Press **M** key to cycle through modes
3. Press **F1** to toggle debug display (if AccessibilityDebugger is added)
4. Observe controller behavior in Game view

### In VR Build
1. Use assigned keyboard key or UI buttons to change modes
2. Test each mode:
   - **Default**: Move both controllers naturally
   - **Switch**: Right controller freezes, left mirrors frozen position
   - **Mirror**: Move right controller, left mimics in real-time (mirrored)

### Via Code
```csharp
using Accessibility;

// Get reference to manager
ControllerAccessibilityManager manager = FindObjectOfType<ControllerAccessibilityManager>();

// Set mode programmatically
manager.SetMode(AccessibilityMode.Mirror);

// Subscribe to mode changes
manager.OnModeChanged += (mode) => {
    Debug.Log($"Mode changed to: {mode}");
};

// Get current mode
AccessibilityMode current = manager.GetCurrentMode();
```

## Customization

### Adjusting Mirror Behavior

In `ControllerAccessibilityManager`:

```csharp
// Adjust mirror position offset
[SerializeField] private Vector3 mirrorOffset = new Vector3(0.1f, 0, 0);

// Adjust mirror rotation offset
[SerializeField] private Vector3 mirrorRotationOffset = new Vector3(0, 0, 0);
```

### Changing Toggle Key

```csharp
[SerializeField] private KeyCode toggleKey = KeyCode.M; // Change to any key
```

### Custom Mirroring Logic

Modify the `MirrorPoseToLeft()` method in `ControllerAccessibilityManager.cs`:

```csharp
private void MirrorPoseToLeft(Vector3 rightPos, Quaternion rightRot)
{
    // Custom mirroring logic here
    // Default: Mirror across X axis
    Vector3 mirroredPosition = new Vector3(-rightPos.x, rightPos.y, rightPos.z);
    
    // Custom rotation mirroring
    // ...
}
```

## Modes Explained

### Default Mode
- **Right Controller**: Tracks naturally from OpenXR
- **Left Controller**: Tracks naturally from OpenXR
- **Use Case**: Normal VR interaction

### Switch Mode
- **Right Controller**: Frozen at position when mode was activated
- **Left Controller**: Mirrors the frozen right controller position
- **Use Case**: Testing one-handed interaction, accessibility for users with limited right hand mobility

### Mirror Mode
- **Right Controller**: Tracks naturally from OpenXR
- **Left Controller**: Mirrors right controller in real-time (flipped across body)
- **Use Case**: Motion studies, teaching gestures, demonstration of mirrored movements

## Technical Details

### Execution Order

1. **Update**: TrackedPoseDriver updates controller transforms from OpenXR
2. **Update**: ControllerAccessibilityManager captures right controller pose
3. **LateUpdate**: ControllerAccessibilityManager applies overrides

This ensures we always have the latest tracking data before applying modifications.

### Local vs World Space

All transformations use **local space** (relative to XR Rig):
- `transform.localPosition`
- `transform.localRotation`

This ensures the system works regardless of XR Rig world position/rotation.

### Mirroring Math

Position mirroring (across X axis):
```
mirroredPos = (-rightPos.x, rightPos.y, rightPos.z)
```

Rotation mirroring:
```
mirroredRot = Euler(rightEuler.x, -rightEuler.y + 180°, -rightEuler.z)
```

## Performance

- **Negligible overhead**: Only transform overrides in LateUpdate
- **No additional tracking**: Uses existing TrackedPoseDriver data
- **No GC allocations**: No new objects created at runtime

## Compatibility

✅ **Supported**:
- Unity 2023.2+ (2023 LTS recommended)
- XR Interaction Toolkit 3.0+
- OpenXR backend
- TrackedPoseDriver (Input System)
- PC VR (SteamVR, Meta Link)
- Standalone VR (Meta Quest)

❌ **Not Supported**:
- Unity 2021 or earlier
- XRI 2.x with Action-Based controllers
- Legacy XR system
- XR Legacy Input Helpers

## Troubleshooting

### Controllers don't mirror
- ✅ Check that `rightController` and `leftController` are assigned
- ✅ Verify controllers have `TrackedPoseDriver` components
- ✅ Check Console for errors
- ✅ Ensure mode is set to Switch or Mirror (not Default)

### Mirroring is incorrect
- ✅ Verify using `localPosition`/`localRotation` not world space
- ✅ Adjust `mirrorOffset` in inspector
- ✅ Adjust `mirrorRotationOffset` in inspector
- ✅ Check XR Rig forward direction (+Z expected)

### Right controller doesn't freeze in Switch mode
- ✅ Check that `LateUpdate()` is running (add Debug.Log)
- ✅ Verify no other scripts are modifying right controller transform
- ✅ Check script execution order (should be default)

### UI doesn't update
- ✅ Verify `AccessibilityUI` has reference to manager
- ✅ Check that TextMeshProUGUI is assigned
- ✅ Ensure Canvas is visible in scene

## Research Applications

This system was designed for accessibility research. Example use cases:

1. **One-Handed Interaction Studies**: Test VR applications with only one functional hand
2. **Motion Mirroring Research**: Study effects of mirrored movements in VR
3. **Accessibility Prototyping**: Quickly test different controller configurations
4. **Training Simulations**: Mirror expert movements for training purposes
5. **Rehabilitation Applications**: Provide mirrored feedback for motor rehabilitation

## Future Enhancements

Possible additions:
- [ ] Smooth transitions between modes
- [ ] Partial mirroring (position only, rotation only)
- [ ] Delay in mirroring (for rhythm studies)
- [ ] Recording and playback of controller motions
- [ ] Network sync for multiplayer accessibility
- [ ] Hand tracking support
- [ ] Custom mirroring presets

## License & Attribution

This system is part of the MemeFighter XR research project.

## Contact

For questions or contributions, please see the main project README.

---

**Version**: 1.0  
**Last Updated**: February 6, 2026  
**Compatible With**: Unity 2023.2+, XRI 3.0+
