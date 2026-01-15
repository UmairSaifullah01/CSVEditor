using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace THEBADDEST
{
    /// <summary>
    /// Dialog window to define multiple named tables within a single CSV file by row ranges.
    /// </summary>
    public class RowRangeTableDialog : EditorWindow
    {
        private string filePath;
        private string fileName;
        private string[] lines;
        private int totalRows;

        private Vector2 scrollPosition;
        private List<RowRangeDefinition> ranges = new List<RowRangeDefinition>();
        private string errorMessage = "";

        public static void Show(string filePath)
        {
            var window = GetWindow<RowRangeTableDialog>(true, "Define Table Ranges");
            window.minSize = new Vector2(450, 300);
            window.Initialize(filePath);
            window.Show();
        }

        private void Initialize(string path)
        {
            filePath = path;
            fileName = Path.GetFileName(filePath);

            if (!File.Exists(filePath))
            {
                lines = Array.Empty<string>();
                totalRows = 0;
                ranges.Clear();
                errorMessage = "File not found.";
                return;
            }

            lines = File.ReadAllLines(filePath);
            totalRows = lines.Length;

            // Prepopulate from existing multi-table metadata if any
            ranges.Clear();
            var existingTables = CSVFileManager.GetAllTablesInFile(filePath);
            if (existingTables != null && existingTables.Count > 0)
            {
                foreach (var tableInfo in existingTables)
                {
                    // TableInfo.StartLineIndex is table name line (0-based)
                    // TableInfo.EndLineIndex is exclusive; last data line index is EndLineIndex - 1
                    int headerRowNumber = tableInfo.StartLineIndex + 1; // header row is next line
                    int endRowNumber = tableInfo.EndLineIndex; // exclusive → last data row index + 1

                    ranges.Add(new RowRangeDefinition
                    {
                        TableName = tableInfo.TableName,
                        StartRow = Mathf.Clamp(headerRowNumber, 1, Math.Max(1, totalRows)),
                        EndRow = Mathf.Clamp(endRowNumber, 1, Math.Max(1, totalRows))
                    });
                }
            }

            if (ranges.Count == 0)
            {
                // Default single range covering the whole file
                ranges.Add(new RowRangeDefinition
                {
                    TableName = Path.GetFileNameWithoutExtension(filePath),
                    StartRow = 1,
                    EndRow = Math.Max(1, totalRows)
                });
            }

            errorMessage = "";
        }

        private void OnGUI()
        {
            if (string.IsNullOrEmpty(filePath))
            {
                EditorGUILayout.HelpBox("No CSV file selected.", MessageType.Warning);
                return;
            }

            EditorGUILayout.LabelField("CSV File:", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(fileName);

            EditorGUILayout.Space();

            EditorGUILayout.HelpBox(
                "Define logical tables by row ranges.\n" +
                "Row numbering is 1-based and includes the header row.\n" +
                "Row 1 is treated as the header; data starts at row 2.",
                MessageType.Info);

            EditorGUILayout.LabelField($"Total Rows in File: {totalRows}");

            EditorGUILayout.Space();

            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

            for (int i = 0; i < ranges.Count; i++)
            {
                var range = ranges[i];

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField($"Table {i + 1}", EditorStyles.boldLabel);
                if (GUILayout.Button("Remove", GUILayout.Width(70)))
                {
                    ranges.RemoveAt(i);
                    GUI.FocusControl(null);
                    break;
                }
                EditorGUILayout.EndHorizontal();

                range.TableName = EditorGUILayout.TextField("Table Name", range.TableName);
                range.StartRow = EditorGUILayout.IntField("Start Row", range.StartRow);
                range.EndRow = EditorGUILayout.IntField("End Row", range.EndRow);

                // Clamp to sensible bounds while editing
                range.StartRow = Mathf.Max(1, range.StartRow);
                range.EndRow = Mathf.Max(range.StartRow, range.EndRow);

                ranges[i] = range;

                EditorGUILayout.EndVertical();
            }

            EditorGUILayout.EndScrollView();

            if (GUILayout.Button("Add Range", GUILayout.Height(22)))
            {
                int suggestedStart = 1;
                if (ranges.Count > 0)
                {
                    suggestedStart = ranges.Max(r => r.EndRow) + 1;
                }

                ranges.Add(new RowRangeDefinition
                {
                    TableName = $"Table_{ranges.Count + 1}",
                    StartRow = suggestedStart,
                    EndRow = Math.Max(suggestedStart, totalRows)
                });
            }

            EditorGUILayout.Space();

            if (!string.IsNullOrEmpty(errorMessage))
            {
                EditorGUILayout.HelpBox(errorMessage, MessageType.Error);
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Apply", GUILayout.Height(25)))
            {
                if (ValidateRanges())
                {
                    bool success = CSVTableManager.ConvertSingleFileToMultiTableByRanges(filePath, ranges);
                    if (success)
                    {
                        EditorUtility.DisplayDialog("Define Table Ranges",
                            "CSV file converted to multi-table layout successfully.", "OK");
                        Close();
                    }
                    else
                    {
                        errorMessage = "Failed to convert CSV file. Check the Console for details.";
                    }
                }
            }

            if (GUILayout.Button("Cancel", GUILayout.Height(25)))
            {
                Close();
            }
            EditorGUILayout.EndHorizontal();
        }

        private bool ValidateRanges()
        {
            errorMessage = "";

            if (ranges == null || ranges.Count == 0)
            {
                errorMessage = "At least one table range is required.";
                return false;
            }

            if (totalRows <= 0)
            {
                errorMessage = "The CSV file appears to be empty.";
                return false;
            }

            // Basic per-range validation
            HashSet<string> names = new HashSet<string>();
            foreach (var range in ranges)
            {
                if (string.IsNullOrWhiteSpace(range.TableName))
                {
                    errorMessage = "Table names cannot be empty.";
                    return false;
                }

                if (!names.Add(range.TableName))
                {
                    errorMessage = $"Duplicate table name detected: '{range.TableName}'.";
                    return false;
                }

                if (range.StartRow < 1 || range.StartRow > totalRows)
                {
                    errorMessage = $"Start Row for '{range.TableName}' is out of bounds.";
                    return false;
                }

                if (range.EndRow < range.StartRow || range.EndRow > totalRows)
                {
                    errorMessage = $"End Row for '{range.TableName}' is out of bounds or before Start Row.";
                    return false;
                }
            }

            // Overlap validation (row ranges must not overlap)
            var ordered = ranges.OrderBy(r => r.StartRow).ToList();
            for (int i = 1; i < ordered.Count; i++)
            {
                var prev = ordered[i - 1];
                var current = ordered[i];
                if (current.StartRow <= prev.EndRow)
                {
                    errorMessage =
                        $"Ranges for '{prev.TableName}' and '{current.TableName}' overlap. Adjust Start/End rows.";
                    return false;
                }
            }

            return true;
        }
    }
}

