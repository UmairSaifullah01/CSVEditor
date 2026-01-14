using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using THEBADDEST;

namespace THEBADDEST
{
    /// <summary>
    /// Manages CSV tables, handles file I/O operations, and provides CRUD operations
    /// </summary>
    public static class CSVTableManager
    {
        private const string CSV_DATA_FOLDER = "Assets/CSVData";
        private static Dictionary<string, CSVTable> loadedTables = new Dictionary<string, CSVTable>();

        /// <summary>
        /// Ensure the CSV data folder exists
        /// </summary>
        public static void EnsureDataFolderExists()
        {
            if (!Directory.Exists(CSV_DATA_FOLDER))
            {
                Directory.CreateDirectory(CSV_DATA_FOLDER);
                AssetDatabase.Refresh();
            }
        }

        /// <summary>
        /// Get all CSV tables from the data folder
        /// </summary>
        public static List<string> GetAllTableNames()
        {
            EnsureDataFolderExists();
            List<string> tableNames = new List<string>();

            if (Directory.Exists(CSV_DATA_FOLDER))
            {
                string[] csvFiles = Directory.GetFiles(CSV_DATA_FOLDER, "*.csv", SearchOption.TopDirectoryOnly);
                foreach (string file in csvFiles)
                {
                    string fileName = Path.GetFileNameWithoutExtension(file);
                    tableNames.Add(fileName);
                }
            }

            return tableNames;
        }

        /// <summary>
        /// Load a CSV table from file
        /// </summary>
        public static CSVTable LoadTable(string tableName)
        {
            if (loadedTables.ContainsKey(tableName))
            {
                return loadedTables[tableName];
            }

            string filePath = Path.Combine(CSV_DATA_FOLDER, $"{tableName}.csv");
            
            if (!File.Exists(filePath))
            {
                return null;
            }

            try
            {
                CSVTable table = ParseCSVFile(filePath);
                table.SetFilePath(filePath);
                loadedTables[tableName] = table;
                return table;
            }
            catch (Exception e)
            {
                Debug.LogError($"Error loading CSV table {tableName}: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// Parse a CSV file into a CSVTable
        /// </summary>
        private static CSVTable ParseCSVFile(string filePath)
        {
            string[] lines = File.ReadAllLines(filePath, Encoding.UTF8);
            
            if (lines.Length == 0)
            {
                string tableName = Path.GetFileNameWithoutExtension(filePath);
                return new CSVTable(tableName, filePath);
            }

            // Parse header
            List<string> headers = ParseCSVLine(lines[0]);
            string tableName2 = Path.GetFileNameWithoutExtension(filePath);
            CSVTable table = new CSVTable(tableName2, filePath);
            
            // Initialize with headers (default to String type for imported files)
            List<CSVDataType> types = new List<CSVDataType>();
            for (int i = 0; i < headers.Count; i++)
            {
                types.Add(CSVDataType.String);
            }
            table.InitializeHeaders(headers, types);

            // Parse rows
            for (int i = 1; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i]))
                    continue;

                List<string> values = ParseCSVLine(lines[i]);
                table.AddRow(values);
            }

            return table;
        }

        /// <summary>
        /// Parse a single CSV line handling quoted fields
        /// </summary>
        private static List<string> ParseCSVLine(string line)
        {
            List<string> fields = new List<string>();
            bool inQuotes = false;
            StringBuilder currentField = new StringBuilder();

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];

