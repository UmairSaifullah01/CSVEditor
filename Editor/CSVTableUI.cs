using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using THEBADDEST;

namespace THEBADDEST
{
    /// <summary>
    /// Renders the table grid view and handles cell editing, selection, and navigation
    /// </summary>
    public class CSVTableUI
    {
        private CSVTable currentTable;
        private Vector2 scrollPosition;
        private Vector2 headerScrollPosition;
        private bool isEditMode = false;
        private int selectedRow = -1;
        private int selectedColumn = -1;
        private string editingCellValue = "";
        private bool isEditingCell = false;
        private int editingRow = -1;
        private int editingColumn = -1;
        private Dictionary<int, float> columnWidths = new Dictionary<int, float>();
        private const float DEFAULT_COLUMN_WIDTH = 120f;
        private const float MIN_COLUMN_WIDTH = 80f;
        private const float ROW_HEIGHT = 20f;
        private const float HEADER_HEIGHT = 25f;
        private const float ROW_NUMBER_WIDTH = 50f;
        private string searchFilter = "";
        private List<int> filteredRowIndices = new List<int>();
        private string copiedCellValue = "";

        // Undo/Redo system
        private class CellEditAction
        {
            public int row;
            public int column;
            public string oldValue;
            public string newValue;
        }
        private List<CellEditAction> undoStack = new List<CellEditAction>();
        private int undoStackIndex = -1;

        public bool IsEditMode
        {
            get => isEditMode;
            set => isEditMode = value;
        }

        public CSVTable CurrentTable
        {
            get => currentTable;
            set
            {
                currentTable = value;
                selectedRow = -1;
                selectedColumn = -1;
                isEditingCell = false;
                columnWidths.Clear();
                searchFilter = "";
                filteredRowIndices.Clear();
                undoStack.Clear();
                undoStackIndex = -1;
            }
        }

        public void DrawTableUI()
        {
            if (currentTable == null)
            {
                EditorGUILayout.HelpBox("No table selected. Create a new table or select one from the list.", MessageType.Info);
                return;
            }

            // Handle copy/paste and undo/redo
            HandleCopyPaste();
            HandleUndoRedo();

            // Toolbar with Edit, Save, Refresh buttons
            DrawToolbar();

            // Search box and stats
            EditorGUILayout.BeginHorizontal();
            DrawSearchBox();
            GUILayout.FlexibleSpace();
            EditorGUILayout.LabelField($"Rows: {filteredRowIndices.Count} / {currentTable.RowCount} | Columns: {currentTable.ColumnCount}",
                EditorStyles.miniLabel, GUILayout.Width(200));
            EditorGUILayout.EndHorizontal();

            // Calculate filtered rows
            UpdateFilteredRows();

            // Table grid
            DrawTableGrid();
        }

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            GUI.enabled = !isEditMode;
            if (GUILayout.Button("Edit", EditorStyles.toolbarButton, GUILayout.Width(60)))
            {
                isEditMode = true;
            }

            GUI.enabled = isEditMode;
            if (GUILayout.Button("Save", EditorStyles.toolbarButton, GUILayout.Width(60)))
            {
                SaveTable();
            }

            if (GUILayout.Button("Refresh", EditorStyles.toolbarButton, GUILayout.Width(60)))
            {
                RefreshTable();
            }

            GUI.enabled = true;

            GUILayout.FlexibleSpace();

            // Additional buttons
            if (GUILayout.Button("Add Record", EditorStyles.toolbarButton, GUILayout.Width(80)))
            {
                AddRecord();
            }

            if (GUILayout.Button("Extend Fields", EditorStyles.toolbarButton, GUILayout.Width(90)))
            {
                ShowAddColumnDialog();
            }

            EditorGUILayout.EndHorizontal();
        }

