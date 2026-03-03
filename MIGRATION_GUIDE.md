# XR Migration Guide: Action-Based to TrackedPoseDriver (Unity 2023 + XRI 3)

## Current Setup Analysis

### What You Have Now
- **Unity Version:** 2021.3.41f1
- **XRI Version:** 2.5.4
- **Setup Type:** Action-Based XR with `XRActionBasedController`
- **Hierarchy:**
  ```
  XR Rig (XROrigin)
  └── Camera Offset
      ├── Main Camera
      ├── LeftHand Controller (XRActionBasedController, XRRayInteractor)
      └── RightHand Controller (XRActionBasedController, XRRayInteractor)
  ```

### Key Components Currently Used
- `XROrigin` - Main rig (already modern, good!)
- `XRActionBasedController` - Handles pose from Input Actions
- `XRRayInteractor` - Ray-based interaction
- `XRI Default Input Actions.inputactions` - Input Action asset

---

## Migration Overview

### What Changes in Unity 2023 + XRI 3

#### 1. **Pose Source Architecture**
- **OLD (XRI 2.x):** `XRActionBasedController` reads pose from Input Actions
- **NEW (XRI 3.x):** `TrackedPoseDriver` (Input System) provides pose → Controllers/Interactors read from Transform

#### 2. **Component Hierarchy**
```
OLD:
Controller GameObject
├── XRActionBasedController (reads Input Actions, sets transform)
├── XRRayInteractor (reads input for select/activate)
└── Model/Visual

NEW:
Controller GameObject
├── TrackedPoseDriver (Input System) (sets transform from OpenXR)
├── XRController (optional, for haptics/input state)
├── XRRayInteractor (reads input for select/activate)
└── Model/Visual
```

#### 3. **Key Differences**
| Aspect | Action-Based (Old) | TrackedPoseDriver (New) |
|--------|-------------------|------------------------|
| Pose source | Input Actions | TrackedPoseDriver component |
| Tracking | Built into XRActionBasedController | Separate TrackedPoseDriver |
| Override pose | Swap Input Actions | Override Transform in LateUpdate |
| Haptics | Built into XRActionBasedController | Separate XRController component |

---

## Step-by-Step Migration

### Phase 1: Upgrade Unity & Packages

#### 1.1 Upgrade Unity
1. **Backup your project** (critical!)
2. Install Unity 2023.2 LTS or later (2023.2.20f1 recommended)
3. Open project in Unity 2023 - allow upgrade
4. Fix any API deprecations/errors

#### 1.2 Upgrade XR Packages
Open `Packages/manifest.json` and update:

```json
{
  "dependencies": {
    "com.unity.xr.interaction.toolkit": "3.0.3",
    "com.unity.xr.management": "4.4.1",
    "com.unity.xr.openxr": "1.11.0",
    "com.unity.inputsystem": "1.7.0"
  }
}
```

#### 1.3 Import XRI Samples
1. Window → Package Manager → XR Interaction Toolkit
2. Import samples:
   - **Starter Assets** (new input actions for XRI 3)
   - **Hands Interaction Demo** (reference for modern setup)

---

### Phase 2: Convert Controllers to TrackedPoseDriver

#### 2.1 Left Hand Controller Setup

**Current components on `LeftHand Controller`:**
- ✓ Transform
- ❌ **REMOVE:** `XRActionBasedController`
- ✓ Keep: `XRRayInteractor`
- ✓ Keep: `XRInteractorLineVisual`
- ✓ Keep: `LineRenderer`

**Add new components:**

1. **Add `TrackedPoseDriver` (Input System)**
   - Tracking Type: `Rotation And Position`
   - Update Type: `Update And Before Render`
   - Tracking State Input: Leave auto-configured
   - Position Input:
     - Action: `XRI LeftHand/Position`
     - Reference: Input Action Asset
   - Rotation Input:
     - Action: `XRI LeftHand/Rotation`
     - Reference: Input Action Asset

2. **Add `XRController` (optional, for haptics)**
   - Controller Node: `LeftHand`
   - Input Actions Reference: XRI Default Input Actions
   - Select Usage: Action reference
   - Activate Usage: Action reference

3. **Update `XRRayInteractor`**
   - Keep existing configuration
   - Select Action: Reference from Input Actions
   - Activate Action: Reference from Input Actions
   - UI Press Action: Reference from Input Actions

#### 2.2 Right Hand Controller Setup

Repeat the same steps as Left Hand, but use:
- Controller Node: `RightHand`
- Position/Rotation Actions: `XRI RightHand/Position` and `XRI RightHand/Rotation`

---

### Phase 3: Verify OpenXR Configuration

#### 3.1 XR Plugin Management
1. Edit → Project Settings → XR Plug-in Management
2. Enable **OpenXR** for your target platform(s)
3. Disable any legacy XR plugins

