using System;
using System.Collections.Generic;
using System.Data;

namespace MyTableApp
{
    public class MyTableClass
    {
        private readonly TableFileManager _fileManager;
        // Стек попередніх станів таблиці (заголовки + рядки) для Ctrl + Z
        private readonly Stack<(string[] headers, List<string[]> rows)> _undoStack;

        public string[] Headers { get; private set; } = Array.Empty<string>();
        public List<string[]> Rows { get; private set; } = new List<string[]>();
        public string CurrentFilePath { get; set; } = string.Empty;
        public bool IsModified { get; private set; }

        public bool CanUndo => _undoStack.Count > 0;

        public MyTableClass()
        {
            _fileManager = new TableFileManager();
            _undoStack = new Stack<(string[] headers, List<string[]> rows)>();
            CreateSampleTable();
        }

        // Збереження копії поточного стану таблиці перед зміною
        private void SaveStateForUndo()
        {
            string[] headersCopy = new string[Headers.Length];
            Array.Copy(Headers, headersCopy, Headers.Length);

            List<string[]> rowsCopy = new List<string[]>();
            foreach (string[] row in Rows)
            {
                string[] rowCopy = new string[row.Length];
                Array.Copy(row, rowCopy, row.Length);
                rowsCopy.Add(rowCopy);
            }
            _undoStack.Push((headersCopy, rowsCopy));
        }

        // Початкова тестова таблиця
        public void CreateSampleTable()
        {
            Headers = new string[] { "Кафедра", "Шифр", "Норм", "Вибір", "Цикл", "Години", "Лекції", "Практ" };
            Rows = new List<string[]>
            {
                new string[] { "Англійської мови гуманітарного спрямування №3", "1.4/9", "норм", "виб.студ", "гум.соц-ек", "30", "18", "12" },
                new string[] { "Обчислювальної техніки", "П.1/с", "вар", "проф", "обов", "210", "72", "36" },
                new string[] { "Обчислювальної техніки", "П.2/с", "вар", "проф", "обов", "135", "36", "36" },
                new string[] { "Автоматизованих систем обробки інформації та управління", "П.3/с", "вар", "проф", "обов", "195", "54", "54" },
                new string[] { "Обчислювальної техніки", "П.4/с", "вар", "проф", "виб.студ", "150", "36", "36" }
            };

            CurrentFilePath = string.Empty;
            IsModified = false;
            _undoStack.Clear();
        }

        // Порожня таблиця з одним рядком
        public void CreateEmptyTable(int columnsCount = 5)
        {
            Headers = new string[columnsCount];
            for (int i = 0; i < columnsCount; i++)
                Headers[i] = $"Стовпець {i + 1}";

            Rows = new List<string[]> { new string[columnsCount] };
            for (int i = 0; i < columnsCount; i++)
                Rows[0][i] = "";

            CurrentFilePath = string.Empty;
            IsModified = false;
            _undoStack.Clear();
        }

        public void LoadFromFile(string filePath)
        {
            var data = _fileManager.LoadFromDelimitedAscii(filePath);
            Headers = data.headers;
            Rows = data.rows;
            CurrentFilePath = filePath;
            IsModified = false;
            _undoStack.Clear();
        }

        public void SaveToFile(string filePath)
        {
            _fileManager.SaveToDelimitedAscii(filePath, Headers, Rows);
            CurrentFilePath = filePath;
            IsModified = false;
        }

        public bool UpdateCell(int rowIndex, int columnIndex, string newValue)
        {
            if (rowIndex < 0 || rowIndex >= Rows.Count) return false;
            if (columnIndex < 0 || columnIndex >= Headers.Length) return false;

            string oldValue = Rows[rowIndex][columnIndex];
            if (oldValue == newValue) return false;

            SaveStateForUndo();
            Rows[rowIndex][columnIndex] = newValue;
            IsModified = true;
            return true;
        }

        // Перейменування стовпця із записом у стек відміни
        public bool RenameColumn(int columnIndex, string newName)
        {
            if (columnIndex < 0 || columnIndex >= Headers.Length) return false;
            if (string.IsNullOrWhiteSpace(newName) || Headers[columnIndex] == newName) return false;

            SaveStateForUndo();
            Headers[columnIndex] = newName.Trim();
            IsModified = true;
            return true;
        }

        public void AddEmptyRow()
        {
            SaveStateForUndo();
            string[] newRow = new string[Headers.Length];
            for (int i = 0; i < newRow.Length; i++)
                newRow[i] = "";

            Rows.Add(newRow);
            IsModified = true;
        }

        public void RemoveRow(int rowIndex)
        {
            if (rowIndex >= 0 && rowIndex < Rows.Count)
            {
                SaveStateForUndo();
                Rows.RemoveAt(rowIndex);
                IsModified = true;
            }
        }

        public void AddColumn(string columnName)
        {
            SaveStateForUndo();

            string[] newHeaders = new string[Headers.Length + 1];
            Array.Copy(Headers, newHeaders, Headers.Length);
            newHeaders[Headers.Length] = columnName;
            Headers = newHeaders;

            for (int i = 0; i < Rows.Count; i++)
            {
                string[] newRow = new string[Headers.Length];
                Array.Copy(Rows[i], newRow, Rows[i].Length);
                newRow[Headers.Length - 1] = "";
                Rows[i] = newRow;
            }

            IsModified = true;
        }

        public bool UndoLastEdit()
        {
            if (_undoStack.Count == 0) return false;

            var previousState = _undoStack.Pop();
            Headers = previousState.headers;
            Rows = previousState.rows;
            IsModified = true;
            return true;
        }

        public DataView GetDataView()
        {
            DataTable table = new DataTable();

            for (int c = 0; c < Headers.Length; c++)
            {
                string colName = string.IsNullOrWhiteSpace(Headers[c]) ? $"Стовпець {c + 1}" : Headers[c];
                if (table.Columns.Contains(colName))
                {
                    colName = $"{colName}_{c + 1}";
                }
                table.Columns.Add(colName, typeof(string));
            }

            foreach (string[] row in Rows)
            {
                DataRow dataRow = table.NewRow();
                for (int c = 0; c < Headers.Length; c++)
                {
                    dataRow[c] = c < row.Length ? row[c] : string.Empty;
                }
                table.Rows.Add(dataRow);
            }

            return table.DefaultView;
        }
    }
}