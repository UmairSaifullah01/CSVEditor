using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using THEBADDEST;

namespace THEBADDEST
{
    /// <summary>
    /// Find & Replace dialog with regex support
    /// </summary>
    public class CSVFindReplaceDialog : EditorWindow
    {
        private string findText = "";
        private string replaceText = "";
        private bool useRegex = false;
        private bool caseSensitive = false;
        private CSVTable table;
        private CSVSelectionManager selectionManager;
        private List<(int row, int col)> matches = new List<(int row, int col)>();
        private int currentMatchIndex = -1;
        private System.Action<List<(int row, int col)>> onMatchesFound;

        public static void Show(CSVTable table, CSVSelectionManager selectionManager, System.Action<List<(int row, int col)>> onMatchesFound = null)
        {
            CSVFindReplaceDialog window = GetWindow<CSVFindReplaceDialog>(true, "Find & Replace");
            window.table = table;
            window.selectionManager = selectionManager;
            window.onMatchesFound = onMatchesFound;
            window.minSize = new Vector2(400, 200);
            window.maxSize = new Vector2(500, 250);
            window.ShowModal();
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(10);

            // Find field
            EditorGUILayout.LabelField("Find:", EditorStyles.boldLabel);
            GUI.SetNextControlName("FindField");
            findText = EditorGUILayout.TextField(findText);

            EditorGUILayout.Space(5);

            // Replace field
            EditorGUILayout.LabelField("Replace:", EditorStyles.boldLabel);
            replaceText = EditorGUILayout.TextField(replaceText);

            EditorGUILayout.Space(10);

            // Options
            EditorGUILayout.BeginHorizontal();
            useRegex = EditorGUILayout.Toggle("Use Regex", useRegex);
            caseSensitive = EditorGUILayout.Toggle("Case Sensitive", caseSensitive);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(10);

            // Buttons
            EditorGUILayout.BeginHorizontal();
            
            if (GUILayout.Button("Find All", GUILayout.Height(25)))
            {
                FindAll();
            }

            if (GUILayout.Button("Replace", GUILayout.Height(25)))
            {
                ReplaceCurrent();
            }

            if (GUILayout.Button("Replace All", GUILayout.Height(25)))
            {
                ReplaceAll();
            }

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(5);

            // Match count
            if (matches.Count > 0)
            {
                EditorGUILayout.LabelField($"Found {matches.Count} match(es)", EditorStyles.helpBox);
            }

            EditorGUILayout.Space(10);

            // Close button
            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Close", GUILayout.Width(80)))
            {
                Close();
            }
            EditorGUILayout.EndHorizontal();

            if (Event.current.type == EventType.Layout)
            {
                EditorGUI.FocusTextInControl("FindField");
            }

            if (Event.current.type == EventType.KeyDown)
            {
                if (Event.current.keyCode == KeyCode.Escape)
                {
                    Close();
                    Event.current.Use();
                }
                else if (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter)
                {
                    if (Event.current.shift)
                    {
                        ReplaceCurrent();
                    }
                    else
                    {
                        FindAll();
                    }
                    Event.current.Use();
                }
            }
        }

        private void FindAll()
        {
            matches.Clear();
            currentMatchIndex = -1;

            if (string.IsNullOrEmpty(findText) || table == null) return;

            try
            {
                RegexOptions options = RegexOptions.None;
                if (!caseSensitive) options |= RegexOptions.IgnoreCase;

                for (int row = 0; row < table.RowCount; row++)
                {
                    for (int col = 0; col < table.ColumnCount; col++)
                    {
                        var cell = table.GetCell(row, col);
                        if (cell == null) continue;

                        string cellValue = cell.ToString();
                        bool isMatch = false;

                        if (useRegex)
                        {
                            try
                            {
                                Regex regex = new Regex(findText, options);
                                isMatch = regex.IsMatch(cellValue);
                            }
                            catch (Exception e)
                            {
                                EditorUtility.DisplayDialog("Regex Error", $"Invalid regex pattern: {e.Message}", "OK");
                                return;
                            }
                        }
                        else
                        {
                            StringComparison comparison = caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
                            isMatch = cellValue.IndexOf(findText, comparison) >= 0;
                        }

                        if (isMatch)
                        {
                            matches.Add((row, col));
                        }
                    }
                }

                if (matches.Count > 0)
                {
                    currentMatchIndex = 0;
                    if (onMatchesFound != null)
                    {
                        onMatchesFound(matches);
                    }
                }
                else
                {
                    EditorUtility.DisplayDialog("Find", "No matches found.", "OK");
                }
            }
            catch (Exception e)
            {
                EditorUtility.DisplayDialog("Error", $"Error during search: {e.Message}", "OK");
            }
        }

        private void ReplaceCurrent()
        {
            if (currentMatchIndex < 0 || currentMatchIndex >= matches.Count) return;

            var match = matches[currentMatchIndex];
            var cell = table.GetCell(match.row, match.col);
            if (cell == null) return;

            string cellValue = cell.ToString();
            string newValue = cellValue;

            try
            {
                if (useRegex)
                {
                    RegexOptions options = RegexOptions.None;
                    if (!caseSensitive) options |= RegexOptions.IgnoreCase;
                    Regex regex = new Regex(findText, options);
                    newValue = regex.Replace(cellValue, replaceText);
                }
                else
                {
                    StringComparison comparison = caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
                    newValue = cellValue.Replace(findText, replaceText, comparison);
                }

                if (cell.SetValue(newValue, out string error))
                {
                    table.MarkDirty();
                    matches.RemoveAt(currentMatchIndex);
                    if (currentMatchIndex >= matches.Count && matches.Count > 0)
                    {
                        currentMatchIndex = matches.Count - 1;
                    }
                    if (matches.Count == 0)
                    {
                        currentMatchIndex = -1;
                    }
                }
                else
                {
                    EditorUtility.DisplayDialog("Replace Error", error, "OK");
                }
            }
            catch (Exception e)
            {
                EditorUtility.DisplayDialog("Error", $"Error during replace: {e.Message}", "OK");
            }
        }

        private void ReplaceAll()
        {
            if (matches.Count == 0)
            {
                FindAll();
            }

            if (matches.Count == 0) return;

            int replaced = 0;
            List<(int row, int col)> matchesCopy = new List<(int row, int col)>(matches);

            foreach (var match in matchesCopy)
            {
                var cell = table.GetCell(match.row, match.col);
                if (cell == null) continue;

                string cellValue = cell.ToString();
                string newValue = cellValue;

                try
                {
                    if (useRegex)
                    {
                        RegexOptions options = RegexOptions.None;
                        if (!caseSensitive) options |= RegexOptions.IgnoreCase;
                        Regex regex = new Regex(findText, options);
                        newValue = regex.Replace(cellValue, replaceText);
                    }
                    else
                    {
                        StringComparison comparison = caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
                        newValue = cellValue.Replace(findText, replaceText, comparison);
                    }

                    if (cell.SetValue(newValue, out string _))
                    {
                        replaced++;
                        matches.Remove(match);
                    }
                }
                catch (Exception)
                {
                    // Skip errors
                }
            }

            if (replaced > 0)
            {
                table.MarkDirty();
                EditorUtility.DisplayDialog("Replace All", $"Replaced {replaced} occurrence(s).", "OK");
            }

            currentMatchIndex = -1;
        }
    }
}
