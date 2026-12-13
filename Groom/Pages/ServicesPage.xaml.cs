
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Groom.Pages
{
    public partial class ServicesPage : Page
    {
        private readonly int _userId;
        private readonly string _fullName;
        private readonly string _roleName;
        private readonly int _roleId;

        public ServicesPage(int userId, string fullName, string roleName, int roleId)
        {
            InitializeComponent();

            _userId = userId;
            _fullName = fullName;
            _roleName = roleName;
            _roleId = roleId;

            LoadServices();
        }

        private void LoadServices(string search = "")
        {
            using (var db = new GroomingSalonDBEntities())
            {
                var query = db.Services.AsQueryable();

                if (!string.IsNullOrWhiteSpace(search))
                {
                    query = query.Where(s =>
                        s.ServiceName.Contains(search));
                }

                var services = query
                    .OrderBy(s => s.ServiceName)
                    .Select(s => new
                    {
                        s.ServiceID,
                        s.ServiceName,
                        s.Price,
                        s.DurationMinutes,
                        s.ServiceDescription
                    })
                    .ToList();

                ServicesGrid.ItemsSource = services;
                CountText.Text = "Количество услуг: " + services.Count;
            }
        }

        private void SearchInput_TextChanged(object sender, TextChangedEventArgs e)
        {
            LoadServices(SearchInput.Text.Trim());
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            var window = new ServiceWindow();
            window.Owner = Window.GetWindow(this);

            if (window.ShowDialog() == true)
                LoadServices(SearchInput.Text.Trim());
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            if (ServicesGrid.SelectedItem == null)
            {
                MessageBox.Show("Выберите услугу для изменения.");
                return;
            }

            int serviceId =
                (int)((dynamic)ServicesGrid.SelectedItem).ServiceID;

            using (var db = new GroomingSalonDBEntities())
            {
                var service = db.Services.Find(serviceId);

                if (service == null)
                {
                    MessageBox.Show("Услуга не найдена.");
                    return;
                }

                var window = new ServiceWindow(service);
                window.Owner = Window.GetWindow(this);

                if (window.ShowDialog() == true)
                    LoadServices(SearchInput.Text.Trim());
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (ServicesGrid.SelectedItem == null)
            {
                MessageBox.Show("Выберите услугу для удаления.");
                return;
            }

            int serviceId =
                (int)((dynamic)ServicesGrid.SelectedItem).ServiceID;

            if (MessageBox.Show(
                "Вы действительно хотите удалить выбранную услугу?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            using (var db = new GroomingSalonDBEntities())
            {
                bool isUsed = db.AppointmentServices
                    .Any(a => a.ServiceID == serviceId);

                if (isUsed)
                {
                    MessageBox.Show(
                        "Нельзя удалить услугу, которая уже добавлена в записи. " +
                        "Она сохранена в истории посещений.",
                        "Удаление невозможно",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                var service = db.Services.Find(serviceId);

                if (service != null)
                {
                    db.Services.Remove(service);
                    db.SaveChanges();
                }
            }

            LoadServices(SearchInput.Text.Trim());

            MessageBox.Show("Услуга удалена.");
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(
                new MainPage(_userId, _fullName, _roleName, _roleId));
        }
    }
}
