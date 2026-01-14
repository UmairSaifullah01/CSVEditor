using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace THEBADDEST
{
    /// <summary>
    /// Manages multi-select functionality for CSV table cells, rows, and columns
    /// </summary>
    public class CSVSelectionManager
    {
        private HashSet<(int row, int col)> selectedCells = new HashSet<(int row, int col)>();
        private (int row, int col)? primarySelection = null;
        private (int row, int col)? anchorSelection = null;

        public HashSet<(int row, int col)> SelectedCells => selectedCells;
        public (int row, int col)? PrimarySelection => primarySelection;
        public int SelectionCount => selectedCells.Count;

        /// <summary>
        /// Clear all selections
        /// </summary>
        public void ClearSelection()
        {
            selectedCells.Clear();
            primarySelection = null;
            anchorSelection = null;
        }

        /// <summary>
        /// Select a single cell (replaces current selection)
        /// </summary>
        public void SelectCell(int row, int col, bool addToSelection = false)
        {
            if (!addToSelection)
            {
                ClearSelection();
            }

            var cell = (row, col);
            if (selectedCells.Contains(cell))
            {
                if (addToSelection)
                {
                    // Toggle off if Ctrl+Click on already selected cell
                    selectedCells.Remove(cell);
                    if (primarySelection == cell)
                    {
                        primarySelection = selectedCells.Count > 0 ? selectedCells.First() : null;
                    }
                }
            }
            else
            {
                selectedCells.Add(cell);
                primarySelection = cell;
            }

            anchorSelection = primarySelection;
        }

        /// <summary>
        /// Select a range of cells (Shift+Click)
        /// </summary>
        public void SelectRange(int startRow, int startCol, int endRow, int endCol)
        {
            if (anchorSelection == null)
            {
                anchorSelection = (startRow, startCol);
            }

            var anchor = anchorSelection.Value;
            int minRow = Math.Min(anchor.row, endRow);
            int maxRow = Math.Max(anchor.row, endRow);
            int minCol = Math.Min(anchor.col, endCol);
            int maxCol = Math.Max(anchor.col, endCol);

            selectedCells.Clear();
            for (int r = minRow; r <= maxRow; r++)
            {
                for (int c = minCol; c <= maxCol; c++)
                {
                    selectedCells.Add((r, c));
                }
            }

            primarySelection = (endRow, endCol);
        }

        /// <summary>
        /// Check if a cell is selected
        /// </summary>
        public bool IsCellSelected(int row, int col)
        {
            return selectedCells.Contains((row, col));
        }

        /// <summary>
        /// Get all selected rows (unique row indices)
        /// </summary>
        public HashSet<int> GetSelectedRows()
        {
            HashSet<int> rows = new HashSet<int>();
            foreach (var cell in selectedCells)
            {
                rows.Add(cell.row);
            }
            return rows;
        }

        /// <summary>
        /// Get all selected columns (unique column indices)
        /// </summary>
        public HashSet<int> GetSelectedColumns()
        {
            HashSet<int> cols = new HashSet<int>();
            foreach (var cell in selectedCells)
            {
                cols.Add(cell.col);
            }
            return cols;
        }

        /// <summary>
        /// Check if selection is a contiguous range
        /// </summary>
        public bool IsContiguousRange()
        {
            if (selectedCells.Count == 0) return false;
            if (selectedCells.Count == 1) return true;

            var rows = selectedCells.Select(c => c.row).OrderBy(r => r).ToList();
            var cols = selectedCells.Select(c => c.col).OrderBy(c => c).ToList();

            // Check if all cells form a rectangle
            int minRow = rows[0];
            int maxRow = rows[rows.Count - 1];
            int minCol = cols[0];
            int maxCol = cols[cols.Count - 1];

            int expectedCount = (maxRow - minRow + 1) * (maxCol - minCol + 1);
            return selectedCells.Count == expectedCount;
        }

        /// <summary>
        /// Get the bounding rectangle of the selection
        /// </summary>
        public (int minRow, int minCol, int maxRow, int maxCol)? GetBoundingRect()
        {
            if (selectedCells.Count == 0) return null;

            int minRow = int.MaxValue, minCol = int.MaxValue;
            int maxRow = int.MinValue, maxCol = int.MinValue;

            foreach (var cell in selectedCells)
            {
                minRow = Math.Min(minRow, cell.row);
                minCol = Math.Min(minCol, cell.col);
                maxRow = Math.Max(maxRow, cell.row);
                maxCol = Math.Max(maxCol, cell.col);
            }

            return (minRow, minCol, maxRow, maxCol);
        }
    }
}
