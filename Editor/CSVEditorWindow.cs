using System.Collections.Generic;
using System.Linq;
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
        private List<string> tableNames = new List<string>(); // Legacy support
        private Dictionary<string, List<string>> fileTables = new Dictionary<string, List<string>>(); // filePath -> list of table names
        private Dictionary<string, bool> expandedFiles = new Dictionary<string, bool>(); // Track expanded state
        private string selectedTableId = ""; // Format: "filePath:tableName"
        private string selectedFilePath = "";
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

            // Define table ranges button (works on the currently selected file)
            using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(selectedFilePath)))
            {
                if (GUILayout.Button("Define Table Ranges", GUILayout.Height(20)))
                {
                    if (!string.IsNullOrEmpty(selectedFilePath))
                    {
                        RowRangeTableDialog.Show(selectedFilePath);
                    }
                }
            }

            EditorGUILayout.Space(5);

            // Table list
            tableListScrollPosition = EditorGUILayout.BeginScrollView(tableListScrollPosition);

            if (fileTables.Count == 0)
            {
                EditorGUILayout.HelpBox("No tables found. Create a new table or import a CSV file.", MessageType.Info);
            }
            else
            {
                foreach (var kvp in fileTables)
                {
                    string filePath = kvp.Key;
                    string fileName = System.IO.Path.GetFileNameWithoutExtension(filePath);
                    List<string> tablesInFile = kvp.Value;
                    
                    DrawFileNode(filePath, fileName, tablesInFile);
                }
            }

            EditorGUILayout.EndScrollView();

            EditorGUILayout.EndVertical();
        }

        private void DrawFileNode(string filePath, string fileName, List<string> tablesInFile)
        {
            bool isExpanded = expandedFiles.ContainsKey(filePath) && expandedFiles[filePath];
            
            EditorGUILayout.BeginHorizontal();
            
            // Expand/collapse button
            string expandIcon = isExpanded ? "▼" : "▶";
            if (GUILayout.Button(expandIcon, EditorStyles.label, GUILayout.Width(15), GUILayout.Height(20)))
            {
                expandedFiles[filePath] = !isExpanded;
            }
            
            // File name
            if (GUILayout.Button($"📁 {fileName}", EditorStyles.label, GUILayout.Height(20), GUILayout.ExpandWidth(true)))
            {
                // Toggle expand on click
                expandedFiles[filePath] = !isExpanded;
            }
            
            // Context menu for file
            if (Event.current.type == EventType.ContextClick)
            {
                Rect buttonRect = GUILayoutUtility.GetLastRect();
                if (buttonRect.Contains(Event.current.mousePosition))
                {
                    ShowFileContextMenu(filePath, fileName);
                    Event.current.Use();
                }
            }
            
            EditorGUILayout.EndHorizontal();
            
            // Draw tables if expanded
            if (isExpanded)
            {
                EditorGUI.indentLevel++;
                foreach (string tableName in tablesInFile)
                {
                    DrawTableListItem(filePath, tableName);
                }
                EditorGUI.indentLevel--;
            }
        }
        
        private void DrawTableListItem(string filePath, string tableName)
        {
            string tableId = $"{filePath}:{tableName}";
            bool isSelected = selectedTableId == tableId;

            EditorGUILayout.BeginHorizontal();

            // Selection button with double-click to rename
            if (GUILayout.Button($"  {tableName}", isSelected ? EditorStyles.miniButtonMid : EditorStyles.label,
                GUILayout.Height(20), GUILayout.ExpandWidth(true)))
            {
                if (Event.current.clickCount == 2)
                {
                    ShowRenameTableDialog(filePath, tableName);
                }
                else
                {
                    SelectTable(filePath, tableName);
                }
            }

            // Context menu for rename/delete
            if (Event.current.type == EventType.ContextClick)
            {
                Rect buttonRect = GUILayoutUtility.GetLastRect();
                if (buttonRect.Contains(Event.current.mousePosition))
                {
                    ShowTableContextMenu(filePath, tableName);
                    Event.current.Use();
                }
            }

            // Delete button
            if (GUILayout.Button("×", EditorStyles.miniButtonRight, GUILayout.Width(20), GUILayout.Height(20)))
            {
                if (EditorUtility.DisplayDialog("Delete Table",
                    $"Are you sure you want to delete table '{tableName}' from '{System.IO.Path.GetFileName(filePath)}'?", "Yes", "No"))
                {
                    DeleteTable(tableId);
                }
            }

            EditorGUILayout.EndHorizontal();
        }

        private void ShowFileContextMenu(string filePath, string fileName)
        {
            GenericMenu menu = new GenericMenu();
            menu.AddItem(new GUIContent("Add Table"), false, () => ShowAddTableToFileDialog(filePath));
            menu.AddItem(new GUIContent("Define Table Ranges"), false, () => RowRangeTableDialog.Show(filePath));
            menu.AddItem(new GUIContent("Delete File"), false, () =>
            {
                if (EditorUtility.DisplayDialog("Delete File",
                    $"Are you sure you want to delete file '{fileName}' and all its tables?", "Yes", "No"))
                {
                    DeleteFile(filePath);
                }
            });
            menu.ShowAsContext();
        }
        
        private void ShowTableContextMenu(string filePath, string tableName)
        {
            GenericMenu menu = new GenericMenu();
            menu.AddItem(new GUIContent("Rename Table"), false, () => ShowRenameTableDialog(filePath, tableName));
            menu.AddItem(new GUIContent("Export CSV"), false, () =>
            {
                if (selectedTableId == $"{filePath}:{tableName}")
                {
                    ExportCSVFile();
                }
            });
            menu.AddItem(new GUIContent("Delete Table"), false, () =>
            {
                string tableId = $"{filePath}:{tableName}";
                if (EditorUtility.DisplayDialog("Delete Table",
                    $"Are you sure you want to delete table '{tableName}' from '{System.IO.Path.GetFileName(filePath)}'?", "Yes", "No"))
                {
                    DeleteTable(tableId);
                }
            });
            menu.ShowAsContext();
        }

        private void ShowRenameTableDialog(string filePath, string oldTableName)
        {
            EditorInputDialog.Show("Rename Table", "Enter new table name:",
                (newTableName) =>
                {
                    if (!string.IsNullOrEmpty(newTableName) && newTableName != oldTableName)
                    {
                        RenameTable(filePath, oldTableName, newTableName);
                    }
                },
                null,
                oldTableName);
        }
        
        private void ShowAddTableToFileDialog(string filePath)
        {
            CreateTableDialog.Show((tableName, headers, types) =>
            {
                if (!string.IsNullOrEmpty(tableName))
                {
                    // Check if table name already exists in file
                    if (fileTables.ContainsKey(filePath) && fileTables[filePath].Contains(tableName))
                    {
                        EditorUtility.DisplayDialog("Error", $"Table '{tableName}' already exists in this file!", "OK");
                        return;
                    }
                    
                    CSVTable newTable = CSVTableManager.AddTableToFile(filePath, tableName, headers, types);
                    if (newTable != null)
                    {
                        RefreshTableList();
                        SelectTable(filePath, tableName);
                    }
                }
            });
        }

        private void RenameTable(string filePath, string oldTableName, string newTableName)
        {
            // Check if new name already exists in file
            if (fileTables.ContainsKey(filePath) && fileTables[filePath].Contains(newTableName))
            {
                EditorUtility.DisplayDialog("Error", $"Table '{newTableName}' already exists in this file!", "OK");
                return;
            }

            // Load the table
            CSVTable table = CSVTableManager.LoadTable(filePath, oldTableName);
            if (table == null)
            {
                EditorUtility.DisplayDialog("Error", $"Could not load table '{oldTableName}'", "OK");
                return;
            }

            // For multi-table files, we need to update the table name in the file
            // Read file, find table section, replace table name line
            string[] lines = System.IO.File.ReadAllLines(filePath, System.Text.Encoding.UTF8);
            var allTables = CSVFileManager.GetAllTablesInFile(filePath);
            TableInfo tableInfo = allTables.FirstOrDefault(t => t.TableName == oldTableName);
            
            if (tableInfo != null)
            {
                // Replace table name line
                lines[tableInfo.StartLineIndex] = newTableName;
                System.IO.File.WriteAllLines(filePath, lines, System.Text.Encoding.UTF8);
                UnityEditor.AssetDatabase.Refresh();
                CSVFileManager.ClearCache(filePath);
                
                // Update table object
                table.TableName = newTableName;
                
                // Update selection if this was the selected table
                if (selectedTableId == $"{filePath}:{oldTableName}")
                {
                    selectedTableId = $"{filePath}:{newTableName}";
                    selectedTableName = newTableName;
                    selectedTable = table;
                    tableUI.CurrentTable = table;
                }

                RefreshTableList();
            }
            else
            {
                EditorUtility.DisplayDialog("Error", "Failed to find table in file!", "OK");
            }
        }
        
        private void DeleteFile(string filePath)
        {
            if (System.IO.File.Exists(filePath))
            {
                System.IO.File.Delete(filePath);
                UnityEditor.AssetDatabase.Refresh();
                CSVFileManager.ClearCache(filePath);
                
                if (selectedFilePath == filePath)
                {
                    selectedTableId = "";
                    selectedFilePath = "";
                    selectedTableName = "";
                    selectedTable = null;
                    tableUI.CurrentTable = null;
                }
                
                RefreshTableList();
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
                string fileName = !string.IsNullOrEmpty(selectedFilePath) 
                    ? System.IO.Path.GetFileName(selectedFilePath) 
                    : "Unknown";
                string tableNameDisplay = $"{fileName} > {selectedTable.TableName}";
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
            // Get all files
            List<string> fileNames = CSVTableManager.GetAllFileNames();
            fileTables.Clear();

            foreach (string fileName in fileNames)
            {
                string filePath = System.IO.Path.Combine("Assets/CSVData", $"{fileName}.csv");
                var tables = CSVFileManager.GetAllTablesInFile(filePath);
                List<string> tableNamesInFile = new List<string>();
                foreach (var tableInfo in tables)
                {
                    tableNamesInFile.Add(tableInfo.TableName);
                }
                fileTables[filePath] = tableNamesInFile;
                
                // Initialize expanded state if not set
                if (!expandedFiles.ContainsKey(filePath))
                {
                    expandedFiles[filePath] = true; // Default to expanded
                }
            }

            // Legacy support: also populate tableNames for backward compatibility
            tableNames = CSVTableManager.GetAllTableNames();
            needsRefresh = false;

            // If selected table no longer exists, clear selection
            if (!string.IsNullOrEmpty(selectedTableId))
            {
                bool tableExists = false;
                if (fileTables.ContainsKey(selectedFilePath))
                {
                    tableExists = fileTables[selectedFilePath].Contains(selectedTableName);
                }
                
                if (!tableExists)
                {
                    selectedTableId = "";
                    selectedFilePath = "";
                    selectedTableName = "";
                    selectedTable = null;
                    tableUI.CurrentTable = null;
                }
            }
        }

        private void SelectTable(string filePath, string tableName)
        {
            string tableId = $"{filePath}:{tableName}";
            if (selectedTableId == tableId && selectedTable != null)
                return;

            selectedTableId = tableId;
            selectedFilePath = filePath;
            selectedTableName = tableName;
            selectedTable = CSVTableManager.LoadTable(filePath, tableName);
            tableUI.CurrentTable = selectedTable;
        }

        private void ShowCreateTableDialog()
        {
            CreateTableDialog.Show((tableName, headers, types) =>
            {
                if (!string.IsNullOrEmpty(tableName))
                {
                    // Create new file with this table
                    string filePath = System.IO.Path.Combine("Assets/CSVData", $"{tableName}.csv");
                    CSVTable newTable = CSVTableManager.AddTableToFile(filePath, tableName, headers, types);
                    if (newTable != null)
                    {
                        RefreshTableList();
                        SelectTable(filePath, tableName);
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
                    SelectTable(selectedFilePath,importedTable.TableName);
                }
            }
        }

        private void DeleteTable(string tableId)
        {
            CSVTableManager.DeleteTable(tableId);

            if (selectedTableId == tableId)
            {
                selectedTableId = "";
                selectedFilePath = "";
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
