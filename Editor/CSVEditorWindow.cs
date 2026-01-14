using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using THEBADDEST;

namespace THEBADDEST
{
    /// <summary>
    /// Main EditorWindow for CSV Editor with split-panel layout
    /// </summary>
    public class CSVEditorWindow : EditorWindow
    {
        private Vector2 tableListScrollPosition;
        private List<string> tableNames = new List<string>();
        private string selectedTableName = "";
        private CSVTable selectedTable;
        private CSVTableUI tableUI;
        private bool needsRefresh = true;
        private float splitPanelWidth = 250f;
        private bool isResizing = false;

        [MenuItem("Tools/CSV Editor")]
        public static void ShowWindow()
        {
            CSVEditorWindow window = GetWindow<CSVEditorWindow>("CSV Editor");
            window.minSize = new Vector2(800, 500);
        }

        private void OnEnable()
        {
            tableUI = new CSVTableUI();
            RefreshTableList();
        }

        private void OnGUI()
        {
            // Draw split panel
            DrawSplitPanel();

            // Handle events
            HandleEvents();
        }

        private void DrawSplitPanel()
        {
            EditorGUILayout.BeginHorizontal();

            // Left panel - Table list (1/4 width)
            if (splitPanelWidth < 200f) splitPanelWidth = 200f;
            if (splitPanelWidth > position.width * 0.4f) splitPanelWidth = position.width * 0.4f;
            if (splitPanelWidth == 0) splitPanelWidth = position.width * 0.25f;

            float leftPanelWidth = splitPanelWidth;

            DrawTableListPanel(leftPanelWidth);

            // Resize handle
            DrawResizeHandle(leftPanelWidth);

            // Right panel - Table details (3/4 width)
            float rightPanelWidth = position.width - leftPanelWidth - 5f;
            DrawTableDetailsPanel(rightPanelWidth);

            EditorGUILayout.EndHorizontal();
        }

        private void DrawTableListPanel(float width)
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(width));

            // Header
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            EditorGUILayout.LabelField("Tables", EditorStyles.boldLabel);
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();

            // Buttons
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Create Table", GUILayout.Height(25)))
            {
                ShowCreateTableDialog();
            }
            if (GUILayout.Button("Import CSV", GUILayout.Height(25)))
            {
                ImportCSVFile();
            }
            EditorGUILayout.EndHorizontal();
            
            // Export button
            if (GUILayout.Button("Export CSV", GUILayout.Height(25)))
            {
                ExportCSVFile();
            }

            // Refresh button
            if (GUILayout.Button("Refresh List", GUILayout.Height(20)))
            {
                RefreshTableList();
            }

            EditorGUILayout.Space(5);

            // Table list
            tableListScrollPosition = EditorGUILayout.BeginScrollView(tableListScrollPosition);

            if (tableNames.Count == 0)
            {
                EditorGUILayout.HelpBox("No tables found. Create a new table or import a CSV file.", MessageType.Info);
            }
            else
            {
                foreach (string tableName in tableNames)
                {
                    DrawTableListItem(tableName);
                }
            }

            EditorGUILayout.EndScrollView();

