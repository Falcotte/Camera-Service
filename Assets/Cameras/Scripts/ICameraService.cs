using System;
using AngryKoala.Services;
using UnityEngine;

namespace AngryKoala.Cameras
{
    public interface ICameraService : IService
    {
        Camera ActiveCamera { get; }
        string ActiveRole { get; }
        event Action<string, Camera> Changed;

        bool RegisterCamera(string role, Camera camera);
        bool UnregisterCamera(string role);
        bool Activate(string role);
        Vector3 WorldToScreen(Vector3 worldPosition);
        Vector3 ScreenToWorld(Vector3 screenPosition);
        void SetBounds(Bounds? bounds);
        void MoveTo(Vector3 position, float seconds = 0f);
        void ZoomTo(float value, float seconds = 0f);
        void Shake(float amplitude, float seconds);
        void StopEffects();
    }
}
