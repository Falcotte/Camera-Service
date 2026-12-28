using System;
using System.Collections.Generic;
using AngryKoala.Services;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AngryKoala.Cameras
{
    public sealed class CameraInspectorEditorWindow : EditorWindow
    {
        private readonly List<(Component component, IReadOnlyList<CameraSetupIssue> issues)> _checks = new();
        private Vector2 _scroll;
        private double _nextCheck;

        private const double _checkInterval = 0.5;

        private void OnEnable() => Refresh();

        [MenuItem("Angry Koala/Cameras/Camera Inspector")]
        private static void OpenWindow() => GetWindow<CameraInspectorEditorWindow>("Camera Inspector").Show();

        private void OnInspectorUpdate()
        {
            if (EditorApplication.timeSinceStartup >= _nextCheck)
            {
                Refresh();
            }
            Repaint();
        }

        private void Refresh()
        {
            _nextCheck = EditorApplication.timeSinceStartup + _checkInterval;
            _checks.Clear();
            Inspect(typeof(CameraService));
            Inspect(typeof(CameraRoleBinding));
            Inspect(CameraSetupValidator.StackType);
            Inspect(CameraSetupValidator.OverlayType);
        }

        private void Inspect(Type componentType)
        {
            if (componentType == null)
            {
                return;
            }
            foreach (Component component in Object.FindObjectsByType(componentType, FindObjectsInactive.Include))
            {
                _checks.Add((component, CameraSetupValidator.Validate(component)));
            }
        }

        private void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            EditorGUILayout.LabelField("Registered service", EditorStyles.boldLabel);
            if (!EditorApplication.isPlaying)
            {
                EditorGUILayout.LabelField("Enter Play Mode to inspect the active camera.");
            }
            else if (ServiceLocator.TryGet<ICameraService>(out var service))
            {
                EditorGUILayout.LabelField("Active role", service.ActiveRole ?? "None");
                EditorGUILayout.ObjectField("Active camera", service.ActiveCamera, typeof(Camera), true);
            }
            else
            {
                EditorGUILayout.LabelField("No camera service registered.");
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Loaded scene bindings", EditorStyles.boldLabel);
            if (_checks.Count == 0)
            {
                EditorGUILayout.LabelField("No camera components to check.");
            }
            foreach (var (component, issues) in _checks)
            {
                if (!component)
                {
                    continue;
                }
                EditorGUILayout.ObjectField(component.gameObject.scene.name, component, component.GetType(), true);
                foreach (CameraSetupIssue issue in issues)
                {
                    EditorGUILayout.HelpBox($"{issue.Field} — {issue.Message}", issue.Severity);
                }
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
