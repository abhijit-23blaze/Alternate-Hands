# Accessibility System Architecture

## System Design Philosophy

### Problem Statement
In Unity 2023 + XRI 3.x, controller pose comes from `TrackedPoseDriver` which directly reads from OpenXR. To implement accessibility features like freezing or mirroring controllers, we need a way to override the tracked pose **after** the tracking system updates it, but **before** rendering.

### Solution
Use `LateUpdate()` to override controller transforms after `TrackedPoseDriver` has updated them in `Update()`. This provides a clean interception point without modifying the tracking system or Input Actions.

## Component Architecture

### System Hierarchy

```
XR Rig (XROrigin)
├── [ControllerAccessibilityManager] ←── Manages accessibility modes
└── Camera Offset
    ├── Main Camera
    ├── LeftHand Controller
    │   ├── TrackedPoseDriver ←────── Sets pose from OpenXR
    │   ├── XRController ←──────────── Handles input/haptics
    │   ├── XRRayInteractor ←───────── Handles interactions
    │   └── Model (visual)
    └── RightHand Controller
        ├── TrackedPoseDriver ←────── Sets pose from OpenXR
        ├── XRController ←──────────── Handles input/haptics
        ├── XRRayInteractor ←───────── Handles interactions
        └── Model (visual)
```

### Data Flow

#### Default Mode (No Intervention)
```
OpenXR Device
    ↓
Input System
    ↓
TrackedPoseDriver (Update)
    ↓
Controller Transform
    ↓
Render
```

#### Accessibility Mode (With Override)
```
OpenXR Device
    ↓
Input System
    ↓
TrackedPoseDriver (Update)
    ↓
Controller Transform
    ↓
[ControllerAccessibilityManager captures pose] (Update)
    ↓
[ControllerAccessibilityManager overrides pose] (LateUpdate)
    ↓
Controller Transform (modified)
    ↓
Render
```

## Component Breakdown

### 1. TrackedPoseDriver (Unity Built-in)

**Purpose**: Read tracking data from OpenXR and apply to Transform

**Configuration**:
- Tracking Type: Rotation And Position
- Update Type: Update And Before Render
- Position Input: Input Action for position (e.g., XRI LeftHand/Position)
- Rotation Input: Input Action for rotation (e.g., XRI LeftHand/Rotation)

**When It Runs**: `Update()` phase (built-in Unity component)

**What It Does**:
```csharp
// Simplified pseudo-code
void Update() {
    Vector3 position = ReadPositionFromInputAction();
    Quaternion rotation = ReadRotationFromInputAction();
    
    transform.localPosition = position;
    transform.localRotation = rotation;
}
```

### 2. ControllerAccessibilityManager (Custom)

**Purpose**: Override controller transforms to implement accessibility modes

**Key Properties**:
- `rightController`: Transform reference to right hand controller
- `leftController`: Transform reference to left hand controller
- `currentMode`: Current accessibility mode (Default/Switch/Mirror)

**Execution Phases**:

#### Update Phase
```csharp
void Update() {
    // Capture the tracked pose AFTER TrackedPoseDriver sets it
    if (currentMode != AccessibilityMode.Default) {
        rightTrackedPosition = rightController.localPosition;
        rightTrackedRotation = rightController.localRotation;
    }
    
    // Handle input for mode switching
    if (Input.GetKeyDown(KeyCode.M)) {
        CycleModes();
    }
}
```

#### LateUpdate Phase
```csharp
void LateUpdate() {
    // Override transforms AFTER all Update() calls
    switch (currentMode) {
        case AccessibilityMode.Default:
            // Do nothing, use native tracking
            break;
            
        case AccessibilityMode.Switch:
            // Freeze right, mirror to left
            rightController.localPosition = frozenRightPosition;
            rightController.localRotation = frozenRightRotation;
            MirrorPoseToLeft(frozenRightPosition, frozenRightRotation);
            break;
            
        case AccessibilityMode.Mirror:
            // Right tracks naturally, mirror to left
            MirrorPoseToLeft(rightTrackedPosition, rightTrackedRotation);
            break;
    }
}
```

### 3. XRController (Unity XRI)

**Purpose**: Handle input actions and haptic feedback

**NOT used for**: Tracking (that's TrackedPoseDriver's job now)

**Configuration**:
- Controller Node: LeftHand or RightHand
- Input Actions: Reference to Input Action asset
- Select Action, Activate Action, etc.

### 4. XRRayInteractor (Unity XRI)

**Purpose**: Handle ray-based interactions (pointing, selecting, grabbing)

**Unchanged**: Works the same in XRI 2.x and 3.x

