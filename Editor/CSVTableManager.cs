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
        private static Dictionary<string, CSVTable> loadedTables = new Dictionary<string, CSVTable>(); // Key: "filePath:tableName"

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
        /// Get all CSV files from the data folder
        /// </summary>
        public static List<string> GetAllFileNames()
        {
            EnsureDataFolderExists();
            List<string> fileNames = new List<string>();

            if (Directory.Exists(CSV_DATA_FOLDER))
            {
                string[] csvFiles = Directory.GetFiles(CSV_DATA_FOLDER, "*.csv", SearchOption.TopDirectoryOnly);
                foreach (string file in csvFiles)
                {
                    string fileName = Path.GetFileNameWithoutExtension(file);
                    fileNames.Add(fileName);
                }
            }

            return fileNames;
        }

        /// <summary>
        /// Get all table names in format "filePath:tableName"
        /// </summary>
        public static List<string> GetAllTableNames()
        {
            EnsureDataFolderExists();
            List<string> tableIds = new List<string>();

            if (Directory.Exists(CSV_DATA_FOLDER))
            {
                string[] csvFiles = Directory.GetFiles(CSV_DATA_FOLDER, "*.csv", SearchOption.TopDirectoryOnly);
                foreach (string file in csvFiles)
                {
                    var tables = CSVFileManager.GetAllTablesInFile(file);
                    foreach (var tableInfo in tables)
                    {
                        tableIds.Add(tableInfo.GetTableId());
                    }
                }
            }

            return tableIds;
        }

        /// <summary>
        /// Load a CSV table from file (supports both old format and new multi-table format)
        /// </summary>
        public static CSVTable LoadTable(string tableId)
        {
            // tableId format: "filePath:tableName" or legacy "tableName"
            if (loadedTables.ContainsKey(tableId))
            {
                return loadedTables[tableId];
            }

            string filePath;
            string tableName;

            if (tableId.Contains(":"))
            {
                // New format: "filePath:tableName"
                int colonIndex = tableId.LastIndexOf(':');
                filePath = tableId.Substring(0, colonIndex);
                tableName = tableId.Substring(colonIndex + 1);
            }
            else
            {
                // Legacy format: just table name
                tableName = tableId;
                filePath = Path.Combine(CSV_DATA_FOLDER, $"{tableName}.csv");
            }

            if (!File.Exists(filePath))
            {
                return null;
            }

            try
            {
                CSVTable table = ParseCSVFile(filePath, tableName);
                if (table != null)
                {
                    table.SetFilePath(filePath);
                    loadedTables[tableId] = table;
                }
                return table;
            }
            catch (Exception e)
            {
                Debug.LogError($"Error loading CSV table {tableId}: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// Load a table by file path and table name
        /// </summary>
        public static CSVTable LoadTable(string filePath, string tableName)
        {
            string tableId = $"{filePath}:{tableName}";
            return LoadTable(tableId);
        }

        /// <summary>
        /// Parse a CSV file into a CSVTable (supports multi-table format)
        /// </summary>
        private static CSVTable ParseCSVFile(string filePath, string tableName = null)
        {
            string[] lines = File.ReadAllLines(filePath, Encoding.UTF8);
            
            if (lines.Length == 0)
            {
                if (tableName == null)
                    tableName = Path.GetFileNameWithoutExtension(filePath);
                return new CSVTable(tableName, filePath);
            }

            // Check if this is a multi-table file
            var allTables = CSVFileManager.GetAllTablesInFile(filePath);
            
            if (allTables.Count > 1 || (allTables.Count == 1 && allTables[0].TableName != Path.GetFileNameWithoutExtension(filePath)))
            {
                // Multi-table format
                TableInfo tableInfo = null;
                if (tableName != null)
                {
                    tableInfo = allTables.FirstOrDefault(t => t.TableName == tableName);
                }
                else
                {
                    // If no table name specified, use first table
                    tableInfo = allTables.Count > 0 ? allTables[0] : null;
                }

                if (tableInfo == null)
                {
                    return null;
                }

                return ParseTableFromLines(lines, tableInfo);
            }
            else
            {
                // Legacy single-table format (backward compatibility)
                if (tableName == null)
                    tableName = Path.GetFileNameWithoutExtension(filePath);

                // Check if first line is headers (contains comma) or table name
                bool firstLineIsHeader = lines[0].Contains(",");
                
                if (firstLineIsHeader)
                {
                    // Old format: headers on first line
                    List<string> headers = ParseCSVLine(lines[0]);
                    CSVTable table = new CSVTable(tableName, filePath);
                    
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
                else
                {
                    // New format but single table: first line is table name
                    if (lines.Length < 2)
                    {
                        return new CSVTable(tableName, filePath);
                    }

                    List<string> headers = ParseCSVLine(lines[1]);
                    CSVTable table = new CSVTable(tableName, filePath);
                    
                    List<CSVDataType> types = new List<CSVDataType>();
                    for (int i = 0; i < headers.Count; i++)
                    {
                        types.Add(CSVDataType.String);
                    }
                    table.InitializeHeaders(headers, types);

                    // Parse rows (starting from line 2)
                    for (int i = 2; i < lines.Length; i++)
                    {
                        if (string.IsNullOrWhiteSpace(lines[i]))
                            continue;

                        List<string> values = ParseCSVLine(lines[i]);
                        table.AddRow(values);
                    }

                    return table;
                }
            }
        }

        /// <summary>
        /// Parse a specific table from lines using TableInfo
        /// </summary>
        private static CSVTable ParseTableFromLines(string[] lines, TableInfo tableInfo)
        {
            if (tableInfo.StartLineIndex >= lines.Length)
            {
                return new CSVTable(tableInfo.TableName, tableInfo.FilePath);
            }

            // Table name is on StartLineIndex
            // Headers should be on StartLineIndex + 1
            // Data rows start from StartLineIndex + 2

            if (tableInfo.StartLineIndex + 1 >= lines.Length)
            {
                // Only table name, no headers
                return new CSVTable(tableInfo.TableName, tableInfo.FilePath);
            }

            List<string> headers = ParseCSVLine(lines[tableInfo.StartLineIndex + 1]);
            CSVTable table = new CSVTable(tableInfo.TableName, tableInfo.FilePath);
            
            List<CSVDataType> types = new List<CSVDataType>();
            for (int i = 0; i < headers.Count; i++)
            {
                types.Add(CSVDataType.String);
            }
            table.InitializeHeaders(headers, types);

            // Parse rows (from StartLineIndex + 2 to EndLineIndex)
            for (int i = tableInfo.StartLineIndex + 2; i < tableInfo.EndLineIndex; i++)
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
        /// Save a CSV table to file (preserves other tables in multi-table files)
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
                // Check if file has multiple tables
                var allTables = CSVFileManager.GetAllTablesInFile(filePath);
                bool isMultiTableFile = allTables.Count > 1 || 
                    (allTables.Count == 1 && allTables[0].TableName != Path.GetFileNameWithoutExtension(filePath));

                if (isMultiTableFile)
                {
                    // Multi-table file: preserve other tables
                    return SaveTableInMultiTableFile(table, filePath, allTables);
                }
                else
                {
                    // Single table file: simple save
                    return SaveSingleTableFile(table, filePath);
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"Error saving CSV table {table.TableName}: {e.Message}");
                return false;
            }
        }

        /// <summary>
        /// Save a table in a multi-table file (preserves other tables)
        /// </summary>
        private static bool SaveTableInMultiTableFile(CSVTable table, string filePath, List<TableInfo> allTables)
        {
            if (!File.Exists(filePath))
            {
                // New file, just save this table
                return SaveSingleTableFile(table, filePath);
            }

            string[] lines = File.ReadAllLines(filePath, Encoding.UTF8);
            List<string> newLines = new List<string>();

            // Find the table being saved
            TableInfo tableInfo = allTables.FirstOrDefault(t => t.TableName == table.TableName);
            if (tableInfo == null)
            {
                // Table not found, append at end
                // Read all lines and append new table
                newLines.AddRange(lines);
                if (lines.Length > 0 && !string.IsNullOrWhiteSpace(lines[lines.Length - 1]))
                {
                    newLines.Add(""); // Add blank line separator
                }
                newLines.Add(table.TableName);
                newLines.Add(FormatCSVLine(table.Headers));
                foreach (var row in table.Rows)
                {
                    List<string> values = row.Select(cell => cell.ToString()).ToList();
                    newLines.Add(FormatCSVLine(values));
                }
            }
            else
            {
                // Replace existing table section
                // Add lines before this table
                for (int i = 0; i < tableInfo.StartLineIndex; i++)
                {
                    newLines.Add(lines[i]);
                }

                // Add updated table
                newLines.Add(table.TableName);
                newLines.Add(FormatCSVLine(table.Headers));
                foreach (var row in table.Rows)
                {
                    List<string> values = row.Select(cell => cell.ToString()).ToList();
                    newLines.Add(FormatCSVLine(values));
                }

                // Add lines after this table (skip the old table section)
                for (int i = tableInfo.EndLineIndex; i < lines.Length; i++)
                {
                    newLines.Add(lines[i]);
                }
            }

            // Write back to file
            File.WriteAllLines(filePath, newLines.ToArray(), Encoding.UTF8);
            AssetDatabase.Refresh();

            // Clear cache and update loaded tables
            CSVFileManager.ClearCache(filePath);
            string tableId = $"{filePath}:{table.TableName}";
            if (loadedTables.ContainsKey(tableId))
            {
                loadedTables[tableId] = table;
            }

            table.MarkClean();
            return true;
        }

        /// <summary>
        /// Save a single table file (legacy format)
        /// </summary>
        private static bool SaveSingleTableFile(CSVTable table, string filePath)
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
            string tableId = $"{filePath}:{table.TableName}";
            if (loadedTables.ContainsKey(tableId))
            {
                loadedTables[tableId] = table;
            }
            else
            {
                // Also support legacy format
                if (loadedTables.ContainsKey(table.TableName))
                {
                    loadedTables[table.TableName] = table;
                }
            }

            table.MarkClean();
            return true;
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
        /// Create a new table (legacy method - creates new file)
        /// </summary>
        public static CSVTable CreateTable(string tableName, List<string> headers, List<CSVDataType> types = null)
        {
            string filePath = Path.Combine(CSV_DATA_FOLDER, $"{tableName}.csv");
            return AddTableToFile(filePath, tableName, headers, types);
        }

        /// <summary>
        /// Delete a table (supports both single-table files and multi-table files)
        /// </summary>
        public static bool DeleteTable(string tableId)
        {
            string filePath;
            string tableName;

            if (tableId.Contains(":"))
            {
                // New format: "filePath:tableName"
                int colonIndex = tableId.LastIndexOf(':');
                filePath = tableId.Substring(0, colonIndex);
                tableName = tableId.Substring(colonIndex + 1);
            }
            else
            {
                // Legacy format: just table name
                tableName = tableId;
                filePath = Path.Combine(CSV_DATA_FOLDER, $"{tableName}.csv");
            }

            if (!File.Exists(filePath))
            {
                return false;
            }

            // Check if file has multiple tables
            var allTables = CSVFileManager.GetAllTablesInFile(filePath);
            bool isMultiTableFile = allTables.Count > 1 || 
                (allTables.Count == 1 && allTables[0].TableName != Path.GetFileNameWithoutExtension(filePath));

            if (isMultiTableFile)
            {
                // Delete table from multi-table file
                return DeleteTableFromFile(filePath, tableName);
            }
            else
            {
                // Delete entire file (single table)
                File.Delete(filePath);
                AssetDatabase.Refresh();
                CSVFileManager.ClearCache(filePath);
                
                if (loadedTables.ContainsKey(tableId))
                {
                    loadedTables.Remove(tableId);
                }
                if (loadedTables.ContainsKey(tableName))
                {
                    loadedTables.Remove(tableName);
                }

                return true;
            }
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

            // If file already exists in CSVData, load first table
            if (File.Exists(destPath))
            {
                var tables = CSVFileManager.GetAllTablesInFile(destPath);
                if (tables.Count > 0)
                {
                    return LoadTable(destPath, tables[0].TableName);
                }
                return null;
            }

            // Copy file to CSVData folder
            File.Copy(absolutePath, destPath, true);
            AssetDatabase.Refresh();
            CSVFileManager.ClearCache(destPath);

            // Load first table from imported file
            var importedTables = CSVFileManager.GetAllTablesInFile(destPath);
            if (importedTables.Count > 0)
            {
                return LoadTable(destPath, importedTables[0].TableName);
            }
            
            return null;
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
        /// Add a new table to the end of a CSV file
        /// </summary>
        public static CSVTable AddTableToFile(string filePath, string tableName, List<string> headers, List<CSVDataType> types = null)
        {
            EnsureDataFolderExists();

            if (string.IsNullOrEmpty(filePath))
            {
                // Create new file
                filePath = Path.Combine(CSV_DATA_FOLDER, $"{tableName}.csv");
            }

            if (!File.Exists(filePath))
            {
                // New file, create first table
                CSVTable table = new CSVTable(tableName, filePath);
                table.InitializeHeaders(headers, types);
                
                // Save as multi-table format
                List<string> lines = new List<string>();
                lines.Add(tableName);
                lines.Add(FormatCSVLine(headers));
                // Add empty rows if needed
                File.WriteAllLines(filePath, lines.ToArray(), Encoding.UTF8);
                AssetDatabase.Refresh();
                CSVFileManager.ClearCache(filePath);
                
                return table;
            }

            // Append to existing file
            string[] existingLines = File.ReadAllLines(filePath, Encoding.UTF8);
            List<string> newLines = new List<string>(existingLines);

            // Add blank line separator if file doesn't end with one
            if (newLines.Count > 0 && !string.IsNullOrWhiteSpace(newLines[newLines.Count - 1]))
            {
                newLines.Add("");
            }

            // Add table name
            newLines.Add(tableName);
            
            // Add headers
            newLines.Add(FormatCSVLine(headers));

            // Write back
            File.WriteAllLines(filePath, newLines.ToArray(), Encoding.UTF8);
            AssetDatabase.Refresh();
            CSVFileManager.ClearCache(filePath);

            // Create and return table
            CSVTable newTable = new CSVTable(tableName, filePath);
            newTable.InitializeHeaders(headers, types);
            return newTable;
        }

        /// <summary>
        /// Delete a table from a multi-table file
        /// </summary>
        public static bool DeleteTableFromFile(string filePath, string tableName)
        {
            if (!File.Exists(filePath))
            {
                return false;
            }

            var allTables = CSVFileManager.GetAllTablesInFile(filePath);
            TableInfo tableInfo = allTables.FirstOrDefault(t => t.TableName == tableName);
            
            if (tableInfo == null)
            {
                return false;
            }

            string[] lines = File.ReadAllLines(filePath, Encoding.UTF8);
            List<string> newLines = new List<string>();

            // Add lines before this table
            for (int i = 0; i < tableInfo.StartLineIndex; i++)
            {
                newLines.Add(lines[i]);
            }

            // Skip the table section (from StartLineIndex to EndLineIndex)
            // Also skip the blank line before next table if it exists
            int skipStart = tableInfo.StartLineIndex;
            int skipEnd = tableInfo.EndLineIndex;
            
            // If there's a blank line after the table, skip it too
            if (skipEnd < lines.Length && string.IsNullOrWhiteSpace(lines[skipEnd]))
            {
                skipEnd++;
            }

            // Add lines after this table
            for (int i = skipEnd; i < lines.Length; i++)
            {
                newLines.Add(lines[i]);
            }

            // Remove trailing blank lines at the end
            while (newLines.Count > 0 && string.IsNullOrWhiteSpace(newLines[newLines.Count - 1]))
            {
                newLines.RemoveAt(newLines.Count - 1);
            }

            // Write back to file
            File.WriteAllLines(filePath, newLines.ToArray(), Encoding.UTF8);
            AssetDatabase.Refresh();
            CSVFileManager.ClearCache(filePath);

            // Remove from loaded tables
            string tableId = $"{filePath}:{tableName}";
            if (loadedTables.ContainsKey(tableId))
            {
                loadedTables.Remove(tableId);
            }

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

        /// <summary>
        /// Convert a single CSV file into a multi-table layout based on named row ranges.
        /// Row numbers are 1-based and include the header row. Row 1 is treated as the header line;
        /// data starts at row 2.
        /// </summary>
        public static bool ConvertSingleFileToMultiTableByRanges(string filePath, List<RowRangeDefinition> ranges)
        {
            if (string.IsNullOrEmpty(filePath) || ranges == null || ranges.Count == 0)
            {
                Debug.LogError("ConvertSingleFileToMultiTableByRanges: invalid arguments.");
                return false;
            }

            if (!File.Exists(filePath))
            {
                Debug.LogError($"ConvertSingleFileToMultiTableByRanges: file not found at path {filePath}");
                return false;
            }

            try
            {
                string[] lines = File.ReadAllLines(filePath, Encoding.UTF8);
                if (lines.Length == 0)
                {
                    Debug.LogError("ConvertSingleFileToMultiTableByRanges: source CSV is empty.");
                    return false;
                }

                int totalRows = lines.Length;

                // Sort ranges by start row to write them in order
                var orderedRanges = ranges
                    .OrderBy(r => r.StartRow)
                    .ToList();

                List<string> newLines = new List<string>();
                bool firstTable = true;

                foreach (var range in orderedRanges)
                {
                    if (!firstTable)
                    {
                        // Blank line separator between tables
                        newLines.Add(string.Empty);
                    }

                    firstTable = false;

                    // Table name line
                    newLines.Add(range.TableName);

                    // Header line: always taken from the original header row (row 1 -> index 0)
                    string headerLine = lines[0];
                    newLines.Add(headerLine);

                    // Data lines: convert 1-based row indices (including header) to 0-based line indices.
                    // We never duplicate the header as data, so clamp start at index 1.
                    int dataStartIndex = Mathf.Max(range.StartRow - 1, 1);
                    int dataEndIndex = Mathf.Min(range.EndRow - 1, totalRows - 1);

                    for (int i = dataStartIndex; i <= dataEndIndex; i++)
                    {
                        if (i < 0 || i >= totalRows)
                            continue;

                        var line = lines[i];
                        if (string.IsNullOrWhiteSpace(line))
                            continue;

                        newLines.Add(line);
                    }
                }

                File.WriteAllLines(filePath, newLines.ToArray(), Encoding.UTF8);
                AssetDatabase.Refresh();
                CSVFileManager.ClearCache(filePath);

                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"Error converting CSV file to multi-table layout: {e.Message}");
                return false;
            }
        }
    }
}