#### 3.2 OpenXR Settings
1. Edit → Project Settings → XR Plug-in Management → OpenXR
2. **Interaction Profiles:**
   - Add: Oculus Touch Controller Profile
   - Add: HTC Vive Controller Profile
   - Add: Microsoft Motion Controller Profile
   - Add: Valve Index Controller Profile
3. **Features:**
   - Enable: Meta Quest Support (if targeting Quest)
   - Enable: Hand Tracking (if needed)

#### 3.3 Input System Configuration
1. Edit → Project Settings → Player → Active Input Handling
2. Set to: **Both** or **Input System Package (New)**

---

### Phase 4: Create Accessibility System

#### 4.1 Understanding the New Approach

In the **OLD system** (Action-Based):
- You could swap Input Actions to control pose
- Controller pose came from Input Action → XRActionBasedController

In the **NEW system** (TrackedPoseDriver):
- Pose comes from TrackedPoseDriver → Transform
- **Override pose in `LateUpdate()`** after TrackedPoseDriver updates

#### 4.2 Use the Enhanced XRAccessibilityManager

The project includes an enhanced version of `XRAccessibilityManager.cs` based on a proven working implementation. This version includes:

**Key Features:**
- ✅ Uses both `LateUpdate()` and `Application.onBeforeRender` for maximum reliability
- ✅ Proper world-space mirroring through XR Origin (handles any hierarchy)
- ✅ True rotation mirroring (not just copying)
- ✅ VR controller button integration via Input Actions
- ✅ Mirror axis modes (None, Horizontal, Vertical, Both)
- ✅ Fine-tuning offsets for position and rotation
- ✅ Events for mode changes
- ✅ Scene view gizmos for debugging
- ✅ Comprehensive error handling

**Location:** `Assets/Scripts/Accessibility/XRAccessibilityManager.cs`

**Core Approach:**
```csharp
// In Switch mode:
1. Capture live right pose (before override)
2. Override right transform to frozen pose → User sees frozen
3. Mirror LIVE right pose to left → Left mirrors actual hand movement

// In Mirror mode:
1. Read live right pose
2. Mirror to left in real-time

// Uses Application.onBeforeRender for extra-late override:
void OnEnable() {
    Application.onBeforeRender += OnBeforeRenderApply;
}

void LateUpdate() {
    ApplyMode(); // First override
}

void OnBeforeRenderApply() {
    ApplyMode(); // Second override (catches anything that modified in LateUpdate)
}
```

This approach is more robust than the simple version because it applies overrides twice per frame, ensuring nothing can interfere with the accessibility transformations.

#### 4.3 Create Accessibility UI Controller

Create: `Assets/Scripts/Accessibility/AccessibilityUI.cs`

```csharp
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Accessibility
{
    public class AccessibilityUI : MonoBehaviour
    {
        [SerializeField] private ControllerAccessibilityManager accessibilityManager;
        [SerializeField] private TextMeshProUGUI modeText;
        [SerializeField] private Button toggleButton;

        private void Start()
        {
            if (toggleButton != null)
            {
                toggleButton.onClick.AddListener(OnToggleClicked);
            }
            UpdateUI();
        }

        private void Update()
        {
            UpdateUI();
        }

        private void OnToggleClicked()
        {
            accessibilityManager.CycleModes();
        }

        private void UpdateUI()
        {
            if (modeText != null && accessibilityManager != null)
            {
                modeText.text = $"Mode: {accessibilityManager.GetCurrentMode()}";
            }
        }
    }
}
```

---

### Phase 5: Scene Setup

#### 5.1 Update XR Rig Hierarchy

In both scenes (`introscene.unity` and `japanmeme 1.unity`):

1. **Select `LeftHand Controller`**
   - Remove `XRActionBasedController` component
   - Add `TrackedPoseDriver (Input System)` component
   - Configure as described in Phase 2.1
   - Add tag: `LeftController`

2. **Select `RightHand Controller`**
   - Remove `XRActionBasedController` component
   - Add `TrackedPoseDriver (Input System)` component
   - Configure as described in Phase 2.2
   - Add tag: `RightController`

3. **Add XRAccessibilityManager to XR Rig**
   - Select `XR Rig` GameObject
   - Add Component → `XRAccessibilityManager` (Accessibility namespace)
   - **XR Origin**: Drag `XR Rig` to this field
   - **Right Tracked Driver**: Drag `RightHand Controller` to this field
   - **Left Tracked Driver**: Drag `LeftHand Controller` to this field
   - Enable "Mirror Rotation" (for proper orientation mirroring)
   - Disable "Debug Logs" (avoids per-frame logging)
   - Optional: Assign Input Actions for VR controller button toggling

#### 5.2 Optional: Add Accessibility UI

1. Create UI Canvas in scene
2. Add TextMeshProUGUI for mode display
3. Add Button for mode toggle
4. Add `AccessibilityUI` component to Canvas
5. Wire up references

---

### Phase 6: Handle Component Dependencies

#### 6.1 Update VibrateController Script

File: `Assets/_Course Library/Scripts/Actions/VibrateController.cs`

