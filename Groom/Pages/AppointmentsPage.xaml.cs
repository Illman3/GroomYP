
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Groom.Pages
{
    public partial class AppointmentsPage : Page
    {
        private readonly int _userId;
        private readonly string _fullName;
        private readonly string _roleName;
        private readonly int _roleId;

        public AppointmentsPage(int userId, string fullName,
                                string roleName, int roleId)
        {
            InitializeComponent();

            _userId = userId;
            _fullName = fullName;
            _roleName = roleName;
            _roleId = roleId;

            LoadStatuses();
            LoadAppointments();
        }

        private void LoadStatuses()
        {
            using (var db = new GroomingSalonDBEntities())
            {
                var statuses = db.AppointmentStatuses
                    .OrderBy(s => s.StatusName)
                    .Select(s => s.StatusName)
                    .ToList();

                statuses.Insert(0, "Все статусы");

                StatusFilter.ItemsSource = statuses;
                StatusFilter.SelectedIndex = 0;
            }
        }

        private void LoadAppointments()
        {
            using (var db = new GroomingSalonDBEntities())
            {
                var query = db.Appointments.AsQueryable();

                if (_roleId == 2 || _roleId == 3)
                {
                    query = query.Where(a => a.UserID == _userId);
                }

                if (StatusFilter.SelectedIndex > 0)
                {
                    string status = StatusFilter.SelectedItem.ToString();

                    query = query.Where(a =>
                        a.AppointmentStatuses.StatusName == status);
                }

                string search = SearchInput.Text.Trim().ToLower();

                if (!string.IsNullOrWhiteSpace(search))
                {
                    query = query.Where(a =>
                        a.Pets.PetName.ToLower().Contains(search) ||
                        a.Users.Familiya.ToLower().Contains(search) ||
                        a.Users.Name.ToLower().Contains(search));
                }

                var result = query
                    .OrderByDescending(a => a.AppointmentDateTime)
                    .ToList()
                    .Select(a => new
                    {
                        a.AppointmentID,
                        PetName = a.Pets.PetName,
                        GroomerName = a.Users.Familiya + " " + a.Users.Name,
                        a.AppointmentDateTime,
                        StatusName = a.AppointmentStatuses.StatusName,
                        a.Comment
                    })
                    .ToList();

                AppointmentsGrid.ItemsSource = result;
            }
        }

        private void SearchInput_TextChanged(object sender, TextChangedEventArgs e)
        {
            LoadAppointments();
        }

        private void StatusFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (StatusFilter.SelectedItem != null)
                LoadAppointments();
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(
                new MainPage(_userId, _fullName, _roleName, _roleId));
        }


        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            AppointmentWindow window = new AppointmentWindow();

            if (window.ShowDialog() == true)
            {
                LoadAppointments();
            }
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            if (AppointmentsGrid.SelectedItem == null)
            {
                MessageBox.Show("Выберите запись для редактирования!");
                return;
            }

            int appointmentId =
                (int)((dynamic)AppointmentsGrid.SelectedItem).AppointmentID;

            using (var db = new GroomingSalonDBEntities())
            {
                Appointments appointment = db.Appointments.Find(appointmentId);

                if (appointment == null)
                {
                    MessageBox.Show("Запись не найдена!");
                    LoadAppointments();
                    return;
                }

                AppointmentWindow window = new AppointmentWindow(appointment);

                if (window.ShowDialog() == true)
                {
                    LoadAppointments();
                }
            }
        }



        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (AppointmentsGrid.SelectedItem == null)
            {
                MessageBox.Show(
                    "Выберите запись для удаления!",
                    "Внимание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            int appointmentId =
                (int)((dynamic)AppointmentsGrid.SelectedItem).AppointmentID;

            MessageBoxResult result = MessageBox.Show(
                "Вы действительно хотите удалить эту запись?\n\n" +
                "Связанные услуги записи также будут удалены.",
                "Удаление записи",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                using (var db = new GroomingSalonDBEntities())
                {
                    Appointments appointment =
                        db.Appointments.Find(appointmentId);

                    if (appointment == null)
                    {
                        MessageBox.Show("Запись не найдена!");
                        LoadAppointments();
                        return;
                    }

                    bool hasPayments = db.Payments
                        .Any(p => p.AppointmentID == appointmentId);

                    if (hasPayments)
                    {
                        MessageBox.Show(
                            "Нельзя удалить запись, по которой уже есть оплата.\n\n" +
                            "Это необходимо для сохранения финансовой истории.",
                            "Удаление невозможно",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                        return;
                    }

                    db.Appointments.Remove(appointment);
                    db.SaveChanges();
                }

                LoadAppointments();

                MessageBox.Show(
                    "Запись успешно удалена!",
                    "Готово",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                string error = ex.Message;

                if (ex.InnerException != null)
                    error += "\n\nПричина: " + ex.InnerException.Message;

                MessageBox.Show(
                    "Ошибка при удалении записи:\n" + error,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void ServicesButton_Click(object sender, RoutedEventArgs e)
        {
            if (AppointmentsGrid.SelectedItem == null)
            {
                MessageBox.Show("Сначала выберите запись!");
                return;
            }

            int appointmentId =
                (int)((dynamic)AppointmentsGrid.SelectedItem).AppointmentID;

            AppointmentServicesWindow window =
                new AppointmentServicesWindow(appointmentId);

            window.ShowDialog();
        }

        private void PayButton_Click(object sender, RoutedEventArgs e)
        {
            if (AppointmentsGrid.SelectedItem == null)
            {
                MessageBox.Show("Сначала выберите запись.");
                return;
            }

            if (_roleId == 3)
            {
                MessageBox.Show("Стажёр не может принимать оплату.");
                return;
            }

            try
            {
                int appointmentId =
                    (int)((dynamic)AppointmentsGrid.SelectedItem).AppointmentID;

                var window = new PaymentWindow(appointmentId);
                window.Owner = Window.GetWindow(this);

                if (window.ShowDialog() == true)
                    LoadAppointments();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось открыть окно оплаты: " + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
    }
}
