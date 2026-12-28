using UnityEditor;

namespace AngryKoala.Cameras
{
    public sealed class CameraSetupIssue
    {
        public string Code { get; }
        public string Field { get; }
        public string Message { get; }
        public MessageType Severity { get; }

        internal CameraSetupIssue(string code, string field, string message, MessageType severity = MessageType.Error)
        {
            Code = code;
            Field = field;
            Message = message;
            Severity = severity;
        }
    }
}
