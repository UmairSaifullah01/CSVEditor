using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using THEBADDEST;

namespace THEBADDEST
{
    /// <summary>
    /// Manages auto-save functionality for CSV tables
    /// </summary>
    public static class CSVAutoSaveManager
    {
        private static Dictionary<string, float> tableLastSaveTime = new Dictionary<string, float>();
        private static bool autoSaveEnabled = true;
        private static float autoSaveInterval = 30f; // seconds
        private static float lastAutoSaveCheck = 0f;

        public static bool AutoSaveEnabled
        {
            get => autoSaveEnabled;
            set => autoSaveEnabled = value;
        }

        public static float AutoSaveInterval
        {
            get => autoSaveInterval;
            set => autoSaveInterval = Mathf.Max(5f, value); // Minimum 5 seconds
        }

        /// <summary>
        /// Update auto-save - call this from EditorWindow.Update()
        /// </summary>
        public static void Update(CSVTable currentTable)
        {
            if (!autoSaveEnabled || currentTable == null) return;
            if (!currentTable.IsDirty) return;

            float currentTime = (float)EditorApplication.timeSinceStartup;

            // Check every second
            if (currentTime - lastAutoSaveCheck < 1f) return;
            lastAutoSaveCheck = currentTime;

            string tableName = currentTable.TableName;
            if (!tableLastSaveTime.ContainsKey(tableName))
            {
                tableLastSaveTime[tableName] = currentTime;
                return;
            }

            float timeSinceLastSave = currentTime - tableLastSaveTime[tableName];
            if (timeSinceLastSave >= autoSaveInterval)
            {
                // Auto-save
                if (CSVTableManager.SaveTable(currentTable))
                {
                    currentTable.MarkClean();
                    tableLastSaveTime[tableName] = currentTime;
                    Debug.Log($"Auto-saved table: {tableName}");
                }
            }
        }

        /// <summary>
        /// Mark table as saved (call after manual save)
        /// </summary>
        public static void MarkTableSaved(string tableName)
        {
            if (tableName != null)
            {
                tableLastSaveTime[tableName] = (float)EditorApplication.timeSinceStartup;
            }
        }

        /// <summary>
        /// Reset auto-save timer for a table
        /// </summary>
        public static void ResetTimer(string tableName)
        {
            if (tableName != null && tableLastSaveTime.ContainsKey(tableName))
            {
                tableLastSaveTime[tableName] = (float)EditorApplication.timeSinceStartup;
            }
        }
    }
}
