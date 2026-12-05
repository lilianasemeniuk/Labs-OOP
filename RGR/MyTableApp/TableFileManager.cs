using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace MyTableApp
{
    public class TableFileManager
    {
        public (string[] headers, List<string[]> rows) LoadFromDelimitedAscii(string filePath)
        {
            string[] lines = File.ReadAllLines(filePath, Encoding.UTF8);
            if (lines.Length == 0)
            {
                throw new Exception("Файл порожній.");
            }

            string[] headers = lines[0].Split('\t');
            int columnCount = headers.Length;

            List<string[]> rows = new List<string[]>();

            for (int i = 1; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i]))
                    continue;

                string[] parts = lines[i].Split('\t');
                string[] row = new string[columnCount];

                for (int c = 0; c < columnCount; c++)
                {
                    row[c] = c < parts.Length ? parts[c] : string.Empty;
                }

                rows.Add(row);
            }

            return (headers, rows);
        }

        public void SaveToDelimitedAscii(string filePath, string[] headers, List<string[]> rows)
        {
            List<string> lines = new List<string>();

            lines.Add(string.Join("\t", headers));

            foreach (string[] row in rows)
            {
                lines.Add(string.Join("\t", row));
            }

            File.WriteAllLines(filePath, lines, Encoding.UTF8);
        }
    }
}
