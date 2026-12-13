
using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Microsoft.Win32;
using ClosedXML.Excel;

namespace Groom.Pages
{
    public partial class ReportsPage : Page
    {
        private readonly int _userId;
        private readonly string _fullName;
        private readonly string _roleName;
        private readonly int _roleId;

        private decimal _lastRevenue;
        private int _lastAppointmentsCount;

        public ReportsPage(
            int userId,
            string fullName,
            string roleName,
            int roleId)
        {
            InitializeComponent();

            _userId = userId;
            _fullName = fullName;
            _roleName = roleName;
            _roleId = roleId;

            if (_roleId != 1)
            {
                MessageBox.Show(
                    "Отчёты доступны только администратору.");

                NavigationService?.Navigate(
                    new MainPage(
                        _userId,
                        _fullName,
                        _roleName,
                        _roleId));

                return;
            }

            StartDatePicker.SelectedDate =
                new DateTime(DateTime.Today.Year,
                             DateTime.Today.Month, 1);

            EndDatePicker.SelectedDate = DateTime.Today;

            LoadReports();
        }


        private bool LoadReports()
        {
            if (StartDatePicker.SelectedDate == null ||
                EndDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Выберите период отчёта.");
                return false;
            }

            DateTime startDate =
                StartDatePicker.SelectedDate.Value.Date;

            DateTime endDate =
                EndDatePicker.SelectedDate.Value.Date;

            if (startDate > endDate)
            {
                MessageBox.Show(
                    "Начальная дата не может быть позже конечной.");
                return false;
            }

            // Вычисляем заранее, вне LINQ-запросов
            DateTime endDateExclusive = endDate.AddDays(1);

            try
            {
                using (var db = new GroomingSalonDBEntities())
                {
                    // Общая выручка по платежам
                    _lastRevenue = db.Payments
                        .Where(p =>
                            p.PaymentDateTime >= startDate &&
                            p.PaymentDateTime < endDateExclusive)
                        .Select(p => (decimal?)p.Amount)
                        .Sum() ?? 0m;

                    RevenueText.Text =
                        _lastRevenue.ToString("N2") + " ₽";

                    // Количество записей
                    _lastAppointmentsCount =
                        db.Appointments.Count(a =>
                            a.AppointmentDateTime >= startDate &&
                            a.AppointmentDateTime < endDateExclusive);

                    AppointmentsText.Text =
                        _lastAppointmentsCount.ToString();

                    // Популярность услуг
                    ServicesGrid.ItemsSource =
                        db.AppointmentServices
                            .Where(a =>
                                a.Appointments.AppointmentDateTime >= startDate &&
                                a.Appointments.AppointmentDateTime < endDateExclusive &&
                                a.Appointments.StatusID != 4)
                            .GroupBy(a => new
                            {
                                a.ServiceID,
                                a.Services.ServiceName
                            })
                            .Select(g => new
                            {
                                ServiceName = g.Key.ServiceName,
                                Quantity = g.Sum(a => a.Quantity),
                                Revenue = g.Sum(a =>
                                    a.Quantity * a.PriceAtBooking)
                            })
                            .OrderByDescending(g => g.Quantity)
                            .ToList();

                    // Статистика по грумерам
                    GroomersGrid.ItemsSource =
                        db.Appointments
                            .Where(a =>
                                a.AppointmentDateTime >= startDate &&
                                a.AppointmentDateTime < endDateExclusive &&
                                a.Users.RoleID == 2)
                            .GroupBy(a => new
                            {
                                a.UserID,
                                a.Users.Familiya,
                                a.Users.Name
                            })
                            .Select(g => new
                            {
                                GroomerName =
                                    g.Key.Familiya + " " + g.Key.Name,

                                TotalCount = g.Count(),

                                CompletedCount =
                                    g.Count(a => a.StatusID == 3),

                                InProgressCount =
                                    g.Count(a => a.StatusID == 2),

                                CancelledCount =
                                    g.Count(a => a.StatusID == 4)
                            })
                            .OrderBy(g => g.GroomerName)
                            .ToList();
                }

                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки отчётов:\n" + GetFullError(ex));

                return false;
            }
        }


        private void RefreshButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            LoadReports();
        }

        private void ExportExcelButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (!LoadReports())
                return;

