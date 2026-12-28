using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AngryKoala.Cameras
{
    public static class CameraSetupValidator
    {
        // The core Editor assembly also runs in projects without URP.
        internal static readonly Type StackType =
            Type.GetType("AngryKoala.Cameras.CameraStackBinding, AngryKoala.Cameras.Urp");
        internal static readonly Type OverlayType =
            Type.GetType("AngryKoala.Cameras.CameraOverlayBinding, AngryKoala.Cameras.Urp");
        private static readonly Type _cameraDataType = Type.GetType(
            "UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");

        /// <summary>
        /// Checks serialized camera settings without activating cameras, adding URP data or changing the stack.
        /// Runtime registration is valid, so an empty binding list and a blank initial role are allowed.
        /// </summary>
        public static IReadOnlyList<CameraSetupIssue> Validate(Component component)
        {
            if (!component)
            {
                throw new ArgumentNullException(nameof(component));
            }

            var issues = new List<CameraSetupIssue>();
            switch (component)
            {
                case CameraService service:
                    CheckService(service, issues);
                    break;
                case CameraRoleBinding binding:
                    CheckRoleBinding(binding, issues);
                    break;
                case Behaviour stack when stack.GetType() == StackType && stack.enabled:
                    CheckStack(stack, issues);
                    break;
                case Behaviour overlay when overlay.GetType() == OverlayType && overlay.enabled:
                    CheckOverlay(overlay.GetComponent<Camera>(), "m_GameObject", issues);
                    break;
            }
            return issues;
        }

        private static void CheckService(CameraService service, List<CameraSetupIssue> issues)
        {
            using var settings = new SerializedObject(service);
            SerializedProperty bindings = settings.FindProperty("_bindings");
            var roles = new HashSet<string>(StringComparer.Ordinal);
            bool usesStack = StackType != null && Array.Exists(service.GetComponents(StackType),
                component => component is Behaviour stack && stack.enabled);
            for (int index = 0; index < bindings.arraySize; index++)
            {
                SerializedProperty row = bindings.GetArrayElementAtIndex(index);
                SerializedProperty role = row.FindPropertyRelative("Role");
                SerializedProperty reference = row.FindPropertyRelative("Camera");
                var camera = reference.objectReferenceValue as Camera;
                if (string.IsNullOrWhiteSpace(role.stringValue))
                {
                    issues.Add(new CameraSetupIssue("BlankRole", role.propertyPath, "Enter a camera role."));
                }
                else if (!roles.Add(role.stringValue))
                {
                    issues.Add(new CameraSetupIssue("DuplicateRole", role.propertyPath,
                        $"Camera role '{role.stringValue}' is already assigned."));
                }
                if (!camera)
                {
                    issues.Add(new CameraSetupIssue("MissingCamera", reference.propertyPath, "Assign a camera."));
                }
                else if (usesStack && !HasRenderType(camera, "Base"))
                {
                    issues.Add(new CameraSetupIssue("InvalidBaseCamera", reference.propertyPath,
                        $"Configure '{camera.name}' as a URP Base camera for stacking."));
                }
            }

            SerializedProperty initial = settings.FindProperty("_initialRole");
            if (!string.IsNullOrWhiteSpace(initial.stringValue) && !roles.Contains(initial.stringValue))
            {
                issues.Add(new CameraSetupIssue("UnknownInitialRole", initial.propertyPath,
                    $"Bind '{initial.stringValue}' before startup or leave the initial role empty."));
            }
        }

        private static void CheckRoleBinding(CameraRoleBinding binding, List<CameraSetupIssue> issues)
        {
            using var settings = new SerializedObject(binding);
            SerializedProperty serviceReference = settings.FindProperty("_service");
            SerializedProperty targetReference = settings.FindProperty("_target");
            bool blankRole = string.IsNullOrWhiteSpace(settings.FindProperty("_role").stringValue);
            if (blankRole && serviceReference.objectReferenceEntityIdValue == default &&
                targetReference.objectReferenceEntityIdValue == default)
            {
                issues.Add(new CameraSetupIssue("UnconfiguredRoleBinding", "_role",
                    "Call Bind at runtime or assign the service, role and target.", MessageType.Warning));
                return;
            }

            var service = serviceReference.objectReferenceValue as CameraService;
            var target = targetReference.objectReferenceValue as Behaviour;
            if (!service)
            {
                issues.Add(new CameraSetupIssue("MissingService", "_service", "Assign the camera service."));
            }
            if (blankRole)
            {
                issues.Add(new CameraSetupIssue("BlankRole", "_role", "Enter the role that enables the target."));
            }
            if (!target || target == binding || target == service)
            {
                issues.Add(new CameraSetupIssue("InvalidTarget", "_target",
                    "Assign a Behaviour other than this binding or its camera service."));
            }
        }

        private static void CheckStack(Component stack, List<CameraSetupIssue> issues)
        {
            if (!stack.GetComponent<CameraService>())
            {
                issues.Add(new CameraSetupIssue("MissingService", "m_GameObject",
                    "Add CameraService beside CameraStackBinding."));
            }
            using var settings = new SerializedObject(stack);
            var overlay = settings.FindProperty("_overlay").objectReferenceValue as Camera;
            if (overlay)
            {
                CheckOverlay(overlay, "_overlay", issues);
            }
        }

        private static void CheckOverlay(Camera camera, string field, List<CameraSetupIssue> issues)
        {
            if (!camera || !HasRenderType(camera, "Overlay"))
            {
                issues.Add(new CameraSetupIssue("InvalidOverlayCamera", field,
                    "Use a separate URP camera with Render Type set to Overlay."));
            }
        }

        private static bool HasRenderType(Camera camera, string expected)
        {
            Component data = _cameraDataType == null ? null : camera.GetComponent(_cameraDataType);
            return data && _cameraDataType.GetProperty("renderType")?.GetValue(data)?.ToString() == expected;
        }
    }
}
