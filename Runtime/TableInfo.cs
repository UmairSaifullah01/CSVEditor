using System;
using UnityEngine;

namespace THEBADDEST
{
    /// <summary>
    /// Metadata for a table within a multi-table CSV file
    /// </summary>
    [Serializable]
    public class TableInfo
    {
        public string TableName;
        public string FilePath;
        public int StartLineIndex;  // Line where table name appears (0-based)
        public int EndLineIndex;    // Line before next table or end of file (exclusive)
        public CSVTable Table;      // Loaded table instance (null if not loaded)

        public TableInfo(string tableName, string filePath, int startLine, int endLine)
        {
            TableName = tableName;
            FilePath = filePath;
            StartLineIndex = startLine;
            EndLineIndex = endLine;
            Table = null;
        }

        /// <summary>
        /// Get unique identifier for this table
        /// </summary>
        public string GetTableId()
        {
            return $"{FilePath}:{TableName}";
        }
    }
}
