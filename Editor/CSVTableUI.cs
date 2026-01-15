using System;
using System.Collections.Generic;
using System.Linq;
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

        // Multi-select system
        private CSVSelectionManager selectionManager = new CSVSelectionManager();
        
        // Column operations
        private Dictionary<int, bool> columnSortAscending = new Dictionary<int, bool>(); // null = not sorted
        private int? draggingColumnIndex = null;
        private int? dropColumnIndex = null;
        private bool showColumnStatistics = false;
        
        // Frozen headers
        private bool freezeHeaders = false;
        private int frozenRows = 0;
        private int frozenColumns = 0;
        
        // Hover highlighting
        private (int row, int col)? hoveredCell = null;
        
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
                selectionManager.ClearSelection();
                columnSortAscending.Clear();
                draggingColumnIndex = null;
                dropColumnIndex = null;
                hoveredCell = null;
            }
        }

        public void DrawTableUI()
        {
            if (currentTable == null)
            {
                EditorGUILayout.HelpBox("No table selected. Create a new table or select one from the list.", MessageType.Info);
                return;
            }

            // Handle keyboard navigation
            HandleKeyboardNavigation();
            
            // Handle copy/paste and undo/redo
            HandleCopyPaste();
            HandleUndoRedo();

            // Toolbar with Edit, Save, Refresh buttons
            DrawToolbar();

            // Search box and stats
            EditorGUILayout.BeginHorizontal();
            DrawSearchBox();
            GUILayout.FlexibleSpace();
            
            // Status bar
            string statusText = $"Rows: {filteredRowIndices.Count} / {currentTable.RowCount} | Columns: {currentTable.ColumnCount}";
            if (selectedRow >= 0 && selectedColumn >= 0)
            {
                statusText += $" | Cell: ({selectedRow + 1}, {selectedColumn + 1})";
            }
            if (hoveredCell.HasValue)
            {
                statusText += $" | Hover: ({hoveredCell.Value.row + 1}, {hoveredCell.Value.col + 1})";
            }
            if (currentTable.IsDirty)
            {
                statusText += " | *Unsaved";
            }
            
            EditorGUILayout.LabelField(statusText, EditorStyles.miniLabel, GUILayout.Width(300));
            EditorGUILayout.EndHorizontal();

            // Calculate filtered rows
            UpdateFilteredRows();

            // Column statistics panel
            if (showColumnStatistics)
            {
                DrawColumnStatisticsPanel();
            }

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
                CSVAutoSaveManager.MarkTableSaved(currentTable?.TableName);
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

            GUILayout.Space(10);

            // Find & Replace
            if (GUILayout.Button("Find & Replace", EditorStyles.toolbarButton, GUILayout.Width(100)))
            {
                ShowFindReplaceDialog();
            }

            // Auto-Resize Columns
            if (GUILayout.Button("Auto-Resize All", EditorStyles.toolbarButton, GUILayout.Width(100)))
            {
                AutoResizeAllColumns();
            }

            // Column Statistics
            showColumnStatistics = GUILayout.Toggle(showColumnStatistics, "Statistics", EditorStyles.toolbarButton, GUILayout.Width(80));

            // Freeze Headers
            freezeHeaders = GUILayout.Toggle(freezeHeaders, "Freeze Headers", EditorStyles.toolbarButton, GUILayout.Width(100));
            if (freezeHeaders)
            {
                frozenRows = 1; // Freeze header row
                frozenColumns = 0; // Can be extended to freeze columns
            }
            else
            {
                frozenRows = 0;
                frozenColumns = 0;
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

            // Draw header (frozen if enabled)
            Rect headerRect = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none,
                GUILayout.Height(HEADER_HEIGHT), GUILayout.ExpandWidth(true));
            
            if (freezeHeaders)
            {
                // Draw frozen header separately
                DrawFrozenHeader(headerRect, totalWidth);
                
                // Adjust scroll view to account for frozen header
                Rect scrollRect = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none,
                    GUILayout.ExpandHeight(true), GUILayout.ExpandWidth(true));
                float scrollViewHeight = Mathf.Max((filteredRowIndices.Count - frozenRows) * ROW_HEIGHT, scrollRect.height);
                // Use a viewport that matches scrollRect width to prevent horizontal scrollbar
                Rect viewRect = new Rect(0, 0, Mathf.Max(totalWidth, scrollRect.width), scrollViewHeight);
                scrollPosition = GUI.BeginScrollView(scrollRect, scrollPosition, viewRect, false, true);

                // Draw rows (skip frozen rows in scroll view)
                for (int i = frozenRows; i < filteredRowIndices.Count; i++)
                {
                    int rowIndex = filteredRowIndices[i];
                    DrawRow(rowIndex, i - frozenRows, totalWidth);
                }

                GUI.EndScrollView();
            }
            else
            {
                DrawHeader(headerRect, totalWidth);

                // Draw rows
                Rect scrollRect = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none,
                    GUILayout.ExpandHeight(true), GUILayout.ExpandWidth(true));
                float scrollViewHeight = Mathf.Max(filteredRowIndices.Count * ROW_HEIGHT, scrollRect.height);
                // Use a viewport that matches scrollRect width to prevent horizontal scrollbar
                // But allow horizontal scrolling via scrollPosition.x
                Rect viewRect = new Rect(0, 0, Mathf.Max(totalWidth, scrollRect.width), scrollViewHeight);
                scrollPosition = GUI.BeginScrollView(scrollRect, scrollPosition, viewRect, false, true);

                for (int i = 0; i < filteredRowIndices.Count; i++)
                {
                    int rowIndex = filteredRowIndices[i];
                    DrawRow(rowIndex, i, totalWidth);
                }

                GUI.EndScrollView();
            }
        }
        
        /// <summary>
        /// Draw frozen header (always visible, syncs with table scroll)
        /// </summary>
        private void DrawFrozenHeader(Rect rect, float totalWidth)
        {
            // Clip header drawing to the header rect so it never overlaps the left sidebar
            GUI.BeginGroup(rect);

            // Inside the group, (0,0) is the top-left of the header area
            float horizontalOffset = -scrollPosition.x;
            
            // Draw row number header (always visible, not affected by horizontal scroll)
            Rect rowNumHeaderRect = new Rect(0, 0, ROW_NUMBER_WIDTH, HEADER_HEIGHT);
            EditorGUI.DrawRect(rowNumHeaderRect, new Color(0.25f, 0.25f, 0.25f, 1f));
            EditorGUI.LabelField(rowNumHeaderRect, "#", EditorStyles.centeredGreyMiniLabel);

            float xPos = ROW_NUMBER_WIDTH + horizontalOffset;
            for (int i = 0; i < currentTable.ColumnCount; i++)
            {
                float width = columnWidths.ContainsKey(i) ? columnWidths[i] : DEFAULT_COLUMN_WIDTH;
                Rect columnRect = new Rect(xPos, 0, width, HEADER_HEIGHT);

                // Draw header background
                EditorGUI.DrawRect(columnRect, new Color(0.3f, 0.3f, 0.3f, 1f));

                // Draw header text with sort indicator
                string headerText = currentTable.Headers[i];
                if (columnSortAscending.ContainsKey(i))
                {
                    headerText += columnSortAscending[i] ? " ↑" : " ↓";
                }
                
                if (GUI.Button(columnRect, headerText, EditorStyles.label))
                {
                    if (Event.current.clickCount == 2 && isEditMode)
                    {
                        ShowRenameColumnDialog(i);
                    }
                }
                
                // Handle column drag
                if (Event.current.type == EventType.MouseDown && columnRect.Contains(Event.current.mousePosition) && isEditMode)
                {
                    draggingColumnIndex = i;
                    Event.current.Use();
                }
                
                // Show drop indicator
                if (draggingColumnIndex.HasValue && draggingColumnIndex.Value != i && 
                    columnRect.Contains(Event.current.mousePosition))
                {
                    EditorGUI.DrawRect(new Rect(xPos - 2, 0, 4, HEADER_HEIGHT), Color.yellow);
                }
                
                // Handle column drop
                if (Event.current.type == EventType.MouseUp && draggingColumnIndex.HasValue && isEditMode)
                {
                    if (columnRect.Contains(Event.current.mousePosition))
                    {
                        int fromIndex = draggingColumnIndex.Value;
                        int toIndex = i;
                        if (fromIndex != toIndex)
                        {
                            currentTable.ReorderColumn(fromIndex, toIndex);
                            UpdateColumnWidthsAfterReorder(fromIndex, toIndex);
                        }
                        draggingColumnIndex = null;
                        Event.current.Use();
                    }
                }
                
                // Right-click context menu
                if (Event.current.type == EventType.ContextClick && columnRect.Contains(Event.current.mousePosition))
                {
                    ShowColumnContextMenu(i);
                    Event.current.Use();
                }

                xPos += width;
            }

            GUI.EndGroup();
        }

        private void DrawHeader(Rect rect, float totalWidth)
        {
            // Clip header drawing to the header rect so it never overlaps the left sidebar
            GUI.BeginGroup(rect);

            // Inside the group, (0,0) is the top-left of the header area.
            // Use scrollPosition.x to offset the header content so it scrolls with the table.
            float horizontalOffset = -scrollPosition.x;
            
            // Draw row number header (always visible, not affected by horizontal scroll)
            Rect rowNumHeaderRect = new Rect(0, 0, ROW_NUMBER_WIDTH, HEADER_HEIGHT);
            EditorGUI.DrawRect(rowNumHeaderRect, new Color(0.25f, 0.25f, 0.25f, 1f));
            EditorGUI.LabelField(rowNumHeaderRect, "#", EditorStyles.centeredGreyMiniLabel);

            float xPos = ROW_NUMBER_WIDTH + horizontalOffset;
            for (int i = 0; i < currentTable.ColumnCount; i++)
            {
                float width = columnWidths.ContainsKey(i) ? columnWidths[i] : DEFAULT_COLUMN_WIDTH;
                Rect columnRect = new Rect(xPos, 0, width, HEADER_HEIGHT);

                // Draw header background
                EditorGUI.DrawRect(columnRect, new Color(0.3f, 0.3f, 0.3f, 1f));

                // Draw header text with sort indicator
                string headerText = currentTable.Headers[i];
                if (columnSortAscending.ContainsKey(i))
                {
                    headerText += columnSortAscending[i] ? " ↑" : " ↓";
                }
                
                if (GUI.Button(columnRect, headerText, EditorStyles.label))
                {
                    // Double-click to rename
                    if (Event.current.clickCount == 2 && isEditMode)
                    {
                        ShowRenameColumnDialog(i);
                    }
                }
                
                // Handle column drag
                if (Event.current.type == EventType.MouseDown && columnRect.Contains(Event.current.mousePosition) && isEditMode)
                {
                    draggingColumnIndex = i;
                    Event.current.Use();
                }
                
                // Show drop indicator
                if (draggingColumnIndex.HasValue && draggingColumnIndex.Value != i && 
                    columnRect.Contains(Event.current.mousePosition))
                {
                    EditorGUI.DrawRect(new Rect(xPos - 2, 0, 4, HEADER_HEIGHT), Color.yellow);
                }

                // Handle column drop
                if (Event.current.type == EventType.MouseUp && draggingColumnIndex.HasValue && isEditMode)
                {
                    if (columnRect.Contains(Event.current.mousePosition))
                    {
                        int fromIndex = draggingColumnIndex.Value;
                        int toIndex = i;
                        if (fromIndex != toIndex)
                        {
                            currentTable.ReorderColumn(fromIndex, toIndex);
                            // Update column widths dictionary
                            UpdateColumnWidthsAfterReorder(fromIndex, toIndex);
                        }
                        draggingColumnIndex = null;
                        Event.current.Use();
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

            GUI.EndGroup();
        }

        private void DrawRow(int rowIndex, int displayIndex, float totalWidth)
        {
            Rect rowRect = new Rect(0, displayIndex * ROW_HEIGHT, totalWidth, ROW_HEIGHT);

            // Highlight selected row
            if (selectedRow == rowIndex)
            {
                EditorGUI.DrawRect(rowRect, new Color(0.2f, 0.4f, 0.8f, 0.3f));
            }
            
            // Track mouse position for hover
            if (rowRect.Contains(Event.current.mousePosition))
            {
                // Will be set in DrawCell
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

                // Track hover
                if (cellRect.Contains(Event.current.mousePosition))
                {
                    hoveredCell = (rowIndex, colIndex);
                }

                // Highlight multi-selected cells
                if (selectionManager.IsCellSelected(rowIndex, colIndex))
                {
                    EditorGUI.DrawRect(cellRect, new Color(0.2f, 0.6f, 0.9f, 0.4f));
                }

                // Highlight selected cell
                if (selectedRow == rowIndex && selectedColumn == colIndex)
                {
                    EditorGUI.DrawRect(cellRect, new Color(0.3f, 0.5f, 0.9f, 0.5f));
                }
                
                // Highlight hovered cell
                if (hoveredCell.HasValue && hoveredCell.Value.row == rowIndex && hoveredCell.Value.col == colIndex)
                {
                    EditorGUI.DrawRect(cellRect, new Color(1f, 1f, 1f, 0.1f));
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
                
                // Right-click context menu for cell
                if (Event.current.type == EventType.ContextClick && cellRect.Contains(Event.current.mousePosition))
                {
                    ShowCellContextMenu(rowIndex, colIndex);
                    Event.current.Use();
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
                bool ctrl = Event.current.control;
                bool shift = Event.current.shift;
                
                if (isEditMode && Event.current.clickCount == 1 && !ctrl && !shift)
                {
                    StartEditingCell(rowIndex, colIndex);
                }
                else
                {
                    if (shift && selectionManager.PrimarySelection.HasValue)
                    {
                        // Range selection
                        var anchor = selectionManager.PrimarySelection.Value;
                        selectionManager.SelectRange(anchor.row, anchor.col, rowIndex, colIndex);
                        selectedRow = rowIndex;
                        selectedColumn = colIndex;
                    }
                    else if (ctrl)
                    {
                        // Multi-select toggle
                        selectionManager.SelectCell(rowIndex, colIndex, true);
                        selectedRow = rowIndex;
                        selectedColumn = colIndex;
                    }
                    else
                    {
                        // Single select
                        selectionManager.SelectCell(rowIndex, colIndex, false);
                        selectedRow = rowIndex;
                        selectedColumn = colIndex;
                    }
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
                                        
                                        // Mark table as dirty
                                        currentTable.MarkDirty();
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
                            currentTable.MarkDirty();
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
                            currentTable.MarkDirty();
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
                            
                            // Mark table as dirty
                            currentTable.MarkDirty();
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

            menu.AddItem(new GUIContent("Sort Ascending"), false, () => SortColumn(columnIndex, true));
            menu.AddItem(new GUIContent("Sort Descending"), false, () => SortColumn(columnIndex, false));
            menu.AddSeparator("");

            if (isEditMode)
            {
                menu.AddItem(new GUIContent("Rename Column"), false, () => ShowRenameColumnDialog(columnIndex));
                menu.AddItem(new GUIContent("Delete Column"), false, () => DeleteColumn(columnIndex));
                menu.AddItem(new GUIContent("Duplicate Column"), false, () => DuplicateColumn(columnIndex));
                menu.AddItem(new GUIContent("Auto-Resize Column"), false, () => AutoResizeColumn(columnIndex));
            }
            else
            {
                menu.AddDisabledItem(new GUIContent("Rename Column"));
                menu.AddDisabledItem(new GUIContent("Delete Column"));
                menu.AddDisabledItem(new GUIContent("Duplicate Column"));
                menu.AddDisabledItem(new GUIContent("Auto-Resize Column"));
            }

            menu.ShowAsContext();
        }

        private void ShowRowContextMenu(int rowIndex)
        {
            GenericMenu menu = new GenericMenu();

            if (isEditMode)
            {
                menu.AddItem(new GUIContent("Duplicate Row"), false, () => DuplicateRow(rowIndex));
                menu.AddItem(new GUIContent("Delete Record"), false, () => DeleteRecord(rowIndex));
            }
            else
            {
                menu.AddDisabledItem(new GUIContent("Duplicate Row"));
                menu.AddDisabledItem(new GUIContent("Delete Record"));
            }

            menu.ShowAsContext();
        }
        
        /// <summary>
        /// Show cell context menu with Fill Down and Bulk Edit
        /// </summary>
        private void ShowCellContextMenu(int rowIndex, int colIndex)
        {
            GenericMenu menu = new GenericMenu();
            
            if (isEditMode)
            {
                menu.AddItem(new GUIContent("Fill Down"), false, () => FillDown(rowIndex, colIndex));
                
                if (selectionManager.SelectionCount > 1)
                {
                    menu.AddItem(new GUIContent("Bulk Edit"), false, () => ShowBulkEditDialog());
                }
                else
                {
                    menu.AddDisabledItem(new GUIContent("Bulk Edit (select multiple cells)"));
                }
            }
            else
            {
                menu.AddDisabledItem(new GUIContent("Fill Down"));
                menu.AddDisabledItem(new GUIContent("Bulk Edit"));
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
                currentTable.MarkClean();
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

        /// <summary>
        /// Handle keyboard navigation
        /// </summary>
        private void HandleKeyboardNavigation()
        {
            if (currentTable == null || isEditingCell) return;
            if (Event.current.type != EventType.KeyDown) return;

            bool ctrl = Event.current.control || Event.current.command;
            bool shift = Event.current.shift;

            if (selectedRow < 0) selectedRow = 0;
            if (selectedColumn < 0) selectedColumn = 0;

            int newRow = selectedRow;
            int newCol = selectedColumn;

            switch (Event.current.keyCode)
            {
                case KeyCode.UpArrow:
                    newRow = Math.Max(0, selectedRow - 1);
                    if (!shift) selectionManager.SelectCell(newRow, selectedColumn, false);
                    Event.current.Use();
                    break;

                case KeyCode.DownArrow:
                    newRow = Math.Min(currentTable.RowCount - 1, selectedRow + 1);
                    if (!shift) selectionManager.SelectCell(newRow, selectedColumn, false);
                    Event.current.Use();
                    break;

                case KeyCode.LeftArrow:
                    newCol = Math.Max(0, selectedColumn - 1);
                    if (!shift) selectionManager.SelectCell(selectedRow, newCol, false);
                    Event.current.Use();
                    break;

                case KeyCode.RightArrow:
                    newCol = Math.Min(currentTable.ColumnCount - 1, selectedColumn + 1);
                    if (!shift) selectionManager.SelectCell(selectedRow, newCol, false);
                    Event.current.Use();
                    break;

                case KeyCode.Tab:
                    if (shift)
                    {
                        // Previous cell
                        newCol--;
                        if (newCol < 0)
                        {
                            newCol = currentTable.ColumnCount - 1;
                            newRow = Math.Max(0, selectedRow - 1);
                        }
                    }
                    else
                    {
                        // Next cell
                        newCol++;
                        if (newCol >= currentTable.ColumnCount)
                        {
                            newCol = 0;
                            newRow = Math.Min(currentTable.RowCount - 1, selectedRow + 1);
                        }
                    }
                    selectionManager.SelectCell(newRow, newCol, false);
                    Event.current.Use();
                    break;

                case KeyCode.Home:
                    if (ctrl)
                    {
                        newRow = 0;
                        newCol = 0;
                    }
                    else
                    {
                        newCol = 0;
                    }
                    selectionManager.SelectCell(newRow, newCol, false);
                    Event.current.Use();
                    break;

                case KeyCode.End:
                    if (ctrl)
                    {
                        newRow = currentTable.RowCount - 1;
                        newCol = currentTable.ColumnCount - 1;
                    }
                    else
                    {
                        newCol = currentTable.ColumnCount - 1;
                    }
                    selectionManager.SelectCell(newRow, newCol, false);
                    Event.current.Use();
                    break;

                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                    if (isEditMode)
                    {
                        StartEditingCell(selectedRow, selectedColumn);
                        Event.current.Use();
                    }
                    break;

                case KeyCode.Escape:
                    selectionManager.ClearSelection();
                    selectedRow = -1;
                    selectedColumn = -1;
                    Event.current.Use();
                    break;
            }

            selectedRow = newRow;
            selectedColumn = newCol;
        }

        /// <summary>
        /// Draw column statistics panel
        /// </summary>
        private void DrawColumnStatisticsPanel()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Column Statistics", EditorStyles.boldLabel);
            
            if (selectedColumn >= 0 && selectedColumn < currentTable.ColumnCount)
            {
                var stats = GetColumnStatistics(selectedColumn);
                if (stats.IsNumeric)
                {
                    EditorGUILayout.LabelField($"Count: {stats.Count}");
                    if (stats.Min.HasValue) EditorGUILayout.LabelField($"Min: {stats.Min.Value:F2}");
                    if (stats.Max.HasValue) EditorGUILayout.LabelField($"Max: {stats.Max.Value:F2}");
                    if (stats.Sum.HasValue) EditorGUILayout.LabelField($"Sum: {stats.Sum.Value:F2}");
                    if (stats.Average.HasValue) EditorGUILayout.LabelField($"Avg: {stats.Average.Value:F2}");
                }
                else
                {
                    EditorGUILayout.LabelField($"Count: {stats.Count}");
                    EditorGUILayout.LabelField("Type: Non-numeric");
                }
            }
            else
            {
                EditorGUILayout.LabelField("Select a column to view statistics");
            }
            
            EditorGUILayout.EndVertical();
        }

        /// <summary>
        /// Get column statistics
        /// </summary>
        private ColumnStatistics GetColumnStatistics(int columnIndex)
        {
            var stats = new ColumnStatistics { Count = currentTable.RowCount };
            
            if (columnIndex < 0 || columnIndex >= currentTable.ColumnCount) return stats;
            
            var type = currentTable.ColumnTypes[columnIndex];
            if (type != CSVDataType.Int && type != CSVDataType.Float)
            {
                stats.IsNumeric = false;
                return stats;
            }

            stats.IsNumeric = true;
            List<double> values = new List<double>();

            for (int i = 0; i < currentTable.RowCount; i++)
            {
                var cell = currentTable.GetCell(i, columnIndex);
                if (cell != null)
                {
                    var val = cell.GetTypedValue();
                    if (val != null)
                    {
                        if (val is int intVal)
                            values.Add(intVal);
                        else if (val is float floatVal)
                            values.Add(floatVal);
                    }
                }
            }

            if (values.Count > 0)
            {
                stats.Count = values.Count;
                stats.Min = values.Min();
                stats.Max = values.Max();
                stats.Sum = values.Sum();
                stats.Average = values.Average();
            }

            return stats;
        }

        /// <summary>
        /// Column statistics data structure
        /// </summary>
        private class ColumnStatistics
        {
            public int Count;
            public double? Min, Max, Sum, Average;
            public bool IsNumeric;
        }

        /// <summary>
        /// Sort a column
        /// </summary>
        private void SortColumn(int columnIndex, bool ascending)
        {
            if (currentTable != null && isEditMode)
            {
                currentTable.SortColumn(columnIndex, ascending);
                columnSortAscending[columnIndex] = ascending;
            }
        }

        /// <summary>
        /// Duplicate a column
        /// </summary>
        private void DuplicateColumn(int columnIndex)
        {
            if (currentTable != null && isEditMode)
            {
                currentTable.DuplicateColumn(columnIndex);
            }
        }

        /// <summary>
        /// Duplicate a row
        /// </summary>
        private void DuplicateRow(int rowIndex)
        {
            if (currentTable != null && isEditMode)
            {
                currentTable.DuplicateRow(rowIndex);
            }
        }

        /// <summary>
        /// Auto-resize a single column
        /// </summary>
        private void AutoResizeColumn(int columnIndex)
        {
            if (currentTable == null || columnIndex < 0 || columnIndex >= currentTable.ColumnCount) return;

            float maxWidth = 0;
            string header = currentTable.Headers[columnIndex];
            float headerWidth = GUI.skin.label.CalcSize(new GUIContent(header)).x + 20;

            maxWidth = Math.Max(maxWidth, headerWidth);

            for (int i = 0; i < currentTable.RowCount; i++)
            {
                var cell = currentTable.GetCell(i, columnIndex);
                if (cell != null)
                {
                    float cellWidth = GUI.skin.label.CalcSize(new GUIContent(cell.ToString())).x + 20;
                    maxWidth = Math.Max(maxWidth, cellWidth);
                }
            }

            columnWidths[columnIndex] = Math.Max(MIN_COLUMN_WIDTH, Math.Min(maxWidth, 300f));
        }

        /// <summary>
        /// Auto-resize all columns
        /// </summary>
        private void AutoResizeAllColumns()
        {
            if (currentTable == null) return;

            for (int i = 0; i < currentTable.ColumnCount; i++)
            {
                AutoResizeColumn(i);
            }
        }

        /// <summary>
        /// Update column widths dictionary after reordering
        /// </summary>
        private void UpdateColumnWidthsAfterReorder(int fromIndex, int toIndex)
        {
            Dictionary<int, float> newWidths = new Dictionary<int, float>();
            
            foreach (var kvp in columnWidths)
            {
                int oldIndex = kvp.Key;
                float width = kvp.Value;
                
                if (oldIndex == fromIndex)
                {
                    newWidths[toIndex] = width;
                }
                else if (fromIndex < toIndex)
                {
                    // Moving right
                    if (oldIndex > fromIndex && oldIndex <= toIndex)
                    {
                        newWidths[oldIndex - 1] = width;
                    }
                    else
                    {
                        newWidths[oldIndex] = width;
                    }
                }
                else
                {
                    // Moving left
                    if (oldIndex >= toIndex && oldIndex < fromIndex)
                    {
                        newWidths[oldIndex + 1] = width;
                    }
                    else
                    {
                        newWidths[oldIndex] = width;
                    }
                }
            }
            
            columnWidths = newWidths;
        }

        /// <summary>
        /// Show Find & Replace dialog
        /// </summary>
        private void ShowFindReplaceDialog()
        {
            CSVFindReplaceDialog.Show(currentTable, selectionManager, (matches) =>
            {
                // Highlight matches if needed
            });
        }
        
        /// <summary>
        /// Fill Down - copy cell value to selected cells below
        /// </summary>
        private void FillDown(int startRow, int startCol)
        {
            if (currentTable == null || !isEditMode) return;
            
            var startCell = currentTable.GetCell(startRow, startCol);
            if (startCell == null) return;
            
            string valueToFill = startCell.ToString();
            
            // Get selected cells in the same column
            var selectedCells = selectionManager.SelectedCells;
            var cellsToFill = new List<(int row, int col)>();
            
            foreach (var cell in selectedCells)
            {
                if (cell.col == startCol && cell.row > startRow)
                {
                    cellsToFill.Add(cell);
                }
            }
            
            // If no multi-select, fill down to end of table
            if (cellsToFill.Count == 0)
            {
                for (int row = startRow + 1; row < currentTable.RowCount; row++)
                {
                    cellsToFill.Add((row, startCol));
                }
            }
            
            // Fill the cells
            foreach (var cellPos in cellsToFill)
            {
                var cell = currentTable.GetCell(cellPos.row, cellPos.col);
                if (cell != null)
                {
                    cell.SetValue(valueToFill, out string _);
                }
            }
            
            if (cellsToFill.Count > 0)
            {
                currentTable.MarkDirty();
            }
        }
        
        /// <summary>
        /// Show bulk edit dialog
        /// </summary>
        private void ShowBulkEditDialog()
        {
            if (selectionManager.SelectionCount == 0) return;
            
            EditorInputDialog.Show("Bulk Edit", "Enter value for all selected cells:",
                (value) =>
                {
                    if (!string.IsNullOrEmpty(value))
                    {
                        BulkEditCells(value);
                    }
                },
                null,
                "");
        }
        
        /// <summary>
        /// Bulk edit selected cells
        /// </summary>
        private void BulkEditCells(string value)
        {
            if (currentTable == null || !isEditMode) return;
            
            int successCount = 0;
            int failCount = 0;
            
            foreach (var cellPos in selectionManager.SelectedCells)
            {
                var cell = currentTable.GetCell(cellPos.row, cellPos.col);
                if (cell != null)
                {
                    if (cell.SetValue(value, out string _))
                    {
                        successCount++;
                    }
                    else
                    {
                        failCount++;
                    }
                }
            }
            
            if (successCount > 0)
            {
                currentTable.MarkDirty();
            }
            
            if (failCount > 0)
            {
                EditorUtility.DisplayDialog("Bulk Edit", 
                    $"Updated {successCount} cell(s). {failCount} cell(s) failed validation.", "OK");
            }
        }
    }

}
