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
    }
}
