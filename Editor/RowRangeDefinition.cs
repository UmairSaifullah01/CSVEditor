using System;

namespace THEBADDEST
{
    /// <summary>
    /// Simple data container for a logical table definition within a CSV file,
    /// identified by name and a row range (1-based, inclusive).
    /// </summary>
    [Serializable]
    public class RowRangeDefinition
    {
        public string TableName;
        public int StartRow;
        public int EndRow;
    }
}

