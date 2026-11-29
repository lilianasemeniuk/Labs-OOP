using System.Globalization;
using System.Windows;

namespace Lab6
{
    public partial class ParamsDialog : Window
    {
        public int N { get; private set; }
        public double Min { get; private set; }
        public double Max { get; private set; }

        public ParamsDialog()
        {
            InitializeComponent();
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(TxtN.Text.Trim(), out int n) || n <= 0 || n > 1000)
            {
                MessageBox.Show("Введіть коректне ціле число n (від 1 до 1000).", "Помилка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string minStr = TxtMin.Text.Trim().Replace(',', '.');
            string maxStr = TxtMax.Text.Trim().Replace(',', '.');

            if (!double.TryParse(minStr, NumberStyles.Any, CultureInfo.InvariantCulture, out double min) ||
                !double.TryParse(maxStr, NumberStyles.Any, CultureInfo.InvariantCulture, out double max))
            {
                MessageBox.Show("Введіть коректні числові значення для Min та Max.", "Помилка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            N = n;
            Min = min;
            Max = max;
            DialogResult = true;
        }
    }
}
