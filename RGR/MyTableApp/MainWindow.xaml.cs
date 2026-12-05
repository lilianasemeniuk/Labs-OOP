using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using System.Windows.Controls.Primitives;

namespace MyTableApp
{
    public partial class MainWindow : Window
    {
        private readonly MyTableClass _tableModel;
        private string _valueBeforeEdit = string.Empty;

        public MainWindow()
        {
            InitializeComponent();
            _tableModel = new MyTableClass();
            RefreshTableView();
        }

        private void RefreshTableView()
        {
            MainDataGrid.ItemsSource = _tableModel.GetDataView();
            MenuUndo.IsEnabled = _tableModel.CanUndo;

            string fileName = string.IsNullOrEmpty(_tableModel.CurrentFilePath)
                ? "Новий документ"
                : _tableModel.CurrentFilePath;

            string star = _tableModel.IsModified ? "*" : "";
            Title = $"Таблиця - {fileName}{star}";
        }

        private void MainDataGrid_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            e.Row.Header = (e.Row.GetIndex() + 1).ToString();
        }

        private void MainDataGrid_BeginningEdit(object sender, DataGridBeginningEditEventArgs e)
        {
            if (e.Row.Item is DataRowView rowView)
            {
                int colIndex = e.Column.DisplayIndex;
                _valueBeforeEdit = rowView[colIndex]?.ToString() ?? string.Empty;
            }
        }

        private void MainDataGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            if (e.EditAction == DataGridEditAction.Cancel)
            {
                StatusText.Text = "Редагування скасовано (Esc).";
                return;
            }

