# XR Migration Quick Start Guide

**Goal**: Migrate from Unity 2021 + XRI 2.5 (Action-Based) to Unity 2023 + XRI 3.x (TrackedPoseDriver) and implement controller accessibility.

## TL;DR - What Changes

### Old System (What you have now)
```
Controller GameObject
└── XRActionBasedController (reads Input Actions, sets pose, handles input)
    - Position Action: XRI RightHand/Position
    - Rotation Action: XRI RightHand/Rotation
    - Select Action, Activate Action, etc.
```

### New System (What you're moving to)
```
Controller GameObject
├── TrackedPoseDriver (sets pose from OpenXR)
│   - Position Input: XRI RightHand/Position
│   - Rotation Input: XRI RightHand/Rotation
├── XRController (handles haptics, input state)
│   - Select Action, Activate Action, etc.
└── XRRayInteractor (handles interactions)
```

### Key Difference
- **OLD**: `XRActionBasedController` does everything (tracking + input + haptics)
- **NEW**: Separated into `TrackedPoseDriver` (tracking) + `XRController` (input/haptics) + Interactors

## Step-by-Step (Shortest Path)

### 1. Backup & Upgrade (2-3 hours)
```bash
# Backup
git commit -am "Pre-migration backup"

# Upgrade Unity
# Download Unity 2023.2.20f1 (or latest 2023 LTS)
# Open project in new Unity version
```

### 2. Update Packages
Edit `Packages/manifest.json`:
```json
"com.unity.xr.interaction.toolkit": "3.0.3",
"com.unity.inputsystem": "1.7.0"
```

### 3. Enable OpenXR
1. Edit → Project Settings → XR Plug-in Management
2. Enable **OpenXR**
3. Disable **Oculus XR** (old)
4. Add interaction profiles: Oculus Touch, Vive, Index

### 4. Update Controllers (Both Scenes)

Open `Assets/Scenes/introscene.unity`:

**For EACH controller (Left and Right):**
1. Select `LeftHand Controller` or `RightHand Controller`
2. **Remove** `XRActionBasedController`
3. **Add** `TrackedPoseDriver (Input System)`
   - Tracking Type: Rotation And Position
   - Update Type: Update And Before Render
   - Position Input: Browse to `XRI LeftHand/Position` (or RightHand)
   - Rotation Input: Browse to `XRI LeftHand/Rotation` (or RightHand)
4. **Add** `XRController`
   - Controller Node: LeftHand (or RightHand)
   - Reference XRI Default Input Actions
5. Keep `XRRayInteractor` (no changes needed)
6. Save

Repeat for `Assets/Scenes/japanmeme 1.unity`.

### 5. Add Accessibility System

Select `XR Rig` GameObject:
1. Add Component → `ControllerAccessibilityManager`
2. Drag `RightHand Controller` → Right Controller field
3. Drag `LeftHand Controller` → Left Controller field
4. Save

### 6. Test
1. Enter Play Mode
2. Press **M** to cycle modes:
   - Default (normal tracking)
   - Switch (right frozen, left mirrors)
   - Mirror (both track, left mirrors right)

## Visual Comparison

### Before (Action-Based)
```
XR Rig
└── Camera Offset
    ├── Main Camera
    ├── LeftHand Controller
    │   ├── XRActionBasedController ❌ (remove this)
    │   ├── XRRayInteractor ✓
    │   └── Model
    └── RightHand Controller
        ├── XRActionBasedController ❌ (remove this)
        ├── XRRayInteractor ✓
        └── Model
```

### After (TrackedPoseDriver + Accessibility)
```
XR Rig [+ControllerAccessibilityManager]
└── Camera Offset
    ├── Main Camera
    ├── LeftHand Controller
    │   ├── TrackedPoseDriver ✓ (new)
    │   ├── XRController ✓ (new)
    │   ├── XRRayInteractor ✓
    │   └── Model
    └── RightHand Controller
        ├── TrackedPoseDriver ✓ (new)
        ├── XRController ✓ (new)
        ├── XRRayInteractor ✓
        └── Model
```

## Accessibility System Flow

```
Frame Timeline:
─────────────────────────────────────────────────────────

Update():
  1. OpenXR updates device poses
  2. TrackedPoseDriver reads OpenXR → sets Transform
  3. ControllerAccessibilityManager captures right controller pose

LateUpdate():
  4. ControllerAccessibilityManager checks mode:
     - Default: Do nothing (native tracking)
     - Switch: Freeze right, mirror to left
     - Mirror: Keep right, mirror to left

Render:
  5. Controllers render at final positions
```

## Testing Each Mode