                if (c == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        // Escaped quote
                        currentField.Append('"');
                        i++;
                    }
                    else
                    {
                        // Toggle quote state
                        inQuotes = !inQuotes;
                    }
                }
                else if (c == ',' && !inQuotes)
                {
                    // Field separator
                    fields.Add(currentField.ToString());
                    currentField.Clear();
                }
                else
                {
                    currentField.Append(c);
                }
            }

            // Add last field
            fields.Add(currentField.ToString());

            return fields;
        }

        /// <summary>
        /// Save a CSV table to file
        /// </summary>
        public static bool SaveTable(CSVTable table)
        {
            if (table == null)
                return false;

            EnsureDataFolderExists();

            string filePath = string.IsNullOrEmpty(table.FilePath) 
                ? Path.Combine(CSV_DATA_FOLDER, $"{table.TableName}.csv")
                : table.FilePath;

            try
            {
                StringBuilder csv = new StringBuilder();

                // Write headers
                csv.AppendLine(FormatCSVLine(table.Headers));

                // Write rows
                foreach (var row in table.Rows)
                {
                    List<string> values = row.Select(cell => cell.ToString()).ToList();
                    csv.AppendLine(FormatCSVLine(values));
                }

                File.WriteAllText(filePath, csv.ToString(), Encoding.UTF8);
                AssetDatabase.Refresh();

                // Update loaded tables
                if (loadedTables.ContainsKey(table.TableName))
                {
                    loadedTables[table.TableName] = table;
                }

                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"Error saving CSV table {table.TableName}: {e.Message}");
                return false;
            }
        }

        /// <summary>
        /// Format a list of values as a CSV line
        /// </summary>
        private static string FormatCSVLine(List<string> values)
        {
            List<string> escapedValues = new List<string>();
            
            foreach (string value in values)
            {
                string escaped = value ?? "";
                
                // If value contains comma, quote, or newline, wrap in quotes
                if (escaped.Contains(",") || escaped.Contains("\"") || escaped.Contains("\n") || escaped.Contains("\r"))
                {
                    // Escape quotes by doubling them
                    escaped = escaped.Replace("\"", "\"\"");
                    escaped = $"\"{escaped}\"";
                }
                
                escapedValues.Add(escaped);
            }

            return string.Join(",", escapedValues);
        }

        /// <summary>
        /// Create a new table
        /// </summary>
        public static CSVTable CreateTable(string tableName, List<string> headers, List<CSVDataType> types = null)
        {
            if (string.IsNullOrEmpty(tableName))
            {
                Debug.LogError("Table name cannot be empty");
                return null;
            }

            EnsureDataFolderExists();

            string filePath = Path.Combine(CSV_DATA_FOLDER, $"{tableName}.csv");
            
            if (File.Exists(filePath))
            {
                Debug.LogWarning($"Table {tableName} already exists");
                return LoadTable(tableName);
            }

            CSVTable table = new CSVTable(tableName, filePath);
            table.InitializeHeaders(headers, types);
            loadedTables[tableName] = table;

            // Save empty table
            SaveTable(table);

            return table;
        }

        /// <summary>
        /// Delete a table
        /// </summary>
        public static bool DeleteTable(string tableName)
        {
            string filePath = Path.Combine(CSV_DATA_FOLDER, $"{tableName}.csv");
            
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
                AssetDatabase.Refresh();
            }

            if (loadedTables.ContainsKey(tableName))
            {
                loadedTables.Remove(tableName);
            }

            return true;
        }

        /// <summary>
        /// Import an existing CSV file from anywhere in Assets
        /// </summary>
        public static CSVTable ImportCSVFile(string sourcePath)
        {
            // Handle both absolute and relative paths
            string absolutePath = sourcePath;
            if (!Path.IsPathRooted(sourcePath))
            {
                // Relative path - assume it's relative to Assets folder
                absolutePath = Path.Combine(Application.dataPath, sourcePath.Replace("Assets/", "").Replace("Assets\\", ""));
            }
            else if (sourcePath.StartsWith("Assets"))
            {
                // Unity relative path
                absolutePath = Path.Combine(Application.dataPath, sourcePath.Replace("Assets/", "").Replace("Assets\\", ""));
            }

            if (!File.Exists(absolutePath))
            {
                Debug.LogError($"File not found: {absolutePath}");
                return null;
            }

            EnsureDataFolderExists();

            string fileName = Path.GetFileName(absolutePath);
            string tableName = Path.GetFileNameWithoutExtension(fileName);
            string destPath = Path.Combine(CSV_DATA_FOLDER, fileName);

            // If file already exists in CSVData, load it
            if (File.Exists(destPath))
            {
                return LoadTable(tableName);
            }

            // Copy file to CSVData folder
            File.Copy(absolutePath, destPath, true);
            AssetDatabase.Refresh();

            return LoadTable(tableName);
        }

        /// <summary>
        /// Unload a table from memory
        /// </summary>
        public static void UnloadTable(string tableName)
        {
            if (loadedTables.ContainsKey(tableName))
            {
                loadedTables.Remove(tableName);
            }
        }

        /// <summary>
        /// Check if a table has unsaved changes (simplified - always returns true if modified)
        /// </summary>
        public static bool HasUnsavedChanges(CSVTable table)
        {
            // For simplicity, we'll track this in the editor window
            // This could be enhanced with change tracking
            return true;
        }

        /// <summary>
        /// Export a table to a custom file path
        /// </summary>
        public static bool ExportTableToFile(CSVTable table, string filePath, List<int> filteredRowIndices = null, HashSet<int> selectedColumns = null)
        {
            if (table == null || string.IsNullOrEmpty(filePath))
                return false;

            try
            {
                StringBuilder csv = new StringBuilder();

                // Determine which columns to export
                List<int> columnsToExport = new List<int>();
                if (selectedColumns != null && selectedColumns.Count > 0)
                {
                    columnsToExport.AddRange(selectedColumns);
                    columnsToExport.Sort();
                }
                else
                {
                    for (int i = 0; i < table.ColumnCount; i++)
                    {
                        columnsToExport.Add(i);
                    }
                }

                // Write headers (only selected columns)
                List<string> headerValues = new List<string>();
                foreach (int colIndex in columnsToExport)
                {
                    if (colIndex >= 0 && colIndex < table.Headers.Count)
                    {
                        headerValues.Add(table.Headers[colIndex]);
                    }
                }
                csv.AppendLine(FormatCSVLine(headerValues));

                // Determine which rows to export
                List<int> rowsToExport = filteredRowIndices ?? new List<int>();
                if (rowsToExport.Count == 0)
                {
                    for (int i = 0; i < table.RowCount; i++)
                    {
                        rowsToExport.Add(i);
                    }
                }

                // Write rows
                foreach (int rowIndex in rowsToExport)
                {
                    if (rowIndex < 0 || rowIndex >= table.Rows.Count) continue;

                    var row = table.Rows[rowIndex];
                    List<string> rowValues = new List<string>();
                    foreach (int colIndex in columnsToExport)
                    {
                        if (colIndex >= 0 && colIndex < row.Count)
                        {
                            rowValues.Add(row[colIndex].ToString());
                        }
                    }
                    csv.AppendLine(FormatCSVLine(rowValues));
                }

                File.WriteAllText(filePath, csv.ToString(), Encoding.UTF8);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"Error exporting CSV table {table.TableName}: {e.Message}");
                return false;
            }
        }
    }
}