**Reads**: Transform position/rotation (which may be overridden by accessibility manager)

## Timing Diagram

```
Frame N:
  ┌─────────────────────────────────────────────────────────┐
  │ Update Phase                                             │
  ├─────────────────────────────────────────────────────────┤
  │ 1. OpenXR updates device tracking data                  │
  │ 2. Input System processes input                         │
  │ 3. TrackedPoseDriver.Update() sets transform            │
  │    - rightController.localPosition = tracked pos        │
  │    - rightController.localRotation = tracked rot        │
  │ 4. ControllerAccessibilityManager.Update()              │
  │    - Captures rightTrackedPosition                      │
  │    - Captures rightTrackedRotation                      │
  │    - Handles mode switching input                       │
  ├─────────────────────────────────────────────────────────┤
  │ LateUpdate Phase                                        │
  ├─────────────────────────────────────────────────────────┤
  │ 5. ControllerAccessibilityManager.LateUpdate()          │
  │    - Checks current mode                                │
  │    - Overrides transforms if needed:                    │
  │      * Switch: Freeze right, mirror to left             │
  │      * Mirror: Keep right, mirror to left               │
  │      * Default: No change                               │
  ├─────────────────────────────────────────────────────────┤
  │ Render Phase                                            │
  ├─────────────────────────────────────────────────────────┤
  │ 6. Camera renders controllers at final positions        │
  └─────────────────────────────────────────────────────────┘
```

## Accessibility Modes

### Mode 1: Default
```
Right Controller: [TrackedPoseDriver] → Transform
Left Controller:  [TrackedPoseDriver] → Transform

No intervention, pure OpenXR tracking
```

### Mode 2: Switch
```
Right Controller: [TrackedPoseDriver] → [OVERRIDDEN in LateUpdate]
                                        → Frozen at capture position
                                        
Left Controller:  [TrackedPoseDriver] → [OVERRIDDEN in LateUpdate]
                                        → Mirrored from frozen right pose

User sees: Right hand frozen, left hand mirrors where right was
```

### Mode 3: Mirror
```
Right Controller: [TrackedPoseDriver] → Transform
                                        (No override, tracks naturally)
                                        
Left Controller:  [TrackedPoseDriver] → [OVERRIDDEN in LateUpdate]
                                        → Mirrored from current right pose

User sees: Right hand tracks, left hand mirrors right in real-time
```

## Mirroring Algorithm

### Position Mirroring
```csharp
// Assuming XR Rig coordinate system:
// +X = Right, +Y = Up, +Z = Forward

Vector3 MirrorPosition(Vector3 rightPos) {
    // Flip across X axis (left/right)
    return new Vector3(-rightPos.x, rightPos.y, rightPos.z);
}
```

### Rotation Mirroring
```csharp
Quaternion MirrorRotation(Quaternion rightRot) {
    // Convert to Euler angles
    Vector3 euler = rightRot.eulerAngles;
    
    // Mirror: flip Y and Z axes
    // This creates a "reflection" of the orientation
    Quaternion mirrored = Quaternion.Euler(
        euler.x,           // Keep X (pitch)
        -euler.y + 180f,   // Flip Y (yaw) and add 180° for facing direction
        -euler.z           // Flip Z (roll)
    );
    
    return mirrored;
}
```

**Why this works**:
- X axis (pitch): Forward/backward tilt - same on both sides
- Y axis (yaw): Left/right rotation - needs flipping
- Z axis (roll): Twist - needs flipping
- The +180° on Y compensates for the coordinate system flip

### Example: Right Hand Palm Down
```
Right hand pose:
  Position: (0.3, 1.0, 0.4)  [30cm right, 1m up, 40cm forward]
  Rotation: (0°, 270°, 0°)   [no pitch, facing left, no roll]

Mirrored left hand pose:
  Position: (-0.3, 1.0, 0.4) [30cm left, 1m up, 40cm forward]
  Rotation: (0°, 90°, 0°)    [no pitch, facing right, no roll]
```

## Script Execution Order

Unity's default execution order is used (no custom script execution order needed):

1. **Update Phase** (all scripts):
   - `TrackedPoseDriver.Update()` (built-in, runs early)
   - `ControllerAccessibilityManager.Update()` (captures pose)

2. **LateUpdate Phase** (all scripts):
   - `ControllerAccessibilityManager.LateUpdate()` (overrides pose)

This natural order ensures:
- TrackedPoseDriver always runs first (sets tracking data)
- Accessibility manager captures that data
- Accessibility manager overrides in LateUpdate (after all Update calls)

## Why This Design?

### ✅ Advantages

