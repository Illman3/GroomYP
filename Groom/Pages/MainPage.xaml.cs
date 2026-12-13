
using System.Windows;
using System.Windows.Controls;

namespace Groom.Pages
{
    public partial class MainPage : Page
    {
        private readonly int _userId;
        private readonly int _roleId;

        public MainPage(int userId, string fullName, string roleName, int roleId)
        {
            InitializeComponent();

            _userId = userId;
            _roleId = roleId;

            UserNameText.Text = fullName;
            UserRoleText.Text = roleName;

            // Управление пользователями доступно только администратору
            UsersButton.Visibility = _roleId == 1
                ? Visibility.Visible
                : Visibility.Collapsed;

            if (_roleId == 3)
            {
                ClientsButton.IsEnabled = false;
                ServicesButton.IsEnabled = false;
                ReportsButton.IsEnabled = false;
            }

            if (_roleId == 2)
            {
                ServicesButton.IsEnabled = false;
                ReportsButton.IsEnabled = false;
            }
        }

        private void ShowSection(string title, string description)
        {
            PageTitle.Text = title;
            PageDescription.Text = description;
        }

        private void HomeButton_Click(object sender, RoutedEventArgs e)
        {
            ShowSection("Главная", "Панель управления груминг-салоном");
        }

        private void ClientsButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(
                new ClientsPage(_userId, UserNameText.Text,
                UserRoleText.Text, _roleId));
        }

        private void AppointmentsButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(
                new AppointmentsPage(
                    _userId,
                    UserNameText.Text,
                    UserRoleText.Text,
                    _roleId));
        }

        private void ServicesButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(
                new ServicesPage(
                    _userId,
                    UserNameText.Text,
                    UserRoleText.Text,
                    _roleId));
        }

        private void ReportsButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(
                new ReportsPage(
                    _userId,
                    UserNameText.Text,
                    UserRoleText.Text,
                    _roleId));
        }

        private void UsersButton_Click(object sender, RoutedEventArgs e)
        {
            if (_roleId != 1)
            {
                MessageBox.Show(
                    "У вас нет доступа к управлению пользователями.",
                    "Доступ запрещён",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            NavigationService.Navigate(
                new UsersPage(
                    _userId,
                    UserNameText.Text,
                    UserRoleText.Text));
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new LoginPage());
        }
    }
}
