# XR Migration Checklist

Use this checklist to track your migration progress from Action-Based XR to TrackedPoseDriver.

## Pre-Migration

- [ ] **Backup project completely**
  - [ ] Create a git commit or copy the entire project folder
  - [ ] Test that backup works by opening it

- [ ] **Review current setup**
  - [x] Project uses Unity 2021.3.41f1
  - [x] Project uses XRI 2.5.4
  - [x] Project uses Action-Based controllers
  - [ ] Document any custom XR scripts or modifications

## Phase 1: Upgrade Unity & Packages

### 1.1 Unity Upgrade
- [ ] Download Unity 2023.2 LTS (or later)
- [ ] Open project in Unity 2023
- [ ] Allow Unity to upgrade project files
- [ ] Fix any compilation errors
- [ ] Test that project opens successfully

### 1.2 Package Upgrade
- [ ] Update `Packages/manifest.json`:
  - [ ] `com.unity.xr.interaction.toolkit`: 3.0.3 (or latest 3.x)
  - [ ] `com.unity.inputsystem`: 1.7.0 (or latest)
  - [ ] `com.unity.xr.openxr`: 1.11.0 (or latest)
- [ ] Wait for Unity to reimport packages
- [ ] Fix any API deprecation warnings
- [ ] Verify no package conflicts

### 1.3 Import XRI Samples
- [ ] Open Package Manager (Window → Package Manager)
- [ ] Find XR Interaction Toolkit
- [ ] Import "Starter Assets" sample
- [ ] Import "Hands Interaction Demo" sample (optional, for reference)
- [ ] Verify samples imported successfully

## Phase 2: OpenXR Configuration

### 2.1 XR Plugin Management
- [ ] Open Edit → Project Settings → XR Plug-in Management
- [ ] Enable **OpenXR** for Windows/Standalone
- [ ] Enable **OpenXR** for Android (if targeting Quest)
- [ ] Disable any legacy XR plugins (Oculus XR Plugin, etc.)

### 2.2 OpenXR Settings
- [ ] Open Edit → Project Settings → XR Plug-in Management → OpenXR
- [ ] Add Interaction Profiles:
  - [ ] Oculus Touch Controller Profile
  - [ ] HTC Vive Controller Profile
  - [ ] Microsoft Motion Controller Profile
  - [ ] Valve Index Controller Profile
- [ ] Enable features:
  - [ ] Meta Quest Support (if targeting Quest)
  - [ ] Hand Tracking (if needed)

### 2.3 Input System
- [ ] Edit → Project Settings → Player → Active Input Handling
- [ ] Set to "Both" or "Input System Package (New)"
- [ ] Restart Unity if prompted

## Phase 3: Convert Controllers (introscene.unity)

### 3.1 Left Hand Controller
- [ ] Open `Assets/Scenes/introscene.unity`
- [ ] Select `XR Rig → Camera Offset → LeftHand Controller`
- [ ] **Remove** `XRActionBasedController` component
- [ ] **Add** `TrackedPoseDriver (Input System)` component
  - [ ] Set Tracking Type: "Rotation And Position"
  - [ ] Set Update Type: "Update And Before Render"
  - [ ] Configure Position Input:
    - [ ] Action: `XRI LeftHand/Position`
    - [ ] Reference Input Action Asset
  - [ ] Configure Rotation Input:
    - [ ] Action: `XRI LeftHand/Rotation`
    - [ ] Reference Input Action Asset
- [ ] **Add** `XRController` component (for haptics)
  - [ ] Set Controller Node: "LeftHand"
  - [ ] Reference Input Actions asset
- [ ] Verify `XRRayInteractor` still configured
- [ ] Verify `XRInteractorLineVisual` still configured
- [ ] Add tag "LeftController" (create if needed)
- [ ] Save scene

### 3.2 Right Hand Controller
- [ ] Select `XR Rig → Camera Offset → RightHand Controller`
- [ ] **Remove** `XRActionBasedController` component
- [ ] **Add** `TrackedPoseDriver (Input System)` component
  - [ ] Set Tracking Type: "Rotation And Position"
  - [ ] Set Update Type: "Update And Before Render"
  - [ ] Configure Position Input:
    - [ ] Action: `XRI RightHand/Position`
    - [ ] Reference Input Action Asset
  - [ ] Configure Rotation Input:
    - [ ] Action: `XRI RightHand/Rotation`
    - [ ] Reference Input Action Asset
- [ ] **Add** `XRController` component (for haptics)
  - [ ] Set Controller Node: "RightHand"
  - [ ] Reference Input Actions asset
- [ ] Verify `XRRayInteractor` still configured
- [ ] Verify `XRInteractorLineVisual` still configured
- [ ] Add tag "RightController" (create if needed)
- [ ] Save scene

### 3.3 Test in Play Mode
- [ ] Enter Play Mode
- [ ] Check Console for errors
- [ ] Verify controllers are present in Hierarchy
- [ ] Exit Play Mode

## Phase 4: Convert Controllers (japanmeme 1.unity)

### 4.1 Repeat for Second Scene
- [ ] Open `Assets/Scenes/japanmeme 1.unity`
- [ ] Repeat Phase 3.1 for Left Hand Controller
- [ ] Repeat Phase 3.2 for Right Hand Controller
- [ ] Save scene

### 4.2 Test in Play Mode
- [ ] Enter Play Mode
- [ ] Check Console for errors
- [ ] Verify controllers are present
- [ ] Exit Play Mode

## Phase 5: Implement Accessibility System

