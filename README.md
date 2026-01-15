
# CSV Editor for Unity

A Google Sheets–like CSV editor that runs directly inside the Unity Editor.  
It lets you manage multiple logical tables per CSV file, edit and validate data safely, and keep game configs under version control.

## Installation

This package is distributed via Unity's built‑in Package Manager. Unity 2019.4 or later is recommended.

1. Open `Window ▸ Package Manager`.
2. Click the `+` button ▸ `Add package from git URL…`.
3. Paste the repository URL for this package and press `Add`.

After installation, the editor window is available under:

- `Tools ▸ CSV Editor`

## Editor Window Overview

The CSV Editor window has a split layout:

- **Left panel – Tables list**
  - Shows all `.csv` files found under `Assets/CSVData`.
  - Each file can contain **multiple tables**.
  - Expand a file to see its tables; click a table to open it.

- **Right panel – Table grid**
  - Spreadsheet‑style grid with headers, data rows, and toolbars.
  - Scrolls horizontally and vertically; the grid expands to fill the window.

## Table & File Management

- **Create Table**: Create a new CSV file (in `Assets/CSVData`) with custom headers and types.
- **Import CSV**: Copy an existing CSV from anywhere in your project into `Assets/CSVData` and open it in the editor.
- **Export CSV**: Export the currently selected table to a standalone CSV file on disk.
- **Refresh List**: Re-scan `Assets/CSVData` for CSV files and tables.
- **Multi‑table CSV support**:
  - A single `.csv` file can contain multiple tables.
  - Each table is stored as a **section** (table name line, header line, data lines).
  - Tables can be **added**, **renamed**, and **deleted** without breaking the file.
- **Define Table Ranges** (1.0):
  - Define multiple named tables inside one CSV by **row ranges** (e.g. rows 1–30 = `UpgradesTable`, 31–60 = `EnemyConfigs`).
  - The dialog converts the CSV into the internal multi‑table layout and populates the left panel automatically.

## Grid Editing Features

- **Edit / Save / Refresh** toolbar:
  - Toggle edit mode, save changes back to disk, or reload from file.
- **Add Record**: Append a new row at the bottom of the table.
- **Extend Fields**: Add new columns with a chosen data type.
- **Find & Replace**: Search within the table with optional replace operations.
- **Auto‑Resize All**: Resize columns based on content width.
- **Statistics**: Show basic numeric stats (count, min, max, sum, average) for the selected column.
- **Freeze Headers**: Keep header row visible while scrolling vertically / horizontally.
- **Per‑column operations**:
  - Sort ascending / descending.
  - Rename, delete, duplicate, and auto‑resize a column.
- **Row operations**:
  - Duplicate or delete a row via the context menu.
- **Cell editing & multi‑selection**:
  - Single‑cell editing with validation based on `CSVDataType`.
  - Multi‑cell selection with **Fill Down** and **Bulk Edit** actions.
  - Keyboard navigation with arrow keys, Home/End, and Tab.
- **Copy / Paste & Undo / Redo**:
  - Standard copy/paste shortcuts (Ctrl+C / Ctrl+V).
  - Per‑cell undo / redo history while editing.
- **Auto‑save support**:
  - `CSVAutoSaveManager` can periodically save dirty tables in the background.

## How Multi‑Table CSVs Work

Internally, each CSV file in `Assets/CSVData` can store several tables.  
Each table is represented by a `TableInfo` section:

- Table name line.
- Header line (comma‑separated column names).
- Data lines for that table.

The **Define Table Ranges** dialog can take an existing “flat” CSV and split it into multiple table sections based on row ranges you specify. After conversion, the editor reads table metadata using `CSVFileManager.GetAllTablesInFile` and each section appears as a separate table in the left panel.

## 🚀 About Me

Umair Saifullah ~ a Unity developer from Pakistan.

## License

This package is released under the MIT License. See `LICENSE.md` for details.


