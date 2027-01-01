using UI.General;
using UnityEditor;

namespace Editor
{
    [CustomEditor(typeof(ButtonAnimation)), CanEditMultipleObjects]
    public class ButtonAnimationEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var animationType = serializedObject.FindProperty("animationType");
            EditorGUILayout.PropertyField(animationType);
            if (!animationType.hasMultipleDifferentValues)
            {
                switch ((ButtonAnimation.AnimationType)animationType.enumValueIndex)
                {
                    case ButtonAnimation.AnimationType.StretchSquash:
                        DrawField("stretchScaleMultiplier");
                        DrawField("squashScaleMultiplier");
                        DrawField("animationDuration");
                        break;
                    case ButtonAnimation.AnimationType.TiltStretch:
                        DrawMotionSettings("tiltStretch");
                        break;
                    case ButtonAnimation.AnimationType.SquashJump:
                        DrawMotionSettings("squashJump");
                        break;
                    case ButtonAnimation.AnimationType.HeartbeatSpin:
                        DrawMotionSettings("heartbeatSpin");
                        break;
                }
            }

            DrawField("startDelay");
            DrawField("animationInterval");
            serializedObject.ApplyModifiedProperties();
        }

        private void DrawMotionSettings(string propertyName)
        {
            var settings = serializedObject.FindProperty(propertyName);
            EditorGUILayout.PropertyField(settings.FindPropertyRelative("amount"));
            EditorGUILayout.PropertyField(settings.FindPropertyRelative("duration"));
        }

        private void DrawField(string propertyName)
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty(propertyName));
        }
    }
}
