
using System;
using System.Linq;
using System.Windows;

namespace Groom.Pages
{
    public partial class AppointmentServicesWindow : Window
    {
        private readonly int _appointmentId;

        public class ServiceRow
        {
            public int ServiceID { get; set; }
            public string ServiceName { get; set; }
            public int Quantity { get; set; }
            public decimal Price { get; set; }
            public decimal Total { get; set; }
        }

        public AppointmentServicesWindow(int appointmentId)
        {
            InitializeComponent();

            _appointmentId = appointmentId;

            LoadAvailableServices();
            LoadAppointmentServices();
        }

        private void LoadAvailableServices()
        {
            using (var db = new GroomingSalonDBEntities())
            {
                ServiceInput.ItemsSource = db.Services
                    .OrderBy(s => s.ServiceName)
                    .ToList();
            }
        }

        private void LoadAppointmentServices()
        {
            using (var db = new GroomingSalonDBEntities())
            {
                var result = db.AppointmentServices
                    .Where(a => a.AppointmentID == _appointmentId)
                    .ToList()
                    .Select(a => new ServiceRow
                    {
                        ServiceID = a.ServiceID,
                        ServiceName = a.Services.ServiceName,
                        Quantity = a.Quantity,
                        Price = a.PriceAtBooking,
                        Total = a.Quantity * a.PriceAtBooking
                    })
                    .ToList();

                ServicesGrid.ItemsSource = result;

                decimal total = result.Sum(s => s.Total);

                TotalText.Text = "Итого: " +
                    total.ToString("N2") + " руб.";
            }
        }

        private void AddServiceButton_Click(object sender, RoutedEventArgs e)
        {
            if (ServiceInput.SelectedValue == null)
            {
                MessageBox.Show("Выберите услугу!");
                return;
            }

            int quantity;

            if (!int.TryParse(QuantityInput.Text, out quantity) || quantity <= 0)
            {
                MessageBox.Show("Введите корректное количество!");
                QuantityInput.Focus();
                return;
            }

            int serviceId = (int)ServiceInput.SelectedValue;

            try
            {
                using (var db = new GroomingSalonDBEntities())
                {
                    bool alreadyAdded = db.AppointmentServices.Any(a =>
                        a.AppointmentID == _appointmentId &&
                        a.ServiceID == serviceId);

                    if (alreadyAdded)
                    {
                        MessageBox.Show(
                            "Эта услуга уже добавлена в запись.\n" +
                            "Удалите её и добавьте заново, если хотите изменить количество.",
                            "Внимание",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                        return;
                    }

                    var service = db.Services.Find(serviceId);

                    if (service == null)
                    {
                        MessageBox.Show("Услуга не найдена!");
                        return;
                    }

                    AppointmentServices appointmentService =
                        new AppointmentServices();

                    appointmentService.AppointmentID = _appointmentId;
                    appointmentService.ServiceID = serviceId;
                    appointmentService.Quantity = quantity;

                    // Сохраняем цену на момент оформления записи
                    appointmentService.PriceAtBooking = service.Price;

                    db.AppointmentServices.Add(appointmentService);
                    db.SaveChanges();
                }

                LoadAppointmentServices();

                MessageBox.Show("Услуга успешно добавлена!");
            }
            catch (Exception ex)
            {
                string error = ex.Message;

                if (ex.InnerException != null)
                    error += "\n\nПричина: " + ex.InnerException.Message;

                MessageBox.Show(
                    error,
                    "Ошибка добавления услуги",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void DeleteServiceButton_Click(object sender, RoutedEventArgs e)
        {
            ServiceRow selected =
                ServicesGrid.SelectedItem as ServiceRow;

            if (selected == null)
            {
                MessageBox.Show("Выберите услугу для удаления!");
                return;
            }

            if (MessageBox.Show(
                "Удалить услугу «" + selected.ServiceName + "» из записи?",
                "Удаление услуги",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question) != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                using (var db = new GroomingSalonDBEntities())
                {
                    var appointmentService = db.AppointmentServices.Find(
                        _appointmentId,
                        selected.ServiceID);

                    if (appointmentService == null)
                    {
                        MessageBox.Show("Услуга не найдена в записи!");
                        return;
                    }

                    db.AppointmentServices.Remove(appointmentService);
                    db.SaveChanges();
                }

                LoadAppointmentServices();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка удаления услуги: " + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
