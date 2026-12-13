
using System;
using System.Globalization;
using System.Windows;

namespace Groom.Pages
{
    public partial class ServiceWindow : Window
    {
        private int? _serviceId;

        public ServiceWindow()
        {
            InitializeComponent();
        }

        public ServiceWindow(Services service)
        {
            InitializeComponent();

            _serviceId = service.ServiceID;
            WindowTitle.Text = "Редактирование услуги";

            ServiceNameInput.Text = service.ServiceName;
            PriceInput.Text = service.Price.ToString(
                CultureInfo.CurrentCulture);
            DurationInput.Text = service.DurationMinutes.ToString();
            DescriptionInput.Text = service.ServiceDescription;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Text = "";

            string name = ServiceNameInput.Text.Trim();
            string description = DescriptionInput.Text.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                ErrorText.Text = "Введите название услуги.";
                return;
            }

            if (!decimal.TryParse(
                PriceInput.Text.Trim(),
                NumberStyles.Number,
                CultureInfo.CurrentCulture,
                out decimal price))
            {
                ErrorText.Text = "Введите корректную цену.";
                return;
            }

            if (price < 0)
            {
                ErrorText.Text = "Цена не может быть отрицательной.";
                return;
            }

            if (!int.TryParse(DurationInput.Text.Trim(), out int duration)
                || duration <= 0)
            {
                ErrorText.Text =
                    "Продолжительность должна быть целым числом больше нуля.";
                return;
            }

            try
            {
                using (var db = new GroomingSalonDBEntities())
                {
                    Services service;

                    if (_serviceId.HasValue)
                    {
                        service = db.Services.Find(_serviceId.Value);

                        if (service == null)
                        {
                            ErrorText.Text = "Услуга не найдена.";
                            return;
                        }
                    }
                    else
                    {
                        service = new Services();
                        db.Services.Add(service);
                    }

                    service.ServiceName = name;
                    service.Price = price;
                    service.DurationMinutes = duration;
                    service.ServiceDescription = description;

                    db.SaveChanges();
                }

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                ErrorText.Text = "Ошибка сохранения: " + ex.Message;
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
