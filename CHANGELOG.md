# Changelog

All notable changes to the **CSV Editor** package will be documented in this file.

The format is based on [Keep a Changelog](http://keepachangelog.com/en/1.0.0/)
and this project adheres to [Semantic Versioning](http://semver.org/spec/v2.0.0.html).

## [1.0.0] - 2026-01-16

### Added
- CSV Editor main window with split layout (`Tools ▸ CSV Editor`).
- Table list panel with CSV file grouping under `Assets/CSVData`.
- Support for multiple tables stored in a single CSV file.
- Dialogs for creating tables, adding tables to an existing file, adding columns, and find & replace.
- Spreadsheet-style table grid with:
  - Edit/Save/Refresh toolbar.
  - Add Record / Extend Fields actions.
  - Auto-Resize All, column statistics, and Freeze Headers.
  - Column sort/rename/delete/duplicate.
  - Row duplicate/delete, cell multi-selection, Fill Down, and Bulk Edit.
  - Copy/paste and per-cell undo/redo.
- Auto‑save manager for saving dirty tables periodically.

### Changed
- Table grid now expands to fill the available window height so scrollbars sit at the bottom of the panel.

### Fixed
- Header row is now clipped to the right panel and no longer overlaps the left tables sidebar when scrolling horizontally.

### New Features (1.0 multi-table tools)
- **Define Table Ranges** dialog to declare multiple named tables inside a single CSV using row ranges.
- Conversion helper to rewrite a flat CSV into the internal multi-table layout based on those ranges.
- Left panel automatically discovers and lists all tables from multi-table CSV files.