            SaveFileDialog dialog = new SaveFileDialog
            {
                Filter = "Файл Excel (*.xlsx)|*.xlsx",
                FileName = "Отчёт_груминг-салона.xlsx"
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                using (var workbook = new XLWorkbook())
                {
                    var sheet = workbook.Worksheets.Add("Отчёт");

                    int row = 1;

                    // Заголовок
                    sheet.Cell(row, 1).Value =
                        "ОТЧЁТЫ ГРУМИНГ-САЛОНА";

                    sheet.Range(row, 1, row, 5).Merge();
                    sheet.Cell(row, 1).Style.Font.Bold = true;
                    sheet.Cell(row, 1).Style.Font.FontSize = 16;

                    row += 2;

                    // Период
                    sheet.Cell(row, 1).Value = "Период:";
                    sheet.Cell(row, 2).Value =
                        StartDatePicker.SelectedDate.Value.ToString("dd.MM.yyyy") +
                        " — " +
                        EndDatePicker.SelectedDate.Value.ToString("dd.MM.yyyy");

                    row += 2;

                    // Общая статистика
                    StyleSection(sheet, row, "ОБЩАЯ СТАТИСТИКА");
                    row++;

                    sheet.Cell(row, 1).Value = "Показатель";
                    sheet.Cell(row, 2).Value = "Значение";
                    StyleHeader(sheet, row, 1, 2);

                    row++;

                    sheet.Cell(row, 1).Value = "Общая выручка";
                    sheet.Cell(row, 2).Value = _lastRevenue;
                    sheet.Cell(row, 2).Style.NumberFormat.Format =
                        "#,##0.00 \"₽\"";

                    row++;

                    sheet.Cell(row, 1).Value = "Количество записей";
                    sheet.Cell(row, 2).Value =
                        _lastAppointmentsCount;

                    row += 2;

                    // Популярность услуг
                    StyleSection(sheet, row, "ПОПУЛЯРНОСТЬ УСЛУГ");
                    row++;

                    AddGridToExcel(
                        sheet,
                        ServicesGrid,
                        ref row);

                    row += 2;

                    // Работа грумеров
                    StyleSection(sheet, row, "РАБОТА ГРУМЕРОВ");
                    row++;

                    AddGridToExcel(
                        sheet,
                        GroomersGrid,
                        ref row);

                    // Оформление листа
                    sheet.Columns().AdjustToContents();

                    sheet.PageSetup.PageOrientation =
                        XLPageOrientation.Landscape;

                    sheet.SheetView.FreezeRows(2);

                    workbook.SaveAs(dialog.FileName);
                }

                MessageBox.Show(
                    "Отчёт успешно экспортирован в Excel.");
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка экспорта:\n" + GetFullError(ex));
            }
        }

        private void AddGridToExcel(
            IXLWorksheet sheet,
            DataGrid grid,
            ref int row)
        {
            var columns = grid.Columns
                .OfType<DataGridTextColumn>()
                .ToList();

            // Заголовки столбцов
            for (int i = 0; i < columns.Count; i++)
            {
                sheet.Cell(row, i + 1).Value =
                    columns[i].Header?.ToString() ?? "";
            }

            StyleHeader(sheet, row, 1, columns.Count);

            row++;

            // Данные
            foreach (var item in grid.Items)
            {
                if (item == CollectionView.NewItemPlaceholder)
                    continue;

                for (int i = 0; i < columns.Count; i++)
                {
                    Binding binding =
                        columns[i].Binding as Binding;

                    if (binding == null ||
                        string.IsNullOrEmpty(binding.Path?.Path))
                        continue;

                    PropertyInfo property =
                        item.GetType().GetProperty(binding.Path.Path);

                    if (property == null)
                        continue;

                    object value = property.GetValue(item);

                    var cell = sheet.Cell(row, i + 1);

                    if (value == null)
                    {
                        cell.Value = "";
                    }
                    else if (value is decimal decimalValue)
                    {
                        cell.Value = decimalValue;

                        if (columns[i].Header?.ToString() == "Revenue")
                        {
                            cell.Style.NumberFormat.Format =
                                "#,##0.00 \"₽\"";
                        }
                    }
                    else if (value is int intValue)
                    {
                        cell.Value = intValue;
                    }
                    else if (value is double doubleValue)
                    {
                        cell.Value = doubleValue;
                    }
                    else if (value is DateTime dateValue)
                    {
                        cell.Value = dateValue;
                        cell.Style.DateFormat.Format = "dd.MM.yyyy";
                    }
                    else
                    {
                        cell.Value = value.ToString();
                    }
                }

                row++;
            }

            if (columns.Count > 0)
            {
                var range = sheet.Range(
                    row - grid.Items.Count,
                    1,
                    row - 1,
                    columns.Count);

                range.Style.Border.OutsideBorder =
                    XLBorderStyleValues.Thin;

                range.Style.Border.InsideBorder =
                    XLBorderStyleValues.Thin;

                range.Style.Alignment.Vertical =
                    XLAlignmentVerticalValues.Center;
            }
        }

        private void StyleSection(
            IXLWorksheet sheet,
            int row,
            string text)
        {
            sheet.Cell(row, 1).Value = text;
            sheet.Cell(row, 1).Style.Font.Bold = true;
            sheet.Cell(row, 1).Style.Font.FontSize = 12;
            sheet.Cell(row, 1).Style.Border.BottomBorder =
                XLBorderStyleValues.Thin;
        }

        private void StyleHeader(
            IXLWorksheet sheet,
            int row,
            int firstColumn,
            int lastColumn)
        {
            var range = sheet.Range(
                row,
                firstColumn,
                row,
                lastColumn);

            range.Style.Font.Bold = true;
            range.Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Center;

            range.Style.Border.OutsideBorder =
                XLBorderStyleValues.Thin;

            range.Style.Border.InsideBorder =
                XLBorderStyleValues.Thin;
        }

        private string GetFullError(Exception ex)
        {
            string message = ex.Message;

            while (ex.InnerException != null)
            {
                ex = ex.InnerException;
                message += "\n" + ex.Message;
            }

            return message;
        }

        private void BackButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            NavigationService?.Navigate(
                new MainPage(
                    _userId,
                    _fullName,
                    _roleName,
                    _roleId));
        }
    }
}
