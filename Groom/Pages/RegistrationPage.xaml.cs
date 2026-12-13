
using System;
using System.Linq;
using System.Net.Mail;
using System.Windows;
using System.Windows.Controls;

namespace Groom.Pages
{
    public partial class RegistrationPage : Page
    {
        public RegistrationPage()
        {
            InitializeComponent();
        }

        private void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            string familiya = FamiliyaTextBox.Text.Trim();
            string name = NameTextBox.Text.Trim();
            string otchestvo = OtchestvoTextBox.Text.Trim();
            string phone = PhoneTextBox.Text.Trim();
            string email = EmailTextBox.Text.Trim();
            string login = LoginTextBox.Text.Trim();
            string password = PasswordBox.Password;
            string confirmPassword = ConfirmPasswordBox.Password;

            // Проверка обязательных полей
            if (string.IsNullOrWhiteSpace(familiya) ||
                string.IsNullOrWhiteSpace(name) ||
                string.IsNullOrWhiteSpace(login) ||
                string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show(
                    "Заполните фамилию, имя, логин и пароль.",
                    "Проверка данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            // Проверка длины пароля
            if (password.Length < 6)
            {
                MessageBox.Show(
                    "Пароль должен содержать не менее 6 символов.",
                    "Проверка пароля",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            // Проверка совпадения паролей
            if (password != confirmPassword)
            {
                MessageBox.Show(
                    "Введённые пароли не совпадают.",
                    "Проверка пароля",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            // Проверка электронной почты
            if (!string.IsNullOrWhiteSpace(email))
            {
                try
                {
                    MailAddress mailAddress = new MailAddress(email);

                    if (mailAddress.Address != email)
                    {
                        throw new FormatException();
                    }
                }
                catch
                {
                    MessageBox.Show(
                        "Введите корректный адрес электронной почты.",
                        "Проверка данных",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    return;
                }
            }

            try
            {
                using (var db = new GroomingSalonDBEntities())
                {
                    // Проверка уникальности логина
                    bool loginExists = db.Users.Any(u => u.Login == login);

                    if (loginExists)
                    {
                        MessageBox.Show(
                            "Пользователь с таким логином уже существует.",
                            "Регистрация",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);

                        return;
                    }

                    // Создание нового пользователя
                    var newUser = new Users
                    {
                        RoleID = 3,
                        Familiya = familiya,
                        Name = name,
                        Otchestvo = string.IsNullOrWhiteSpace(otchestvo)
                            ? null : otchestvo,
                        Login = login,
                        Password = password,
                        Phone = string.IsNullOrWhiteSpace(phone)
                            ? null : phone,
                        Email = string.IsNullOrWhiteSpace(email)
                            ? null : email
                    };

                    db.Users.Add(newUser);
                    db.SaveChanges();
                }

                MessageBox.Show(
                    "Регистрация успешно завершена! Теперь вы можете войти в систему.",
                    "Регистрация",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                NavigationService?.Navigate(new LoginPage());
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось зарегистрировать пользователя.\n\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new LoginPage());
        }
    }
}
