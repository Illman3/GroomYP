using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Groom;

namespace Groom.Pages
{
    public partial class LoginPage : Page
    {
        public LoginPage()
        {
            InitializeComponent();
        }


        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginInput.Text.Trim();
            string password = PasswordInput.Password;

            ErrorText.Text = "";

            if (string.IsNullOrWhiteSpace(login) ||
                string.IsNullOrWhiteSpace(password))
            {
                ErrorText.Text = "Введите логин и пароль.";
                return;
            }

            try
            {
                using (var db = new GroomingSalonDBEntities())
                {
                    var user = db.Users.FirstOrDefault(u =>
                        u.Login == login &&
                        u.Password == password);

                    if (user == null)
                    {
                        ErrorText.Text = "Неверный логин или пароль.";
                        return;
                    }

                    var role = db.Roles.FirstOrDefault(r =>
                        r.RoleID == user.RoleID);

                    if (role == null)
                    {
                        ErrorText.Text = "Для пользователя не назначена роль.";
                        return;
                    }

                    string fullName = user.Familiya + " " + user.Name;

                    if (!string.IsNullOrWhiteSpace(user.Otchestvo))
                        fullName += " " + user.Otchestvo;

                    NavigationService.Navigate(
                        new MainPage(
                            user.UserID,
                            fullName,
                            role.RoleName,
                            user.RoleID
                        )
                    );
                }
            }
            catch (Exception)
            {
                MessageBox.Show(
                    "Ошибка подключения к базе данных.",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }

        private void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new RegistrationPage());
        }
    }
}