### Default Mode
```
Expected: Both controllers track naturally
Test: Move both hands, should track 1:1
```

### Switch Mode (Press M once)
```
Expected: Right controller freezes, left mirrors frozen position
Test: 
  1. Move right hand → controller stays in place
  2. Move left hand → controller mirrors where right was frozen
```

### Mirror Mode (Press M twice)
```
Expected: Right tracks normally, left mirrors right in real-time
Test:
  1. Move right hand → right controller follows
  2. Left controller mirrors right's movement (flipped)
```

## Files You Created

```
D:\UNITY\MemeFighter\
├── MIGRATION_GUIDE.md              ← Full detailed guide
├── UPGRADE_CHECKLIST.md            ← Step-by-step checklist
├── QUICK_START.md                  ← This file
└── Assets\
    └── Scripts\
        └── Accessibility\
            ├── README.md                          ← System documentation
            ├── ControllerAccessibilityManager.cs  ← Core manager
            ├── AccessibilityUI.cs                 ← UI controller
            ├── AccessibilityDebugger.cs           ← Debug utility
            └── VibrateController_Updated.cs       ← Updated haptics
```

## Common Issues & Fixes

### "Controllers don't track"
→ Check TrackedPoseDriver Position/Rotation inputs are set
→ Verify OpenXR is enabled in XR Plug-in Management

### "Accessibility modes don't work"
→ Verify ControllerAccessibilityManager has controller references
→ Check that controllers have TrackedPoseDriver components

### "Haptics don't work"
→ Add XRController component to controller GameObjects
→ Reference Input Action asset in XRController

### "Compilation errors after upgrade"
→ Update VibrateController.cs: change `XRController` to `XRBaseController`
→ Check for deprecated API usage in custom scripts

## What NOT to Change

✅ **Keep these as-is:**
- `XROrigin` component (already modern)
- `XRRayInteractor` components
- `XRInteractorLineVisual` components
- `LineRenderer` components
- Controller visual/model hierarchy
- Input Action assets (might need to reference newer samples)

❌ **Don't do these:**
- Don't remove XROrigin
- Don't change Camera Offset structure
- Don't modify OpenXR input bindings (auto-configured)
- Don't use legacy XR or XR Legacy Input Helpers

## Research Use Case

Your accessibility system allows:

1. **Freeze Right + Mirror Left** (Switch Mode)
   - Test one-handed VR interaction
   - Research accessibility for limited mobility
   - Study effects of reduced input channels

2. **Mirror Left to Right** (Mirror Mode)
   - Study motion mirroring effects
   - Test symmetric interaction patterns
   - Provide visual feedback for motor learning

3. **Override at LateUpdate**
   - Clean separation from tracking system
   - No hacks or Input Action swaps
   - Easy to extend with new modes

## Next Steps After Migration

1. **Validate Functionality**
   - Test all game mechanics in each mode
   - Verify interactions work (grab, teleport, UI)
   - Check performance in VR headset

2. **Enhance Accessibility System**
   - Add UI buttons for mode switching
   - Implement smooth transitions between modes
   - Add data logging for research

3. **Optimize & Document**
   - Remove any unused legacy components
   - Document custom changes
   - Create usage guide for research participants

## Timeline Estimate

| Phase | Time | Notes |
|-------|------|-------|
| Backup & Unity upgrade | 1 hour | Includes download time |
| Package upgrades | 30 min | Wait for reimport |
| OpenXR setup | 15 min | One-time configuration |
| Controller conversion (both scenes) | 1 hour | Straightforward process |
| Accessibility setup | 30 min | Drag-and-drop mostly |
| Testing & debugging | 2 hours | Depends on issues found |
| **Total** | **~5 hours** | For experienced Unity dev |

## Support Resources

- **Full Guide**: `MIGRATION_GUIDE.md` (comprehensive, 200+ lines)
- **Checklist**: `UPGRADE_CHECKLIST.md` (step-by-step with checkboxes)
- **System Docs**: `Assets/Scripts/Accessibility/README.md`
- **Unity Docs**: https://docs.unity3d.com/Packages/com.unity.xr.interaction.toolkit@3.0/

## Questions to Consider

Before starting:
- [ ] Do you have a VR headset to test with?
- [ ] Is your project in source control?
- [ ] Do you have time for a 5+ hour migration?
- [ ] Have you backed up your project?

If all yes → **You're ready to migrate!**

---

**Start with**: `UPGRADE_CHECKLIST.md` for guided step-by-step process  
**Reference**: `MIGRATION_GUIDE.md` for detailed explanations  
**Understand**: `Assets/Scripts/Accessibility/README.md` for system details

Good luck! 🚀
