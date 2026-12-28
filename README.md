# Angry Koala Cameras

Install the Service Locator 2.0.0 or later package and this repository's `Assets/Cameras` directory through Unity Package Manager. Reference `AngryKoala.Services` and `AngryKoala.Cameras` in your assembly. Unity 6000.6 is the target.

Add these entries to the dependencies in the project's package manifest.

```json
"com.angrykoala.services": "https://github.com/Falcotte/Service-Locator.git?path=/Assets/Services#v2.0.1",
"com.angrykoala.cameras": "https://github.com/Falcotte/Camera-Service.git?path=/Assets/Cameras#v1.0.1"
```

Place one CameraService in GameScene. Supply bindings and an initial role in the Inspector, or register active GameObjects with Camera components from code. Registration disables inactive camera components. The caller owns GameObjects, listeners and destruction. Unregister before unloading a role.

Inspector bindings and the initial role are ready when registration callbacks run. A second automatically registering CameraService disables itself before changing any cameras. For manual registration, turn off Auto Register and call Register after the previous host deregisters.

```csharp
var cameras = ServiceLocator.Get<ICameraService>();
cameras.RegisterCamera("world", world);
cameras.Activate("world");
cameras.SetBounds(new Bounds(Vector3.zero, new Vector3(100, 100, 100)));
cameras.MoveTo(new Vector3(0, 5, -12), 0.5f);
cameras.ZoomTo(45f, 0.3f);
cameras.Shake(0.15f, 0.2f);
```

Roles are case-sensitive. Unknown activations and duplicate keys return false. Multiple roles may share the same camera. Switching cancels motion and removes shake. Bounds constrain the world position during service moves. Pass null to clear bounds. Zoom uses orthographic size or vertical field of view in degrees. Durations use unscaled seconds. ScreenToWorld uses the camera depth in the input z coordinate. Activate a camera before calling motion or projection methods.

## Optional adapters

For Cinemachine, register the same physical camera with its Brain under each role. Add one CameraRoleBinding per virtual camera, assign its service, role and virtual camera Behaviour. The binding enables the target for the selected role and restores its previous state on disable. The Brain controls lens, movement and blending. This adapter works with any Behaviour and needs no Cinemachine assembly.

For URP 17+, add CameraStackBinding beside CameraService. Configure the managed cameras as Base and each separate UI camera as Overlay. Keep UI cameras outside the role list.

In the development version, add CameraOverlayBinding directly to each UI camera and leave the manual Overlay field empty. The UI and gameplay scenes can load in either order. The binding follows the registered CameraService across replacements, and CameraStackBinding moves the overlays when roles change. Disable the UI binding to withdraw its camera. Other bindings and stack entries the game already owns are preserved.

Manual setup still works. Assign one overlay in the Inspector or call SetOverlay from UIScene and clear it when the UI unloads. Remove these manual calls when switching that camera to automatic binding. The manual Overlay property reports the manually assigned camera only. Projects without URP skip the optional AngryKoala.Cameras.Urp assembly. Reference that assembly from scripts that use the adapters.

## Tests

Include `com.angrykoala.cameras` in the project manifest's testables. Run Play Mode filter `AngryKoala.Cameras.Tests` in a clean test scene. The overlay tests need an active URP asset with a renderer that supports camera stacking.