**Issue:** Currently uses deprecated `XRController.SendHapticImpulse`

**Fix:** Update to use `XRBaseController` or Input System haptics:

```csharp
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.InputSystem;

public class VibrateController : MonoBehaviour
{
    public float strongVibrate = 0.75f;
    public float weakVibrate = 0.25f;

    private XRBaseController controller = null;

    private void Awake()
    {
        // XRController is now XRBaseController in XRI 3.x
        controller = GetComponent<XRBaseController>();
    }

    public void Vibrate(float amplitude, float duration)
    {
        if (controller != null)
        {
            controller.SendHapticImpulse(amplitude, duration);
        }
    }

    public void VibrateWeak(float duration)
    {
        Vibrate(weakVibrate, duration);
    }

    public void VibrateStrong(float duration)
    {
        Vibrate(strongVibrate, duration);
    }
}
```

#### 6.2 Verify Other XR Scripts

Check these files for compatibility:
- `LookAtPlayer.cs` - Should be fine (uses XROrigin)
- Any custom scripts referencing `XRActionBasedController` - Update to use Transform directly

---

## Testing & Validation

### 7.1 Test Default Mode
1. Build and run in VR
2. Both controllers should track normally
3. Verify ray interactors work
4. Test grab interactions

### 7.2 Test Switch Mode
1. Press M key (or use UI button)
2. Right controller should freeze in place
3. Left controller should mirror frozen right pose
4. Left controller should move opposite to where right was

### 7.3 Test Mirror Mode
1. Press M key again
2. Right controller should track normally
3. Left controller should mirror right controller in real-time
4. Test interactions with right controller

---

## Troubleshooting

### Issue: Controllers don't track
**Cause:** TrackedPoseDriver not configured correctly
**Fix:** 
- Verify Position/Rotation actions are set
- Check Input Action asset is referenced
- Ensure OpenXR is active backend

### Issue: Accessibility manager doesn't work
**Cause:** LateUpdate timing issue
**Fix:**
- Ensure `ControllerAccessibilityManager` runs in LateUpdate
- Verify script execution order (default should work)

### Issue: Mirroring is incorrect
**Cause:** Local vs world space confusion
**Fix:**
- Use `localPosition` and `localRotation` for all transforms
- Adjust mirroring logic based on your XR Rig orientation

### Issue: Haptics don't work
**Cause:** Missing XRController component
**Fix:**
- Add `XRController` component to controller GameObjects
- Wire up haptic actions from Input Action asset

---

## Benefits of New System

### Why TrackedPoseDriver?
1. **Separation of Concerns:** Tracking is separate from interaction
2. **Flexibility:** Easier to override pose for accessibility
3. **Performance:** More efficient tracking pipeline
4. **Future-proof:** Aligns with Unity's XR direction

### Accessibility Benefits
- Clean override point in LateUpdate
- No need to hack Input Actions
- Can blend between modes smoothly
- Easy to add more modes (e.g., partial mirroring, scaling)

---

## Files Modified

### Scenes
- ✏️ `Assets/Scenes/introscene.unity`
- ✏️ `Assets/Scenes/japanmeme 1.unity`

### Scripts
- ✏️ `Assets/_Course Library/Scripts/Actions/VibrateController.cs`
- ➕ `Assets/Scripts/Accessibility/ControllerAccessibilityManager.cs` (new)
- ➕ `Assets/Scripts/Accessibility/AccessibilityUI.cs` (new)

### Packages
- ✏️ `Packages/manifest.json` (upgrade XRI to 3.x)

---

## Additional Notes

### XRI 3.x New Features
- Improved hand tracking
- Better locomotion system
- Gaze interaction support
- Enhanced socket interactors

### OpenXR Advantages
- Cross-platform compatibility
- Better performance
- Future-proof
- Wider device support

---

## Next Steps

1. **Phase 1-2:** Upgrade and convert controllers (Core functionality)
2. **Phase 3:** Verify OpenXR setup (Required for tracking)
3. **Phase 4-5:** Implement accessibility system (Your research goal)
4. **Phase 6:** Update dependent scripts (Compatibility)
5. **Testing:** Validate all modes work correctly

**Timeline Estimate:** 
- Setup and conversion: 2-4 hours
- Accessibility implementation: 2-3 hours
- Testing and refinement: 2-3 hours
- **Total:** ~6-10 hours (for someone familiar with XR)

---

## References

- [XR Interaction Toolkit Documentation](https://docs.unity3d.com/Packages/com.unity.xr.interaction.toolkit@3.0/manual/index.html)
- [TrackedPoseDriver Documentation](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.7/manual/TrackedPoseDriver.html)
- [OpenXR Plugin Documentation](https://docs.unity3d.com/Packages/com.unity.xr.openxr@1.11/manual/index.html)

---

**Document Version:** 1.0  
**Last Updated:** February 6, 2026  
**Project:** MemeFighter XR Accessibility Research
