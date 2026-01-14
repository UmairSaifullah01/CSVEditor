using System;
using UnityEngine;

namespace THEBADDEST
{
    /// <summary>
    /// Represents a single cell in a CSV table with data type validation
    /// </summary>
    [Serializable]
    public class CSVTableCell
    {
        [SerializeField] private string rawValue;
        [SerializeField] private CSVDataType dataType;

        public string RawValue
        {
            get => rawValue;
            set => rawValue = value;
        }

        public CSVDataType DataType
        {
            get => dataType;
            set => dataType = value;
        }

        public CSVTableCell(string value, CSVDataType type = CSVDataType.String)
        {
            rawValue = value ?? "";
            dataType = type;
        }

        /// <summary>
        /// Validates and sets the cell value based on its data type
        /// </summary>
        public bool SetValue(string value, out string errorMessage)
        {
            errorMessage = "";
            
            if (string.IsNullOrEmpty(value))
            {
                rawValue = "";
                return true;
            }

            switch (dataType)
            {
                case CSVDataType.String:
                    rawValue = value;
                    return true;

                case CSVDataType.Int:
                    if (int.TryParse(value, out int intResult))
                    {
                        rawValue = value;
                        return true;
                    }
                    errorMessage = $"Invalid integer value: {value}";
                    return false;

                case CSVDataType.Float:
                    if (float.TryParse(value, out float floatResult))
                    {
                        rawValue = value;
                        return true;
                    }
                    errorMessage = $"Invalid float value: {value}";
                    return false;

                case CSVDataType.Bool:
                    string lowerValue = value.ToLower().Trim();
                    if (lowerValue == "true" || lowerValue == "false" || 
                        lowerValue == "1" || lowerValue == "0" ||
                        lowerValue == "yes" || lowerValue == "no")
                    {
                        // Normalize to true/false
                        if (lowerValue == "1" || lowerValue == "yes")
                            rawValue = "true";
                        else if (lowerValue == "0" || lowerValue == "no")
                            rawValue = "false";
                        else
                            rawValue = lowerValue;
                        return true;
                    }
                    errorMessage = $"Invalid boolean value: {value}. Use true/false, 1/0, or yes/no";
                    return false;

                default:
                    rawValue = value;
                    return true;
            }
        }

        /// <summary>
        /// Gets the typed value of the cell
        /// </summary>
        public object GetTypedValue()
        {
            if (string.IsNullOrEmpty(rawValue))
                return null;

            switch (dataType)
            {
                case CSVDataType.Int:
                    return int.TryParse(rawValue, out int intVal) ? (object)intVal : null;
                case CSVDataType.Float:
                    return float.TryParse(rawValue, out float floatVal) ? (object)floatVal : null;
                case CSVDataType.Bool:
                    string lower = rawValue.ToLower().Trim();
                    return lower == "true" || lower == "1" || lower == "yes";
                default:
                    return rawValue;
            }
        }

        public override string ToString()
        {
            return rawValue ?? "";
        }
    }
}