1. **Clean Separation of Concerns**
   - Tracking system (TrackedPoseDriver) unchanged
   - Accessibility system (Manager) is isolated
   - Easy to enable/disable accessibility

2. **No Tracking System Modifications**
   - Doesn't touch Input Actions
   - Doesn't modify OpenXR bindings
   - Doesn't hack TrackedPoseDriver

3. **Easy to Extend**
   - Add new modes by extending the switch statement
   - Add smooth transitions in LateUpdate
   - Add blending between poses

4. **Performance Efficient**
   - Only transform overrides (cheap)
   - No additional tracking queries
   - No GC allocations

5. **Research-Friendly**
   - Can log exact pose overrides
   - Can compare tracked vs displayed pose
   - Easy to A/B test different algorithms

### ⚠️ Potential Issues

1. **Interactor Confusion**
   - XRRayInteractor reads from Transform (which we override)
   - Solution: This is desired behavior (interactor follows visual)

2. **Physics Interactions**
   - If controllers have Rigidbody, physics might conflict
   - Solution: Use kinematic Rigidbodies or override in FixedUpdate

3. **Network Sync**
   - Overridden poses might not sync correctly in multiplayer
   - Solution: Sync the accessibility mode, not the raw poses

## Future Enhancements

### Smooth Transitions
```csharp
void LateUpdate() {
    // Lerp between tracked and overridden pose
    float t = transitionProgress;
    Vector3 finalPos = Vector3.Lerp(trackedPos, overridePos, t);
    Quaternion finalRot = Quaternion.Slerp(trackedRot, overrideRot, t);
}
```

### Pose Recording/Playback
```csharp
// Record mode: Store poses over time
List<PoseFrame> recordedPoses;

void LateUpdate() {
    if (isRecording) {
        recordedPoses.Add(new PoseFrame(Time.time, rightController.localPosition, ...));
    } else if (isPlayback) {
        PoseFrame frame = GetPoseAtTime(playbackTime);
        rightController.localPosition = frame.position;
        rightController.localRotation = frame.rotation;
    }
}
```

### Partial Mirroring
```csharp
// Mirror only position OR only rotation
void ApplyPartialMirrorMode() {
    // Mirror position but keep original rotation
    leftController.localPosition = MirrorPosition(rightTrackedPosition);
    // leftController.localRotation = left's tracked rotation (not overridden)
}
```

## Testing Strategy

### Unit Tests (Conceptual)
```csharp
[Test]
public void TestMirrorPosition() {
    Vector3 right = new Vector3(0.5f, 1.0f, 0.3f);
    Vector3 expected = new Vector3(-0.5f, 1.0f, 0.3f);
    Vector3 actual = MirrorPosition(right);
    Assert.AreEqual(expected, actual);
}

[Test]
public void TestModeTransition() {
    manager.SetMode(AccessibilityMode.Switch);
    Assert.AreEqual(AccessibilityMode.Switch, manager.GetCurrentMode());
    
    manager.CycleModes();
    Assert.AreEqual(AccessibilityMode.Mirror, manager.GetCurrentMode());
}
```

### Integration Tests
1. **Default Mode**: Verify no pose override occurs
2. **Switch Mode**: Verify right controller freezes, left mirrors
3. **Mirror Mode**: Verify right tracks, left mirrors in real-time
4. **Mode Switching**: Verify smooth transitions between modes
5. **Interaction**: Verify ray interactors work with overridden poses

### VR Testing Checklist
- [ ] Controllers track in Default mode
- [ ] Right controller freezes in Switch mode
- [ ] Left controller mirrors right in Switch mode
- [ ] Both controllers move correctly in Mirror mode
- [ ] Ray interactors point correctly in all modes
- [ ] Grab interactions work in all modes
- [ ] UI interactions work in all modes
- [ ] Performance is acceptable (no frame drops)

## Comparison to Old System

### Action-Based System (XRI 2.x)
```
To override pose:
1. Create custom Input Actions
2. Swap Input Action references on XRActionBasedController
3. Implement Input Action callbacks
4. Generate pose data from callbacks

Pros: Direct control of input source
Cons: Invasive, requires Input Action hacking, complex
```

### TrackedPoseDriver System (XRI 3.x)
```
To override pose:
1. Let TrackedPoseDriver update transform
2. Override transform in LateUpdate()

Pros: Simple, clean, non-invasive
Cons: Must understand Unity execution order
```

**Winner**: TrackedPoseDriver approach is cleaner and more maintainable.

---

**Document Version**: 1.0  
**Last Updated**: February 6, 2026  
**Related Files**:
- `ControllerAccessibilityManager.cs` - Implementation
- `README.md` - User documentation
- `../../../MIGRATION_GUIDE.md` - Migration guide