            if (e.EditingElement is TextBox textBox)
            {
                int rowIndex = e.Row.GetIndex();
                int colIndex = e.Column.DisplayIndex;
                string newValue = textBox.Text;

                if (_tableModel.UpdateCell(rowIndex, colIndex, newValue))
                {
                    MenuUndo.IsEnabled = _tableModel.CanUndo;
                    StatusText.Text = $"Змінено комірку [{rowIndex + 1}, {colIndex + 1}]: «{_valueBeforeEdit}» -> «{newValue}»";

                    string fileName = string.IsNullOrEmpty(_tableModel.CurrentFilePath) ? "Новий документ" : _tableModel.CurrentFilePath;
                    Title = $"Таблиця - {fileName}*";
                }
            }
        }

        private void MainDataGrid_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                MainDataGrid.CancelEdit(DataGridEditingUnit.Cell);
            }
            else if (e.Key == Key.Enter)
            {
                MainDataGrid.CommitEdit(DataGridEditingUnit.Cell, true);
                e.Handled = true;
            }
        }

        private void ColumnHeader_PreviewMouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (sender is DataGridColumnHeader header && header.Column != null)
            {
                e.Handled = true;
                int colIndex = header.Column.DisplayIndex;
                string currentName = _tableModel.Headers[colIndex];

                Window dialog = new Window
                {
                    Title = "Назва стовпця",
                    Width = 320,
                    Height = 145,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    Owner = this,
                    ResizeMode = ResizeMode.NoResize
                };

                StackPanel panel = new StackPanel { Margin = new Thickness(12) };
                panel.Children.Add(new TextBlock { Text = "Введіть нову назву стовпця:", Margin = new Thickness(0, 0, 0, 6) });

                TextBox inputBox = new TextBox { Text = currentName, Padding = new Thickness(4) };
                inputBox.SelectAll();
                panel.Children.Add(inputBox);

                Button okBtn = new Button { Content = "OK", Width = 75, Margin = new Thickness(0, 10, 0, 0), HorizontalAlignment = HorizontalAlignment.Right, IsDefault = true };
                okBtn.Click += (s, args) => { dialog.DialogResult = true; };
                panel.Children.Add(okBtn);

                dialog.Content = panel;
                inputBox.Focus();

                if (dialog.ShowDialog() == true)
                {
                    if (_tableModel.RenameColumn(colIndex, inputBox.Text))
                    {
                        RefreshTableView();
                        StatusText.Text = $"Стовпець №{colIndex + 1} перейменовано на «{inputBox.Text.Trim()}».";
                    }
                }
            }
        }


        private void MenuNew_Click(object sender, RoutedEventArgs e)
        {
            _tableModel.CreateEmptyTable();
            RefreshTableView();
            StatusText.Text = "Створено нову порожню таблицю.";
        }

        private void MenuOpen_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openDialog = new OpenFileDialog
            {
                Title = "Відкрити таблицю (Delimited ASCII)",
                Filter = "Текстові таблиці (*.txt;*.tsv)|*.txt;*.tsv|Усі файли (*.*)|*.*"
            };

            if (openDialog.ShowDialog() == true)
            {
                try
                {
                    _tableModel.LoadFromFile(openDialog.FileName);
                    RefreshTableView();
                    StatusText.Text = $"Відкрито файл: {openDialog.FileName}";
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Помилка відкриття файлу:\n{ex.Message}", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void MenuSave_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_tableModel.CurrentFilePath))
            {
                MenuSaveAs_Click(sender, e);
                return;
            }

            try
            {
                MainDataGrid.CommitEdit();
                _tableModel.SaveToFile(_tableModel.CurrentFilePath);
                RefreshTableView();
                StatusText.Text = $"Таблицю записано у {_tableModel.CurrentFilePath}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Помилка запису файлу:\n{ex.Message}", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void MenuSaveAs_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog saveDialog = new SaveFileDialog
            {
                Title = "Зберегти таблицю як (Delimited ASCII)",
                Filter = "Текстовий файл з табуляцією (*.txt)|*.txt|TSV файл (*.tsv)|*.tsv|Усі файли (*.*)|*.*",
                DefaultExt = ".txt",
                FileName = "mytable.txt"
            };

            if (saveDialog.ShowDialog() == true)
            {
                try
                {
                    MainDataGrid.CommitEdit();
                    _tableModel.SaveToFile(saveDialog.FileName);
                    RefreshTableView();
                    StatusText.Text = $"Таблицю записано як: {saveDialog.FileName}";
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Помилка запису файлу:\n{ex.Message}", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void MenuExit_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }


        private void PerformUndo()
        {
            MainDataGrid.CancelEdit();
            if (_tableModel.UndoLastEdit())
            {
                RefreshTableView();
                StatusText.Text = "Останню зміну відмінено (Ctrl + Z).";
            }
        }

        private void MenuUndo_Click(object sender, RoutedEventArgs e)
        {
            PerformUndo();
        }

        private void UndoCommand_Executed(object sender, ExecutedRoutedEventArgs e)
        {
            PerformUndo();
        }

        private void UndoCommand_CanExecute(object sender, CanExecuteRoutedEventArgs e)
        {
            e.CanExecute = _tableModel != null && _tableModel.CanUndo;
        }

        private void MenuAddRow_Click(object sender, RoutedEventArgs e)
        {
            MainDataGrid.CommitEdit();
            _tableModel.AddEmptyRow();
            RefreshTableView();
            StatusText.Text = "Додано новий рядок.";
        }

        private void MenuAddColumn_Click(object sender, RoutedEventArgs e)
        {
            MainDataGrid.CommitEdit();
            _tableModel.AddColumn($"Стовпець {_tableModel.Headers.Length + 1}");
            RefreshTableView();
            StatusText.Text = "Додано новий стовпець.";
        }

        private void MenuDeleteRow_Click(object sender, RoutedEventArgs e)
        {
            int selectedIndex = MainDataGrid.SelectedIndex;
            if (selectedIndex >= 0 && selectedIndex < _tableModel.Rows.Count)
            {
                MainDataGrid.CancelEdit();
                _tableModel.RemoveRow(selectedIndex);
                RefreshTableView();
                StatusText.Text = $"Видалено рядок №{selectedIndex + 1}.";
            }
            else
            {
                MessageBox.Show("Спочатку виберіть рядок у таблиці.", "Увага", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void MenuAbout_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                "Розрахунково-графічна робота з ООП\nВаріант №2: Програма обробки табличних даних\nФормат файлів: Delimited ASCII (роздільник - табуляція)",
                "Про програму",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
    }
}