            EditorGUILayout.EndVertical();
        }

        private void DrawTableListItem(string tableName)
        {
            bool isSelected = selectedTableName == tableName;

            EditorGUILayout.BeginHorizontal();

            // Selection button with double-click to rename
            if (GUILayout.Button(tableName, isSelected ? EditorStyles.miniButtonMid : EditorStyles.label,
                GUILayout.Height(20), GUILayout.ExpandWidth(true)))
            {
                if (Event.current.clickCount == 2)
                {
                    ShowRenameTableDialog(tableName);
                }
                else
                {
                    SelectTable(tableName);
                }
            }

            // Context menu for rename/delete
            if (Event.current.type == EventType.ContextClick)
            {
                Rect buttonRect = GUILayoutUtility.GetLastRect();
                if (buttonRect.Contains(Event.current.mousePosition))
                {
                    ShowTableContextMenu(tableName);
                    Event.current.Use();
                }
            }

            // Delete button
            if (GUILayout.Button("×", EditorStyles.miniButtonRight, GUILayout.Width(20), GUILayout.Height(20)))
            {
                if (EditorUtility.DisplayDialog("Delete Table",
                    $"Are you sure you want to delete table '{tableName}'?", "Yes", "No"))
                {
                    DeleteTable(tableName);
                }
            }

            EditorGUILayout.EndHorizontal();
        }

        private void ShowTableContextMenu(string tableName)
        {
            GenericMenu menu = new GenericMenu();
            menu.AddItem(new GUIContent("Rename Table"), false, () => ShowRenameTableDialog(tableName));
            menu.AddItem(new GUIContent("Export CSV"), false, () =>
            {
                if (selectedTableName == tableName)
                {
                    ExportCSVFile();
                }
            });
            menu.AddItem(new GUIContent("Delete Table"), false, () =>
            {
                if (EditorUtility.DisplayDialog("Delete Table",
                    $"Are you sure you want to delete table '{tableName}'?", "Yes", "No"))
                {
                    DeleteTable(tableName);
                }
            });
            menu.ShowAsContext();
        }

        private void ShowRenameTableDialog(string oldTableName)
        {
            EditorInputDialog.Show("Rename Table", "Enter new table name:",
                (newTableName) =>
                {
                    if (!string.IsNullOrEmpty(newTableName) && newTableName != oldTableName)
                    {
                        RenameTable(oldTableName, newTableName);
                    }
                },
                null,
                oldTableName);
        }

        private void RenameTable(string oldTableName, string newTableName)
        {
            // Check if new name already exists
            if (tableNames.Contains(newTableName))
            {
                EditorUtility.DisplayDialog("Error", $"Table '{newTableName}' already exists!", "OK");
                return;
            }

            // Load the table
            CSVTable table = CSVTableManager.LoadTable(oldTableName);
            if (table == null)
            {
                EditorUtility.DisplayDialog("Error", $"Could not load table '{oldTableName}'", "OK");
                return;
            }

            // Update table name
            table.TableName = newTableName;

            // Save with new name
            string oldFilePath = table.FilePath;
            string newFilePath = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(oldFilePath), $"{newTableName}.csv");
            table.SetFilePath(newFilePath);

            if (CSVTableManager.SaveTable(table))
            {
                // Delete old file
                CSVTableManager.DeleteTable(oldTableName);

                // Update selection if this was the selected table
                if (selectedTableName == oldTableName)
                {
                    selectedTableName = newTableName;
                    selectedTable = table;
                    tableUI.CurrentTable = table;
                }

                RefreshTableList();
            }
            else
            {
                EditorUtility.DisplayDialog("Error", "Failed to rename table!", "OK");
            }
        }

        private void DrawResizeHandle(float leftPanelWidth)
        {
            Rect resizeRect = new Rect(leftPanelWidth, 0, 5, position.height);
            EditorGUI.DrawRect(resizeRect, new Color(0.3f, 0.3f, 0.3f, 1f));

            EditorGUIUtility.AddCursorRect(resizeRect, MouseCursor.ResizeHorizontal);

            if (Event.current.type == EventType.MouseDown && resizeRect.Contains(Event.current.mousePosition))
            {
                isResizing = true;
            }

            if (isResizing)
            {
                if (Event.current.type == EventType.MouseDrag)
                {
                    splitPanelWidth = Event.current.mousePosition.x;
                    if (splitPanelWidth < 200f) splitPanelWidth = 200f;
                    if (splitPanelWidth > position.width * 0.4f) splitPanelWidth = position.width * 0.4f;
                    Repaint();
                }
                else if (Event.current.type == EventType.MouseUp)
                {
                    isResizing = false;
                }
            }
        }

        private void DrawTableDetailsPanel(float width)
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(width));

            // Header
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            if (selectedTable != null)
            {
                string tableNameDisplay = $"Table: {selectedTable.TableName}";
                if (selectedTable.IsDirty)
                {
                    tableNameDisplay += " *";
                }
                EditorGUILayout.LabelField(tableNameDisplay, EditorStyles.boldLabel);
            }
            else
            {
                EditorGUILayout.LabelField("No table selected", EditorStyles.boldLabel);
            }
            EditorGUILayout.EndHorizontal();

            // Table UI
            tableUI.DrawTableUI();

            EditorGUILayout.EndVertical();
        }

        private void HandleEvents()
        {
            // Handle keyboard shortcuts
            if (Event.current.type == EventType.KeyDown)
            {
                // Copy (Ctrl+C)
                if (Event.current.control && Event.current.keyCode == KeyCode.C)
                {
                    // Copy functionality
                    Event.current.Use();
                }
                // Paste (Ctrl+V)
                else if (Event.current.control && Event.current.keyCode == KeyCode.V)
                {
                    // Paste functionality
                    Event.current.Use();
                }
            }
        }

        private void RefreshTableList()
        {
            tableNames = CSVTableManager.GetAllTableNames();
            needsRefresh = false;

            // If selected table no longer exists, clear selection
            if (!string.IsNullOrEmpty(selectedTableName) && !tableNames.Contains(selectedTableName))
            {
                selectedTableName = "";
                selectedTable = null;
                tableUI.CurrentTable = null;
            }
        }

        private void SelectTable(string tableName)
        {
            if (selectedTableName == tableName && selectedTable != null)
                return;

            selectedTableName = tableName;
            selectedTable = CSVTableManager.LoadTable(tableName);
            tableUI.CurrentTable = selectedTable;
        }

        private void ShowCreateTableDialog()
        {
            CreateTableDialog.Show((tableName, headers, types) =>
            {
                if (!string.IsNullOrEmpty(tableName))
                {
                    CSVTable newTable = CSVTableManager.CreateTable(tableName, headers, types);
                    if (newTable != null)
                    {
                        RefreshTableList();
                        SelectTable(tableName);
                    }
                }
            });
        }

        private void ImportCSVFile()
        {
            string path = EditorUtility.OpenFilePanel("Import CSV File", "Assets", "csv");
            if (!string.IsNullOrEmpty(path))
            {
                CSVTable importedTable = CSVTableManager.ImportCSVFile(path);
                if (importedTable != null)
                {
                    RefreshTableList();
                    SelectTable(importedTable.TableName);
                }
            }
        }

        private void DeleteTable(string tableName)
        {
            CSVTableManager.DeleteTable(tableName);

            if (selectedTableName == tableName)
            {
                selectedTableName = "";
                selectedTable = null;
                tableUI.CurrentTable = null;
            }

            RefreshTableList();
        }

        private void OnProjectChange()
        {
            needsRefresh = true;
        }

        private void Update()
        {
            if (needsRefresh)
            {
                RefreshTableList();
            }
            
            // Auto-save
            if (selectedTable != null)
            {
                CSVAutoSaveManager.Update(selectedTable);
            }
        }
        
        private void ExportCSVFile()
        {
            if (selectedTable == null)
            {
                EditorUtility.DisplayDialog("Export CSV", "No table selected.", "OK");
                return;
            }
            
            string defaultFileName = $"{selectedTable.TableName}.csv";
            string path = EditorUtility.SaveFilePanel("Export CSV File", "", defaultFileName, "csv");
            if (!string.IsNullOrEmpty(path))
            {
                // Get filtered rows and selected columns from tableUI if available
                // For now, export all data
                if (CSVTableManager.ExportTableToFile(selectedTable, path))
                {
                    EditorUtility.DisplayDialog("Export CSV", "Table exported successfully!", "OK");
                }
                else
                {
                    EditorUtility.DisplayDialog("Export CSV", "Failed to export table.", "OK");
                }
            }
        }
    }
}
