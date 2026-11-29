using System;
using System.Data;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Object2
{
    public partial class MainWindow : Window
    {

        private const int WM_COPYDATA = 0x004A;
        private const int WM_DATA_READY = 0x0400 + 101;

        [StructLayout(LayoutKind.Sequential)]
        private struct COPYDATASTRUCT
        {
            public IntPtr dwData;
            public int cbData;
            public IntPtr lpData;
        }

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
            if (msg == WM_COPYDATA)
            {
                COPYDATASTRUCT cds = Marshal.PtrToStructure<COPYDATASTRUCT>(lParam);
                string message = Marshal.PtrToStringUni(cds.lpData, cds.cbData / 2);

                string[] parts = message.Split(';');
                if (parts.Length == 3 &&
                    int.TryParse(parts[0], out int n) &&
                    double.TryParse(parts[1], NumberStyles.Any, CultureInfo.InvariantCulture, out double min) &&
                    double.TryParse(parts[2], NumberStyles.Any, CultureInfo.InvariantCulture, out double max))
                {
                    GenerateAndSend(n, min, max, wParam);
                }

                handled = true;
            }
            return IntPtr.Zero;
        }

        private void GenerateAndSend(int n, double min, double max, IntPtr lab6Hwnd)
        {
            if (min > max)
            {
                (min, max) = (max, min);
            }

            Random rand = new Random();
            double[] vector = new double[n];
            StringBuilder clipboardBuilder = new StringBuilder();

            for (int i = 0; i < n; i++)
            {
                double val = min + rand.NextDouble() * (max - min);
                vector[i] = Math.Round(val, 3);
                clipboardBuilder.Append(vector[i].ToString(CultureInfo.InvariantCulture));
                if (i < n - 1)
                    clipboardBuilder.Append(" ");
            }

            DisplayInGrid(vector, 5);
            StatusText.Text = $"Згенеровано елементів: {n} (діапазон [{min}; {max}])";

            Clipboard.SetText(clipboardBuilder.ToString());

            if (lab6Hwnd != IntPtr.Zero)
            {
                SendMessage(lab6Hwnd, WM_DATA_READY, new WindowInteropHelper(this).Handle, IntPtr.Zero);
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

            NumbersGrid.ItemsSource = table.DefaultView;
        }
    }
}