using UnityEditor;
using UnityEngine;
using THEBADDEST;

namespace THEBADDEST
{
    /// <summary>
    /// Dialog for adding a new column with name and type selection
    /// </summary>
    public class AddColumnDialog : EditorWindow
    {
        private string columnName = "NewColumn";
        private CSVDataType columnType = CSVDataType.String;
        private System.Action<string, CSVDataType> onConfirm;

        public static void Show(System.Action<string, CSVDataType> onConfirm)
        {
            AddColumnDialog window = GetWindow<AddColumnDialog>(true, "Add Column");
            window.onConfirm = onConfirm;
            window.minSize = new Vector2(300, 120);
            window.maxSize = new Vector2(400, 150);
            window.ShowModal();
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(10);

            EditorGUILayout.LabelField("Column Name:", EditorStyles.boldLabel);
            GUI.SetNextControlName("ColumnNameField");
            columnName = EditorGUILayout.TextField(columnName);

            EditorGUILayout.Space(5);

            EditorGUILayout.LabelField("Data Type:", EditorStyles.boldLabel);
            columnType = (CSVDataType)EditorGUILayout.EnumPopup(columnType);

            EditorGUILayout.Space(10);

            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();

            if (GUILayout.Button("Add", GUILayout.Width(80)))
            {
                AddColumn();
            }

            if (GUILayout.Button("Cancel", GUILayout.Width(80)))
            {
                Close();
            }

            EditorGUILayout.EndHorizontal();

            if (Event.current.type == EventType.Layout)
            {
                EditorGUI.FocusTextInControl("ColumnNameField");
            }

            if (Event.current.type == EventType.KeyDown)
            {
                if (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter)
                {
                    AddColumn();
                    Event.current.Use();
                }
                else if (Event.current.keyCode == KeyCode.Escape)
                {
                    Close();
                    Event.current.Use();
                }
            }
        }

        private void AddColumn()
        {
            if (string.IsNullOrWhiteSpace(columnName))
            {
                EditorUtility.DisplayDialog("Error", "Column name cannot be empty!", "OK");
                return;
            }

            if (onConfirm != null)
            {
                onConfirm(columnName, columnType);
            }

            Close();
        }
    }
}
