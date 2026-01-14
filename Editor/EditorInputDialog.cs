using UnityEditor;
using UnityEngine;

namespace THEBADDEST
{
    /// <summary>
    /// Simple input dialog window for Unity Editor
    /// </summary>
    public class EditorInputDialog : EditorWindow
    {
        private string inputText = "";
        private string message = "";
        private System.Action<string> onConfirm;
        private System.Action onCancel;

        public static void Show(string title, string message, System.Action<string> onConfirm, System.Action onCancel = null, string defaultValue = "")
        {
            EditorInputDialog window = GetWindow<EditorInputDialog>(true, title);
            window.message = message;
            window.inputText = defaultValue;
            window.onConfirm = onConfirm;
            window.onCancel = onCancel;
            window.minSize = new Vector2(300, 100);
            window.maxSize = new Vector2(400, 120);
            window.ShowModal();
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField(message, EditorStyles.wordWrappedLabel);
            EditorGUILayout.Space(5);

            GUI.SetNextControlName("InputField");
            inputText = EditorGUILayout.TextField(inputText);

            EditorGUILayout.Space(10);

            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();

            if (GUILayout.Button("OK", GUILayout.Width(60)))
            {
                if (onConfirm != null)
                    onConfirm(inputText);
                Close();
            }

            if (GUILayout.Button("Cancel", GUILayout.Width(60)))
            {
                if (onCancel != null)
                    onCancel();
                Close();
            }

            EditorGUILayout.EndHorizontal();

            if (Event.current.type == EventType.Layout)
            {
                EditorGUI.FocusTextInControl("InputField");
            }

            if (Event.current.type == EventType.KeyDown)
            {
                if (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter)
                {
                    if (onConfirm != null)
                        onConfirm(inputText);
                    Close();
                    Event.current.Use();
                }
                else if (Event.current.keyCode == KeyCode.Escape)
                {
                    if (onCancel != null)
                        onCancel();
                    Close();
                    Event.current.Use();
                }
            }
        }
    }
}
