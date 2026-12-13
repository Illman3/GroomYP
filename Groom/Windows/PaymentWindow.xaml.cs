
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Groom.Pages
{
    public partial class PaymentWindow : Window
    {
        private readonly int _appointmentId;

        public PaymentWindow(int appointmentId)
        {
            InitializeComponent();

            _appointmentId = appointmentId;
            AppointmentNumberText.Text = appointmentId.ToString();

            LoadPaymentData();
        }

        // Загрузка суммы и проверка оплаты
        private void LoadPaymentData()
        {
            try
            {
                using (var db = new GroomingSalonDBEntities())
                {
                    bool alreadyPaid = db.Payments
                        .Any(p => p.AppointmentID == _appointmentId);

                    if (alreadyPaid)
                    {
                        ErrorText.Text = "Эта запись уже оплачена.";
                        PayButton.IsEnabled = false;
                        return;
                    }

                    var appointment = db.Appointments.Find(_appointmentId);

                    if (appointment == null)
                    {
                        ErrorText.Text = "Запись не найдена.";
                        PayButton.IsEnabled = false;
                        return;
                    }

                    decimal total = db.AppointmentServices
                        .Where(a => a.AppointmentID == _appointmentId)
                        .Select(a => (decimal?)(a.Quantity * a.PriceAtBooking))
                        .Sum() ?? 0m;

                    if (total <= 0)
                    {
                        ErrorText.Text =
                            "Нельзя оплатить запись без добавленных услуг.";

                        PayButton.IsEnabled = false;
                        return;
                    }

                    TotalText.Text = total.ToString("N2") + " ₽";
                    PaymentMethodInput.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                ErrorText.Text = "Ошибка загрузки: " + GetFullError(ex);
                PayButton.IsEnabled = false;
            }
        }

        // Сохранение оплаты
        private void PayButton_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Text = "";

            if (PaymentMethodInput.SelectedItem == null)
            {
                ErrorText.Text = "Выберите способ оплаты.";
                return;
            }

            string method =
                ((ComboBoxItem)PaymentMethodInput.SelectedItem)
                .Content.ToString();

            try
            {
                using (var db = new GroomingSalonDBEntities())
                {
                    // Повторная проверка, чтобы не допустить двойную оплату
                    bool alreadyPaid = db.Payments
                        .Any(p => p.AppointmentID == _appointmentId);

                    if (alreadyPaid)
                    {
                        ErrorText.Text = "Эта запись уже оплачена.";
                        PayButton.IsEnabled = false;
                        return;
                    }

                    var appointment = db.Appointments.Find(_appointmentId);

                    if (appointment == null)
                    {
                        ErrorText.Text = "Запись не найдена.";
                        return;
                    }

                    decimal total = db.AppointmentServices
                        .Where(a => a.AppointmentID == _appointmentId)
                        .Select(a => (decimal?)(a.Quantity * a.PriceAtBooking))
                        .Sum() ?? 0m;

                    if (total <= 0)
                    {
                        ErrorText.Text =
                            "В записи отсутствуют услуги или сумма равна нулю.";
                        return;
                    }

                    Payments payment = new Payments
                    {
                        AppointmentID = _appointmentId,
                        PaymentDateTime = DateTime.Now,
                        Amount = total,
                        PaymentMethod = method
                    };

                    db.Payments.Add(payment);
                    db.SaveChanges();
                }

                MessageBox.Show(
                    "Оплата успешно сохранена.",
                    "Оплата",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    GetFullError(ex),
                    "Ошибка сохранения оплаты",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Получение текста всех внутренних ошибок
        private string GetFullError(Exception ex)
        {
            string error = ex.Message;

            Exception inner = ex.InnerException;

            while (inner != null)
            {
                error += "\n\nВнутренняя ошибка:\n" + inner.Message;
                inner = inner.InnerException;
            }

            return error;
        }

        // Закрытие окна
        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
