using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using THEBADDEST;

namespace THEBADDEST
{
    /// <summary>
    /// Dialog window for creating a new CSV table with columns
    /// </summary>
    public class CreateTableDialog : EditorWindow
    {
        private string tableName = "";
        private List<ColumnDefinition> columns = new List<ColumnDefinition>();
        private Vector2 scrollPosition;
        private System.Action<string, List<string>, List<CSVDataType>> onConfirm;

        private class ColumnDefinition
        {
            public string name = "Column";
            public CSVDataType type = CSVDataType.String;
        }

        public static void Show(System.Action<string, List<string>, List<CSVDataType>> onConfirm)
        {
            CreateTableDialog window = GetWindow<CreateTableDialog>(true, "Create New Table");
            window.onConfirm = onConfirm;
            window.minSize = new Vector2(400, 300);
            window.maxSize = new Vector2(500, 500);
            window.ShowModal();
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(10);

            // Table name
            EditorGUILayout.LabelField("Table Name:", EditorStyles.boldLabel);
            tableName = EditorGUILayout.TextField(tableName);

            EditorGUILayout.Space(10);

            // Columns
            EditorGUILayout.LabelField("Columns:", EditorStyles.boldLabel);

            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

            if (columns.Count == 0)
            {
                columns.Add(new ColumnDefinition());
            }

            for (int i = 0; i < columns.Count; i++)
            {
                EditorGUILayout.BeginHorizontal();

                columns[i].name = EditorGUILayout.TextField(columns[i].name, GUILayout.Width(200));
                columns[i].type = (CSVDataType)EditorGUILayout.EnumPopup(columns[i].type, GUILayout.Width(100));

                if (GUILayout.Button("×", EditorStyles.miniButtonRight, GUILayout.Width(25)))
                {
                    columns.RemoveAt(i);
                    i--;
                }

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();

            EditorGUILayout.Space(5);

            // Add column button
            if (GUILayout.Button("Add Column"))
            {
                columns.Add(new ColumnDefinition { name = $"Column{columns.Count + 1}" });
            }

            EditorGUILayout.Space(10);

            // Buttons
            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();

            if (GUILayout.Button("Create", GUILayout.Width(80)))
            {
                CreateTable();
            }

            if (GUILayout.Button("Cancel", GUILayout.Width(80)))
            {
                Close();
            }

            EditorGUILayout.EndHorizontal();

            // Handle Enter key
            if (Event.current.type == EventType.KeyDown)
            {
                if (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter)
                {
                    CreateTable();
                    Event.current.Use();
                }
                else if (Event.current.keyCode == KeyCode.Escape)
                {
                    Close();
                    Event.current.Use();
                }
            }
        }

        private void CreateTable()
        {
            if (string.IsNullOrWhiteSpace(tableName))
            {
                EditorUtility.DisplayDialog("Error", "Table name cannot be empty!", "OK");
                return;
            }

            if (columns.Count == 0)
            {
                EditorUtility.DisplayDialog("Error", "Table must have at least one column!", "OK");
                return;
            }

            // Validate column names
            for (int i = 0; i < columns.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(columns[i].name))
                {
                    EditorUtility.DisplayDialog("Error", $"Column {i + 1} name cannot be empty!", "OK");
                    return;
                }
            }

            // Check for duplicate column names
            HashSet<string> columnNames = new HashSet<string>();
            foreach (var col in columns)
            {
                if (columnNames.Contains(col.name))
                {
                    EditorUtility.DisplayDialog("Error", $"Duplicate column name: {col.name}", "OK");
                    return;
                }
                columnNames.Add(col.name);
            }

            List<string> headerNames = new List<string>();
            List<CSVDataType> types = new List<CSVDataType>();

            foreach (var col in columns)
            {
                headerNames.Add(col.name);
                types.Add(col.type);
            }

            if (onConfirm != null)
            {
                onConfirm(tableName, headerNames, types);
            }

            Close();
        }
    }
}
