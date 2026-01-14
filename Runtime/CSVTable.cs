using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace THEBADDEST
{
    /// <summary>
    /// Data model representing a CSV table with headers, rows, and metadata
    /// </summary>
    [Serializable]
    public class CSVTable
    {
        [SerializeField] private string tableName;
        [SerializeField] private List<string> headers;
        [SerializeField] private List<CSVDataType> columnTypes;
        [SerializeField] private List<List<CSVTableCell>> rows;
        [SerializeField] private string filePath;

        public string TableName
        {
            get => tableName;
            set => tableName = value;
        }

        public List<string> Headers => headers;
        public List<CSVDataType> ColumnTypes => columnTypes;
        public List<List<CSVTableCell>> Rows => rows;
        public string FilePath => filePath;

        public int ColumnCount => headers?.Count ?? 0;
        public int RowCount => rows?.Count ?? 0;

        public CSVTable(string name, string path = "")
        {
            tableName = name;
            filePath = path;
            headers = new List<string>();
            columnTypes = new List<CSVDataType>();
            rows = new List<List<CSVTableCell>>();
        }

        /// <summary>
        /// Initialize table with headers and types
        /// </summary>
        public void InitializeHeaders(List<string> headerNames, List<CSVDataType> types = null)
        {
            headers = new List<string>(headerNames);
            
            if (types != null && types.Count == headerNames.Count)
            {
                columnTypes = new List<CSVDataType>(types);
            }
            else
            {
                columnTypes = new List<CSVDataType>();
                for (int i = 0; i < headerNames.Count; i++)
                {
                    columnTypes.Add(CSVDataType.String);
                }
            }
        }

        /// <summary>
        /// Add a new row with empty cells
        /// </summary>
        public void AddRow()
        {
            List<CSVTableCell> newRow = new List<CSVTableCell>();
            for (int i = 0; i < ColumnCount; i++)
            {
                newRow.Add(new CSVTableCell("", columnTypes[i]));
            }
            rows.Add(newRow);
        }

        /// <summary>
        /// Add a row with specific values
        /// </summary>
        public void AddRow(List<string> values)
        {
            List<CSVTableCell> newRow = new List<CSVTableCell>();
            for (int i = 0; i < ColumnCount; i++)
            {
                string value = i < values.Count ? values[i] : "";
                CSVTableCell cell = new CSVTableCell(value, columnTypes[i]);
                newRow.Add(cell);
            }
            rows.Add(newRow);
        }

        /// <summary>
        /// Remove a row at the specified index
        /// </summary>
        public void RemoveRow(int index)
        {
            if (index >= 0 && index < rows.Count)
            {
                rows.RemoveAt(index);
            }
        }

        /// <summary>
        /// Add a new column
        /// </summary>
        public void AddColumn(string headerName, CSVDataType type = CSVDataType.String)
        {
            headers.Add(headerName);
            columnTypes.Add(type);

            // Add empty cell to all existing rows
            foreach (var row in rows)
            {
                row.Add(new CSVTableCell("", type));
            }
        }

        /// <summary>
        /// Remove a column at the specified index
        /// </summary>
        public void RemoveColumn(int index)
        {
            if (index >= 0 && index < headers.Count)
            {
                headers.RemoveAt(index);
                columnTypes.RemoveAt(index);

                foreach (var row in rows)
                {
                    if (index < row.Count)
                    {
                        row.RemoveAt(index);
                    }
                }
            }
        }

        /// <summary>
        /// Rename a column
        /// </summary>
        public void RenameColumn(int index, string newName)
        {
            if (index >= 0 && index < headers.Count)
            {
                headers[index] = newName;
            }
        }

        /// <summary>
        /// Get cell at row and column index
        /// </summary>
        public CSVTableCell GetCell(int rowIndex, int columnIndex)
        {
            if (rowIndex >= 0 && rowIndex < rows.Count &&
                columnIndex >= 0 && columnIndex < ColumnCount)
            {
                return rows[rowIndex][columnIndex];
            }
            return null;
        }

        /// <summary>
        /// Set cell value at row and column index
        /// </summary>
        public bool SetCell(int rowIndex, int columnIndex, string value, out string errorMessage)
        {
            errorMessage = "";
            CSVTableCell cell = GetCell(rowIndex, columnIndex);
            if (cell != null)
            {
                return cell.SetValue(value, out errorMessage);
            }
            errorMessage = "Invalid cell index";
            return false;
        }

        /// <summary>
        /// Set the file path for this table
        /// </summary>
        public void SetFilePath(string path)
        {
            filePath = path;
        }
    }
}