        private void DrawSearchBox()
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Search:", GUILayout.Width(50));
            string newFilter = EditorGUILayout.TextField(searchFilter);
            if (newFilter != searchFilter)
            {
                searchFilter = newFilter;
                UpdateFilteredRows();
            }
            EditorGUILayout.EndHorizontal();
        }

        private void UpdateFilteredRows()
        {
            filteredRowIndices.Clear();

            if (string.IsNullOrEmpty(searchFilter))
            {
                for (int i = 0; i < currentTable.RowCount; i++)
                {
                    filteredRowIndices.Add(i);
                }
            }
            else
            {
                string lowerFilter = searchFilter.ToLower();
                for (int i = 0; i < currentTable.RowCount; i++)
                {
                    var row = currentTable.Rows[i];
                    foreach (var cell in row)
                    {
                        if (cell.ToString().ToLower().Contains(lowerFilter))
                        {
                            filteredRowIndices.Add(i);
                            break;
                        }
                    }
                }
            }
        }

        private void DrawTableGrid()
        {
            if (currentTable.ColumnCount == 0)
            {
                EditorGUILayout.HelpBox("Table has no columns. Use 'Extend Fields' to add columns.", MessageType.Info);
                return;
            }

            // Calculate total width (including row numbers)
            float totalWidth = ROW_NUMBER_WIDTH;
            for (int i = 0; i < currentTable.ColumnCount; i++)
            {
                if (!columnWidths.ContainsKey(i))
                    columnWidths[i] = DEFAULT_COLUMN_WIDTH;
                totalWidth += columnWidths[i];
            }

            // Draw header
            Rect headerRect = EditorGUILayout.GetControlRect(false, HEADER_HEIGHT);
            DrawHeader(headerRect, totalWidth);

            // Draw rows
            Rect scrollRect = EditorGUILayout.GetControlRect(false, 400f);
            float scrollViewHeight = Mathf.Max(filteredRowIndices.Count * ROW_HEIGHT, scrollRect.height);
            scrollPosition = GUI.BeginScrollView(scrollRect, scrollPosition,
                new Rect(0, 0, totalWidth, scrollViewHeight));

            for (int i = 0; i < filteredRowIndices.Count; i++)
            {
                int rowIndex = filteredRowIndices[i];
                DrawRow(rowIndex, i, totalWidth);
            }

            GUI.EndScrollView();
        }

        private void DrawHeader(Rect rect, float totalWidth)
        {
            headerScrollPosition = GUI.BeginScrollView(
                new Rect(rect.x, rect.y, rect.width, rect.height),
                headerScrollPosition,
                new Rect(0, 0, totalWidth, HEADER_HEIGHT));

            // Draw row number header
            Rect rowNumHeaderRect = new Rect(0, 0, ROW_NUMBER_WIDTH, HEADER_HEIGHT);
            EditorGUI.DrawRect(rowNumHeaderRect, new Color(0.25f, 0.25f, 0.25f, 1f));
            EditorGUI.LabelField(rowNumHeaderRect, "#", EditorStyles.centeredGreyMiniLabel);

            float xPos = ROW_NUMBER_WIDTH;
            for (int i = 0; i < currentTable.ColumnCount; i++)
            {
                float width = columnWidths.ContainsKey(i) ? columnWidths[i] : DEFAULT_COLUMN_WIDTH;
                Rect columnRect = new Rect(xPos, 0, width, HEADER_HEIGHT);

                // Draw header background
                EditorGUI.DrawRect(columnRect, new Color(0.3f, 0.3f, 0.3f, 1f));

                // Draw header text with context menu
                if (GUI.Button(columnRect, currentTable.Headers[i], EditorStyles.label))
                {
                    // Double-click to rename
                    if (Event.current.clickCount == 2 && isEditMode)
                    {
                        ShowRenameColumnDialog(i);
                    }
                }

                // Right-click context menu
                if (Event.current.type == EventType.ContextClick && columnRect.Contains(Event.current.mousePosition))
                {
                    ShowColumnContextMenu(i);
                    Event.current.Use();
                }

                // Column resizing (prepared for future implementation)
                Rect resizeRect = new Rect(xPos + width - 5, 0, 10, HEADER_HEIGHT);
                EditorGUIUtility.AddCursorRect(resizeRect, MouseCursor.ResizeHorizontal);
                // Column resizing can be implemented here in the future

                xPos += width;
            }

            GUI.EndScrollView();
        }

        private void DrawRow(int rowIndex, int displayIndex, float totalWidth)
        {
            Rect rowRect = new Rect(0, displayIndex * ROW_HEIGHT, totalWidth, ROW_HEIGHT);

            // Highlight selected row
            if (selectedRow == rowIndex)
            {
                EditorGUI.DrawRect(rowRect, new Color(0.2f, 0.4f, 0.8f, 0.3f));
            }

            // Draw row number
            Rect rowNumRect = new Rect(0, displayIndex * ROW_HEIGHT, ROW_NUMBER_WIDTH, ROW_HEIGHT);
            EditorGUI.DrawRect(rowNumRect, new Color(0.3f, 0.3f, 0.3f, 0.5f));
            EditorGUI.LabelField(rowNumRect, (rowIndex + 1).ToString(), EditorStyles.centeredGreyMiniLabel);

            float xPos = ROW_NUMBER_WIDTH;
            var row = currentTable.Rows[rowIndex];

            for (int colIndex = 0; colIndex < currentTable.ColumnCount; colIndex++)
            {
                float width = columnWidths.ContainsKey(colIndex) ? columnWidths[colIndex] : DEFAULT_COLUMN_WIDTH;
                Rect cellRect = new Rect(xPos, displayIndex * ROW_HEIGHT, width, ROW_HEIGHT);

                // Highlight selected cell
                if (selectedRow == rowIndex && selectedColumn == colIndex)
                {
                    EditorGUI.DrawRect(cellRect, new Color(0.3f, 0.5f, 0.9f, 0.5f));
                }

                // Draw cell
                if (isEditingCell && editingRow == rowIndex && editingColumn == colIndex)
                {
                    DrawEditingCell(cellRect, rowIndex, colIndex);
                }
                else
                {
                    DrawCell(cellRect, rowIndex, colIndex, row[colIndex]);
                }

                xPos += width;
            }

            // Right-click context menu for row
            if (Event.current.type == EventType.ContextClick && rowRect.Contains(Event.current.mousePosition))
            {
                ShowRowContextMenu(rowIndex);
                Event.current.Use();
            }
        }

        private void DrawCell(Rect rect, int rowIndex, int colIndex, CSVTableCell cell)
        {
            string displayText = cell.ToString();

            if (GUI.Button(rect, displayText, EditorStyles.label))
            {
                if (isEditMode && Event.current.clickCount == 1)
                {
                    StartEditingCell(rowIndex, colIndex);
                }
                else
                {
                    selectedRow = rowIndex;
                    selectedColumn = colIndex;
                }
            }
        }

        /// <summary>
        /// Handle copy/paste for selected cell
        /// </summary>
        public void HandleCopyPaste()
        {
            if (selectedRow >= 0 && selectedColumn >= 0 && currentTable != null && !isEditingCell)
            {
                var cell = currentTable.GetCell(selectedRow, selectedColumn);
                if (cell != null)
                {
                    if (Event.current.type == EventType.KeyDown)
                    {
                        if (Event.current.control && Event.current.keyCode == KeyCode.C)
                        {
                            copiedCellValue = cell.ToString();
                            EditorGUIUtility.systemCopyBuffer = cell.ToString();
                            Event.current.Use();
                        }
                        else if (Event.current.control && Event.current.keyCode == KeyCode.V && isEditMode)
                        {
                            string pasteValue = EditorGUIUtility.systemCopyBuffer;
                            if (string.IsNullOrEmpty(pasteValue))
                                pasteValue = copiedCellValue;

                            if (!string.IsNullOrEmpty(pasteValue))
                            {
                                string oldValue = cell.ToString();
                                if (cell.SetValue(pasteValue, out string error))
                                {
                                    // Add to undo stack
                                    if (oldValue != pasteValue)
                                    {
                                        if (undoStackIndex < undoStack.Count - 1)
                                        {
                                            undoStack.RemoveRange(undoStackIndex + 1, undoStack.Count - undoStackIndex - 1);
                                        }

                                        undoStack.Add(new CellEditAction
                                        {
                                            row = selectedRow,
                                            column = selectedColumn,
                                            oldValue = oldValue,
                                            newValue = pasteValue
                                        });
                                        undoStackIndex = undoStack.Count - 1;

                                        if (undoStack.Count > 50)
                                        {
                                            undoStack.RemoveAt(0);
                                            undoStackIndex--;
                                        }
                                    }
                                }
                                else
                                {
                                    EditorUtility.DisplayDialog("Paste Error", error, "OK");
                                }
                            }
                            Event.current.Use();
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Handle undo/redo operations
        /// </summary>
        private void HandleUndoRedo()
        {
            if (Event.current.type == EventType.KeyDown && isEditMode && !isEditingCell)
            {
                if (Event.current.control && Event.current.keyCode == KeyCode.Z && !Event.current.shift)
                {
                    // Undo
                    if (undoStackIndex >= 0 && currentTable != null)
                    {
                        var action = undoStack[undoStackIndex];
                        var cell = currentTable.GetCell(action.row, action.column);
                        if (cell != null)
                        {
                            cell.SetValue(action.oldValue, out string _);
                            undoStackIndex--;
                        }
                    }
                    Event.current.Use();
                }
                else if ((Event.current.control && Event.current.keyCode == KeyCode.Z && Event.current.shift) ||
                         (Event.current.control && Event.current.keyCode == KeyCode.Y))
                {
                    // Redo
                    if (undoStackIndex < undoStack.Count - 1 && currentTable != null)
                    {
                        undoStackIndex++;
                        var action = undoStack[undoStackIndex];
                        var cell = currentTable.GetCell(action.row, action.column);
                        if (cell != null)
                        {
                            cell.SetValue(action.newValue, out string _);
                        }
                    }
                    Event.current.Use();
                }
            }
        }

        private void DrawEditingCell(Rect rect, int rowIndex, int colIndex)
        {
            GUI.SetNextControlName("CellEditor");
            editingCellValue = EditorGUI.TextField(rect, editingCellValue);

            if (GUI.GetNameOfFocusedControl() != "CellEditor")
            {
                GUI.FocusControl("CellEditor");
            }

            // Handle Enter/Escape and Copy/Paste
            if (Event.current.type == EventType.KeyDown)
            {
                if (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter)
                {
                    FinishEditingCell(rowIndex, colIndex, true);
                    Event.current.Use();
                }
                else if (Event.current.keyCode == KeyCode.Escape)
                {
                    FinishEditingCell(rowIndex, colIndex, false);
                    Event.current.Use();
                }
                else if (Event.current.control && Event.current.keyCode == KeyCode.C)
                {
                    copiedCellValue = editingCellValue;
                    EditorGUIUtility.systemCopyBuffer = editingCellValue;
                    Event.current.Use();
                }
                else if (Event.current.control && Event.current.keyCode == KeyCode.V)
                {
                    string pasteValue = EditorGUIUtility.systemCopyBuffer;
                    if (!string.IsNullOrEmpty(pasteValue))
                    {
                        editingCellValue = pasteValue;
                    }
                    else if (!string.IsNullOrEmpty(copiedCellValue))
                    {
                        editingCellValue = copiedCellValue;
                    }
                    Event.current.Use();
                }
            }
        }

        private void StartEditingCell(int rowIndex, int colIndex)
        {
            var cell = currentTable.GetCell(rowIndex, colIndex);
            if (cell != null)
            {
                editingCellValue = cell.ToString();
                editingRow = rowIndex;
                editingColumn = colIndex;
                isEditingCell = true;
            }
        }

        private void FinishEditingCell(int rowIndex, int colIndex, bool save)
        {
            if (save && isEditingCell)
            {
                var cell = currentTable.GetCell(rowIndex, colIndex);
                if (cell != null)
                {
                    string oldValue = cell.ToString();
                    if (cell.SetValue(editingCellValue, out string error))
                    {
                        // Add to undo stack
                        if (oldValue != editingCellValue)
                        {
                            // Remove any actions after current index (when redo was used)
                            if (undoStackIndex < undoStack.Count - 1)
                            {
                                undoStack.RemoveRange(undoStackIndex + 1, undoStack.Count - undoStackIndex - 1);
                            }

                            undoStack.Add(new CellEditAction
                            {
                                row = rowIndex,
                                column = colIndex,
                                oldValue = oldValue,
                                newValue = editingCellValue
                            });
                            undoStackIndex = undoStack.Count - 1;

                            // Limit undo stack size
                            if (undoStack.Count > 50)
                            {
                                undoStack.RemoveAt(0);
                                undoStackIndex--;
                            }
                        }
                    }
                    else
                    {
                        EditorUtility.DisplayDialog("Validation Error", error, "OK");
                    }
                }
            }

            isEditingCell = false;
            editingRow = -1;
            editingColumn = -1;
            editingCellValue = "";
            GUI.FocusControl(null);
        }

        private void ShowColumnContextMenu(int columnIndex)
        {
            GenericMenu menu = new GenericMenu();

            if (isEditMode)
            {
                menu.AddItem(new GUIContent("Rename Column"), false, () => ShowRenameColumnDialog(columnIndex));
                menu.AddItem(new GUIContent("Delete Column"), false, () => DeleteColumn(columnIndex));
            }
            else
            {
                menu.AddDisabledItem(new GUIContent("Rename Column"));
                menu.AddDisabledItem(new GUIContent("Delete Column"));
            }

            menu.ShowAsContext();
        }

        private void ShowRowContextMenu(int rowIndex)
        {
            GenericMenu menu = new GenericMenu();

            if (isEditMode)
            {
                menu.AddItem(new GUIContent("Delete Record"), false, () => DeleteRecord(rowIndex));
            }
            else
            {
                menu.AddDisabledItem(new GUIContent("Delete Record"));
            }

            menu.ShowAsContext();
        }

        private void ShowRenameColumnDialog(int columnIndex)
        {
            EditorInputDialog.Show("Rename Column", "Enter new column name:",
                (newName) =>
                {
                    if (!string.IsNullOrEmpty(newName))
                    {
                        currentTable.RenameColumn(columnIndex, newName);
                    }
                },
                null,
                currentTable.Headers[columnIndex]);
        }

        private void ShowAddColumnDialog()
        {
            AddColumnDialog.Show((columnName, type) =>
            {
                if (!string.IsNullOrEmpty(columnName))
                {
                    currentTable.AddColumn(columnName, type);
                }
            });
        }

        private void AddRecord()
        {
            if (currentTable != null && isEditMode)
            {
                currentTable.AddRow();
            }
        }

        private void DeleteRecord(int rowIndex)
        {
            if (currentTable != null && isEditMode)
            {
                if (EditorUtility.DisplayDialog("Delete Record", "Are you sure you want to delete this record?", "Yes", "No"))
                {
                    // rowIndex is already the actual index from filteredRowIndices
                    currentTable.RemoveRow(rowIndex);
                    UpdateFilteredRows();
                }
            }
        }

        private void DeleteColumn(int columnIndex)
        {
            if (currentTable != null && isEditMode)
            {
                if (EditorUtility.DisplayDialog("Delete Column", "Are you sure you want to delete this column?", "Yes", "No"))
                {
                    currentTable.RemoveColumn(columnIndex);
                    columnWidths.Remove(columnIndex);
                }
            }
        }

        private void SaveTable()
        {
            if (currentTable != null)
            {
                CSVTableManager.SaveTable(currentTable);
                isEditMode = false;
                EditorUtility.DisplayDialog("Success", "Table saved successfully!", "OK");
            }
        }

        private void RefreshTable()
        {
            if (currentTable != null)
            {
                if (EditorUtility.DisplayDialog("Refresh Table",
                    "This will discard all unsaved changes. Continue?", "Yes", "No"))
                {
                    string tableName = currentTable.TableName;
                    CSVTableManager.UnloadTable(tableName);
                    currentTable = CSVTableManager.LoadTable(tableName);
                    isEditMode = false;
                }
            }
        }
    }

}