### 5.1 Add Scripts to Scene (introscene.unity)
- [ ] Open `Assets/Scenes/introscene.unity`
- [ ] Select `XR Rig` GameObject
- [ ] Add Component → `ControllerAccessibilityManager`
  - [ ] Drag `RightHand Controller` to Right Controller field
  - [ ] Drag `LeftHand Controller` to Left Controller field
  - [ ] Set Toggle Key (default: M)
- [ ] Save scene

### 5.2 Add Scripts to Scene (japanmeme 1.unity)
- [ ] Open `Assets/Scenes/japanmeme 1.unity`
- [ ] Select `XR Rig` GameObject
- [ ] Add Component → `ControllerAccessibilityManager`
  - [ ] Drag `RightHand Controller` to Right Controller field
  - [ ] Drag `LeftHand Controller` to Left Controller field
- [ ] Save scene

### 5.3 Optional: Add Debug Overlay
- [ ] Select `XR Rig` GameObject
- [ ] Add Component → `AccessibilityDebugger`
  - [ ] Reference Accessibility Manager
  - [ ] Reference controllers
  - [ ] Enable "Show On Screen Debug"
- [ ] Save scene

### 5.4 Optional: Add UI Canvas
- [ ] Create World Space Canvas in scene
- [ ] Add TextMeshProUGUI for mode display
- [ ] Add Buttons for mode switching
- [ ] Add `AccessibilityUI` component to Canvas
- [ ] Wire up references to manager and UI elements
- [ ] Position canvas in VR space
- [ ] Save scene

## Phase 6: Update Dependent Scripts

### 6.1 Update VibrateController
- [ ] Open `Assets/_Course Library/Scripts/Actions/VibrateController.cs`
- [ ] Replace contents with `VibrateController_Updated.cs` code
  - [ ] Change `XRController` to `XRBaseController`
  - [ ] Update any deprecated API calls
- [ ] Save file
- [ ] Wait for Unity to recompile
- [ ] Check Console for errors

### 6.2 Check Other Scripts
- [ ] Search for `XRActionBasedController` references
- [ ] Update any scripts that directly access controller components
- [ ] Test custom scripts that interact with controllers

## Phase 7: Build Testing

### 7.1 PC VR Build Test
- [ ] Connect VR headset
- [ ] Start SteamVR or Meta PC app
- [ ] Enter Play Mode in Editor
- [ ] Test Default mode - both controllers track
- [ ] Test Switch mode (press M) - right freezes, left mirrors
- [ ] Test Mirror mode (press M again) - both track, left mirrors right
- [ ] Test ray interactions work
- [ ] Test grab interactions work
- [ ] Test haptic feedback works
- [ ] Exit Play Mode

### 7.2 Standalone Build Test
- [ ] File → Build Settings
- [ ] Select target platform (Windows or Android)
- [ ] Build and run
- [ ] Test all accessibility modes
- [ ] Test all interactions
- [ ] Verify performance is acceptable

## Phase 8: Final Validation

### 8.1 Functionality Tests
- [ ] Default mode: Both controllers track naturally
- [ ] Switch mode: Right controller frozen, left mirrors frozen pose
- [ ] Mirror mode: Right controller tracks, left mirrors in real-time
- [ ] Mode switching works via keyboard (M key)
- [ ] Ray interactors work in all modes
- [ ] Grab interactions work
- [ ] Haptic feedback works
- [ ] UI (if implemented) displays correct mode

### 8.2 Performance Check
- [ ] Check frame rate in VR (should be stable)
- [ ] Monitor Console for warnings/errors
- [ ] Test for at least 5 minutes
- [ ] Verify no memory leaks

### 8.3 Code Quality
- [ ] No compilation errors
- [ ] No warnings in Console
- [ ] Code is commented appropriately
- [ ] Scripts follow naming conventions

## Phase 9: Documentation & Cleanup

### 9.1 Document Changes
- [ ] Update README with new Unity version requirement
- [ ] Document accessibility system usage
- [ ] List any known issues or limitations
- [ ] Create usage guide for research participants

### 9.2 Cleanup
- [ ] Remove backup/test files
- [ ] Remove unused Input Action assets
- [ ] Clean up any legacy XR components
- [ ] Organize project folders

### 9.3 Version Control
- [ ] Create git commit with migration changes
- [ ] Tag commit as "xri3-migration-complete"
- [ ] Push to remote repository

## Troubleshooting Reference

### If controllers don't track:
- Check TrackedPoseDriver component configuration
- Verify Input Action asset references
- Ensure OpenXR backend is active
- Check VR headset is connected and tracking

### If accessibility modes don't work:
- Verify ControllerAccessibilityManager has controller references
- Check script execution order (should be default)
- Ensure using localPosition/localRotation
- Check LateUpdate is running (add Debug.Log)

### If haptics don't work:
- Verify XRController component is present
- Check haptic action references in Input Actions
- Test with a known working haptic event

### If interactions don't work:
- Verify XRRayInteractor components still configured
- Check Input Action references for select/activate
- Ensure XR Interaction Manager exists in scene
- Test with XR Device Simulator in editor

## Resources

- Migration Guide: `MIGRATION_GUIDE.md`
- XRI 3.x Docs: https://docs.unity3d.com/Packages/com.unity.xr.interaction.toolkit@3.0/
- TrackedPoseDriver Docs: https://docs.unity3d.com/Packages/com.unity.inputsystem@1.7/manual/TrackedPoseDriver.html
- OpenXR Docs: https://docs.unity3d.com/Packages/com.unity.xr.openxr@1.11/

---

**Migration Start Date:** ___________  
**Migration Complete Date:** ___________  
**Tested By:** ___________  
**Notes:**
