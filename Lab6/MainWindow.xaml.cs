using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Interop;

namespace Lab6
{
    public partial class MainWindow : Window
    {
        private const int WM_COPYDATA = 0x004A;
        private const int WM_DATA_READY = 0x0400 + 101;
        private const int WM_START_SORT = 0x0400 + 102;
        private const int WM_SORT_DONE = 0x0400 + 103;

        [StructLayout(LayoutKind.Sequential)]
        private struct COPYDATASTRUCT
        {
            public IntPtr dwData;
            public int cbData;
            public IntPtr lpData;
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int Msg, IntPtr wParam, ref COPYDATASTRUCT lParam);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool MoveWindow(IntPtr hWnd, int X, int Y, int nWidth, int nHeight, bool bRepaint);

        private IntPtr _hwndObject2 = IntPtr.Zero;
        private IntPtr _hwndObject3 = IntPtr.Zero;

        public MainWindow()
        {
            InitializeComponent();
            this.Left = 30;
            this.Top = 40;
            AddLog("Програму Lab6 запущено. Оберіть у меню: Робота -> Ввести параметри та виконати...");
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            HwndSource source = PresentationSource.FromVisual(this) as HwndSource;
            source?.AddHook(WndProc);
        }

        private void AddLog(string text)
        {
            LogList.Items.Add($"[{DateTime.Now:HH:mm:ss}] {text}");
            LogList.ScrollIntoView(LogList.Items[LogList.Items.Count - 1]);
        }

        private void MenuRun_Click(object sender, RoutedEventArgs e)
        {
            ParamsDialog dialog = new ParamsDialog { Owner = this };
            if (dialog.ShowDialog() == true)
            {
                StartWorkflow(dialog.N, dialog.Min, dialog.Max);
            }
        }

        private void StartWorkflow(int n, double min, double max)
        {
            AddLog($"Отримано параметри: n={n}, Min={min}, Max={max}");

            _hwndObject2 = EnsureProcessWindow("Object2");
            _hwndObject3 = EnsureProcessWindow("Object3");

            if (_hwndObject2 == IntPtr.Zero || _hwndObject3 == IntPtr.Zero)
            {
                MessageBox.Show("Не вдалося знайти або запустити Object2.exe / Object3.exe. Виконайте Build Solution!",
                    "Помилка запуску", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            ArrangeWindows();

            IntPtr myHwnd = new WindowInteropHelper(this).Handle;
            string payload = string.Format(CultureInfo.InvariantCulture, "{0};{1};{2}", n, min, max);

            byte[] bytes = System.Text.Encoding.Unicode.GetBytes(payload + "\0");
            IntPtr ptr = Marshal.AllocHGlobal(bytes.Length);
            try
            {
                Marshal.Copy(bytes, 0, ptr, bytes.Length);
                COPYDATASTRUCT cds = new COPYDATASTRUCT
                {
                    dwData = IntPtr.Zero,
                    cbData = bytes.Length,
                    lpData = ptr
                };
                AddLog("Надсилання параметрів до Object2...");
                SendMessage(_hwndObject2, WM_COPYDATA, myHwnd, ref cds);
            }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_DATA_READY)
            {
                AddLog("Object2 згенерував вектор та записав його у буфер обміну.");
                AddLog("Надсилання команди сортування до Object3...");
                IntPtr myHwnd = new WindowInteropHelper(this).Handle;
                SendMessage(_hwndObject3, WM_START_SORT, myHwnd, IntPtr.Zero);
                handled = true;
            }
            else if (msg == WM_SORT_DONE)
            {
                AddLog("Object3 завершив сортування та відобразив результат.");
                handled = true;
            }
            return IntPtr.Zero;
        }

        private IntPtr EnsureProcessWindow(string projectName)
        {
            Process[] existing = Process.GetProcessesByName(projectName);
            if (existing.Length > 0 && existing[0].MainWindowHandle != IntPtr.Zero)
            {
                AddLog($"Програма {projectName} вже запущена — використовуємо активне вікно.");
                return existing[0].MainWindowHandle;
            }

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            DirectoryInfo dir = new DirectoryInfo(baseDir);
            string exePath = null;

            while (dir != null)
            {
                string candidateFolder = Path.Combine(dir.FullName, projectName, "bin");
                if (Directory.Exists(candidateFolder))
                {
                    string[] files = Directory.GetFiles(candidateFolder, $"{projectName}.exe", SearchOption.AllDirectories);
                    if (files.Length > 0)
                    {
                        exePath = files[0];
                        break;
                    }
                }
                dir = dir.Parent;
            }

            if (exePath == null || !File.Exists(exePath))
            {
                AddLog($"ПОМИЛКА: файл {projectName}.exe не знайдено.");
                return IntPtr.Zero;
            }

            AddLog($"Запуск незалежної програми {projectName}.exe...");
            Process proc = Process.Start(exePath);
            if (proc == null) return IntPtr.Zero;

            proc.WaitForInputIdle(3000);
            for (int i = 0; i < 30; i++)
            {
                proc.Refresh();
                if (proc.MainWindowHandle != IntPtr.Zero)
                    return proc.MainWindowHandle;
                Thread.Sleep(100);
            }

            return IntPtr.Zero;
        }

        private void ArrangeWindows()
        {
            this.Left = 30;
            this.Top = 40;
            this.Width = 460;
            this.Height = 360;

            if (_hwndObject2 != IntPtr.Zero)
                MoveWindow(_hwndObject2, 510, 40, 500, 350, true);

            if (_hwndObject3 != IntPtr.Zero)
                MoveWindow(_hwndObject3, 510, 405, 500, 350, true);
        }

        private void MenuExit_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            CloseChildProcesses("Object2");
            CloseChildProcesses("Object3");
        }

        private void CloseChildProcesses(string processName)
        {
            foreach (Process proc in Process.GetProcessesByName(processName))
            {
                try
                {
                    if (!proc.HasExited)
                    {
                        proc.CloseMainWindow();
                        if (!proc.WaitForExit(500))
                            proc.Kill();
                    }
                }
                catch { }
            }
        }
    }
}