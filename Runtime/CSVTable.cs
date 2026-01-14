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
        [SerializeField] private bool isDirty = false;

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
        public bool IsDirty => isDirty;

        public CSVTable(string name, string path = "")
        {
            tableName = name;
            filePath = path;
            headers = new List<string>();
            columnTypes = new List<CSVDataType>();
            rows = new List<List<CSVTableCell>>();
            isDirty = false;
        }

        /// <summary>
        /// Mark table as dirty (has unsaved changes)
        /// </summary>
        public void MarkDirty()
        {
            isDirty = true;
        }

        /// <summary>
        /// Mark table as clean (saved)
        /// </summary>
        public void MarkClean()
        {
            isDirty = false;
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
            MarkDirty();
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
                MarkDirty();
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
            MarkDirty();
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
                MarkDirty();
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
                MarkDirty();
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

        /// <summary>
        /// Sort a column ascending or descending
        /// </summary>
        public void SortColumn(int columnIndex, bool ascending)
        {
            if (columnIndex < 0 || columnIndex >= ColumnCount) return;

            rows.Sort((row1, row2) =>
            {
                var cell1 = row1[columnIndex];
                var cell2 = row2[columnIndex];
                var val1 = cell1.GetTypedValue();
                var val2 = cell2.GetTypedValue();

                int comparison = 0;
                if (val1 == null && val2 == null) comparison = 0;
                else if (val1 == null) comparison = -1;
                else if (val2 == null) comparison = 1;
                else if (val1 is IComparable comp1 && val2 is IComparable comp2)
                {
                    comparison = comp1.CompareTo(comp2);
                }
                else
                {
                    comparison = string.Compare(cell1.ToString(), cell2.ToString(), StringComparison.OrdinalIgnoreCase);
                }

                return ascending ? comparison : -comparison;
            });

            MarkDirty();
        }

        /// <summary>
        /// Reorder a column from one index to another
        /// </summary>
        public void ReorderColumn(int fromIndex, int toIndex)
        {
            if (fromIndex < 0 || fromIndex >= ColumnCount || toIndex < 0 || toIndex >= ColumnCount) return;
            if (fromIndex == toIndex) return;

            // Reorder header and type
            string header = headers[fromIndex];
            CSVDataType type = columnTypes[fromIndex];
            headers.RemoveAt(fromIndex);
            columnTypes.RemoveAt(fromIndex);
            headers.Insert(toIndex, header);
            columnTypes.Insert(toIndex, type);

            // Reorder cells in all rows
            foreach (var row in rows)
            {
                CSVTableCell cell = row[fromIndex];
                row.RemoveAt(fromIndex);
                row.Insert(toIndex, cell);
            }

            MarkDirty();
        }

        /// <summary>
        /// Duplicate a column
        /// </summary>
        public void DuplicateColumn(int columnIndex)
        {
            if (columnIndex < 0 || columnIndex >= ColumnCount) return;

            string originalHeader = headers[columnIndex];
            string newHeader = originalHeader + "_Copy";
            CSVDataType type = columnTypes[columnIndex];

            // Find unique name if _Copy already exists
            int copyNum = 1;
            while (headers.Contains(newHeader))
            {
                newHeader = originalHeader + "_Copy" + copyNum;
                copyNum++;
            }

            headers.Add(newHeader);
            columnTypes.Add(type);

            foreach (var row in rows)
            {
                var originalCell = row[columnIndex];
                var newCell = new CSVTableCell(originalCell.RawValue, type);
                row.Add(newCell);
            }

            MarkDirty();
        }

        /// <summary>
        /// Duplicate a row
        /// </summary>
        public void DuplicateRow(int rowIndex)
        {
            if (rowIndex < 0 || rowIndex >= rows.Count) return;

            var originalRow = rows[rowIndex];
            var newRow = new List<CSVTableCell>();
            foreach (var cell in originalRow)
            {
                newRow.Add(new CSVTableCell(cell.RawValue, cell.DataType));
            }
            rows.Insert(rowIndex + 1, newRow);
            MarkDirty();
        }
    }
}
