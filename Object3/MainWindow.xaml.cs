using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Object3
{
    public partial class MainWindow : Window
    {
        private const int WM_START_SORT = 0x0400 + 102;
        private const int WM_SORT_DONE = 0x0400 + 103;

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

        public MainWindow()
        {
            InitializeComponent();
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            HwndSource source = PresentationSource.FromVisual(this) as HwndSource;
            source?.AddHook(WndProc);
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_START_SORT)
            {
                ReadSortAndDisplay(wParam);
                handled = true;
            }
            return IntPtr.Zero;
        }

        private void ReadSortAndDisplay(IntPtr lab6Hwnd)
        {
            try
            {
                if (!Clipboard.ContainsText())
                {
                    StatusText.Text = "Помилка: буфер обміну не містить тексту.";
                    return;
                }

                string rawText = Clipboard.GetText();
                string[] tokens = rawText.Split(new[] { ' ', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries);

                List<double> numbers = new List<double>();
                foreach (string token in tokens)
                {
                    if (double.TryParse(token, NumberStyles.Any, CultureInfo.InvariantCulture, out double val))
                    {
                        numbers.Add(val);
                    }
                }

                double[] sortedArray = numbers.ToArray();
                Array.Sort(sortedArray);

                DisplayInGrid(sortedArray, 5);
                StatusText.Text = $"Відсортовано елементів: {sortedArray.Length} (за зростанням)";

                if (lab6Hwnd != IntPtr.Zero)
                {
                    SendMessage(lab6Hwnd, WM_SORT_DONE, new WindowInteropHelper(this).Handle, IntPtr.Zero);
                }
            }
            catch (Exception ex)
            {
                StatusText.Text = $"Помилка обробки: {ex.Message}";
            }
        }

        private void DisplayInGrid(double[] data, int columnsCount)
        {
            DataTable table = new DataTable();
            for (int c = 0; c < columnsCount; c++)
            {
                table.Columns.Add($"Стовпчик {c + 1}", typeof(string));
            }

            int rowsCount = (int)Math.Ceiling((double)data.Length / columnsCount);
            for (int r = 0; r < rowsCount; r++)
            {
                DataRow row = table.NewRow();
                for (int c = 0; c < columnsCount; c++)
                {
                    int index = r * columnsCount + c;
                    if (index < data.Length)
                    {
                        row[c] = $"[{index}]: {data[index].ToString("F3", CultureInfo.InvariantCulture)}";
                    }
                }
                table.Rows.Add(row);
            }

            SortedGrid.ItemsSource = table.DefaultView;
        }
    }
}