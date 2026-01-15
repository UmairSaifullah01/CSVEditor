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
    /// Manages multiple tables within a single CSV file
    /// </summary>
    public static class CSVFileManager
    {
        private static Dictionary<string, List<TableInfo>> fileTableCache = new Dictionary<string, List<TableInfo>>();

        /// <summary>
        /// Parse a CSV file to detect all tables
        /// Tables are separated by blank lines, first row of each table is the table name
        /// </summary>
        public static List<TableInfo> ParseMultiTableFile(string filePath)
        {
            if (!File.Exists(filePath))
            {
                return new List<TableInfo>();
            }

            // Check cache
            if (fileTableCache.ContainsKey(filePath))
            {
                return fileTableCache[filePath];
            }

            string[] lines = File.ReadAllLines(filePath, Encoding.UTF8);
            List<TableInfo> tables = new List<TableInfo>();

            if (lines.Length == 0)
            {
                fileTableCache[filePath] = tables;
                return tables;
            }

            // Check if file starts with headers (backward compatibility - single table format)
            if (lines.Length > 0 && !string.IsNullOrWhiteSpace(lines[0]))
            {
                // Check if first line looks like headers (contains comma) or is a table name
                bool firstLineIsHeader = lines[0].Contains(",");
                
                if (firstLineIsHeader)
                {
                    // Old format: single table starting with headers
                    string tableName = Path.GetFileNameWithoutExtension(filePath);
                    TableInfo tableInfo = new TableInfo(tableName, filePath, 0, lines.Length);
                    tables.Add(tableInfo);
                    fileTableCache[filePath] = tables;
                    return tables;
                }
            }

            // Multi-table format: parse tables separated by blank lines
            int currentTableStart = -1;
            string currentTableName = null;

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                bool isBlankLine = string.IsNullOrWhiteSpace(line);

                if (isBlankLine)
                {
                    // End of current table
                    if (currentTableStart >= 0 && currentTableName != null)
                    {
                        TableInfo tableInfo = new TableInfo(currentTableName, filePath, currentTableStart, i);
                        tables.Add(tableInfo);
                        currentTableStart = -1;
                        currentTableName = null;
                    }
                }
                else
                {
                    if (currentTableStart < 0)
                    {
                        // Start of new table - first non-blank line is table name
                        currentTableStart = i;
                        currentTableName = line.Trim();
                    }
                }
            }

            // Handle last table (no blank line at end)
            if (currentTableStart >= 0 && currentTableName != null)
            {
                TableInfo tableInfo = new TableInfo(currentTableName, filePath, currentTableStart, lines.Length);
                tables.Add(tableInfo);
            }

            fileTableCache[filePath] = tables;
            return tables;
        }

        /// <summary>
        /// Get all tables in a file
        /// </summary>
        public static List<TableInfo> GetAllTablesInFile(string filePath)
        {
            return ParseMultiTableFile(filePath);
        }

        /// <summary>
        /// Clear cache for a file (call after modifying file)
        /// </summary>
        public static void ClearCache(string filePath)
        {
            if (fileTableCache.ContainsKey(filePath))
            {
                fileTableCache.Remove(filePath);
            }
        }

        /// <summary>
        /// Clear all caches
        /// </summary>
        public static void ClearAllCaches()
        {
            fileTableCache.Clear();
        }

        /// <summary>
        /// Get table info by name from a file
        /// </summary>
        public static TableInfo GetTableInfo(string filePath, string tableName)
        {
            var tables = GetAllTablesInFile(filePath);
            return tables.FirstOrDefault(t => t.TableName == tableName);
        }
    }
}
