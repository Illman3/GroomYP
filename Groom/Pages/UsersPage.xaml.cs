
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Groom.Pages
{
    public partial class UsersPage : Page
    {
        private readonly int _adminUserId;
        private readonly string _fullName;
        private readonly string _roleName;

        // Данные пользователя для отображения в таблице
        private class UserRow
        {
            public int UserID { get; set; }
            public string Familiya { get; set; }
            public string Name { get; set; }
            public string Otchestvo { get; set; }
            public string Login { get; set; }
            public string Phone { get; set; }
            public string RoleName { get; set; }
        }

        // Доступные роли
        private class RoleItem
        {
            public int RoleID { get; set; }
            public string RoleName { get; set; }

            public override string ToString()
            {
                return RoleName;
            }
        }

        // Конструктор страницы
        public UsersPage(int adminUserId, string fullName, string roleName)
        {
            InitializeComponent();

            _adminUserId = adminUserId;
            _fullName = fullName;
            _roleName = roleName;

            RoleComboBox.ItemsSource = new List<RoleItem>
            {
                new RoleItem
                {
                    RoleID = 1,
                    RoleName = "Администратор"
                },
                new RoleItem
                {
                    RoleID = 2,
                    RoleName = "Грумер"
                },
                new RoleItem
                {
                    RoleID = 3,
                    RoleName = "Стажёр"
                }
            };

            LoadUsers();
        }

        // Загрузка пользователей
        private void LoadUsers()
        {
            try
            {
                using (var db = new GroomingSalonDBEntities())
                {
                    var users = (from u in db.Users
                                 join r in db.Roles
                                 on u.RoleID equals r.RoleID
                                 select new UserRow
                                 {
                                     UserID = u.UserID,
                                     Familiya = u.Familiya,
                                     Name = u.Name,
                                     Otchestvo = u.Otchestvo,
                                     Login = u.Login,
                                     Phone = u.Phone,
                                     RoleName = r.RoleName
                                 }).ToList();

                    UsersGrid.ItemsSource = users;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить пользователей:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Выбор пользователя в таблице
        private void UsersGrid_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            var selectedUser = UsersGrid.SelectedItem as UserRow;

            if (selectedUser == null)
            {
                RoleComboBox.SelectedIndex = -1;
                return;
            }

            try
            {
                using (var db = new GroomingSalonDBEntities())
                {
                    var user = db.Users.FirstOrDefault(
                        u => u.UserID == selectedUser.UserID);

                    if (user != null)
                    {
                        RoleComboBox.SelectedValue = user.RoleID;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось получить роль пользователя:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Изменение роли
        private void ChangeRoleButton_Click(
            object sender, RoutedEventArgs e)
        {
            var selectedUser = UsersGrid.SelectedItem as UserRow;
            var selectedRole = RoleComboBox.SelectedItem as RoleItem;

            if (selectedUser == null || selectedRole == null)
            {
                MessageBox.Show(
                    "Выберите пользователя и новую роль.",
                    "Внимание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            // Запрет изменения собственной роли
            if (selectedUser.UserID == _adminUserId)
            {
                MessageBox.Show(
                    "Нельзя изменять собственную роль.",
                    "Внимание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            // Проверка, действительно ли роль меняется
            var currentRole = RoleComboBox.SelectedValue;

            var result = MessageBox.Show(
                "Изменить роль пользователя " +
                selectedUser.Familiya + " " + selectedUser.Name +
                " на «" + selectedRole.RoleName + "»?",
                "Подтверждение изменения",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                using (var db = new GroomingSalonDBEntities())
                {
                    var user = db.Users.FirstOrDefault(
                        u => u.UserID == selectedUser.UserID);

                    if (user == null)
                    {
                        MessageBox.Show("Пользователь не найден.");
                        LoadUsers();
                        return;
                    }

                    user.RoleID = selectedRole.RoleID;

                    db.SaveChanges();
                }

                MessageBox.Show(
                    "Роль пользователя успешно изменена!",
                    "Готово",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                LoadUsers();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка при изменении роли:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Возврат на главную страницу
        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(
                new MainPage(
                    _adminUserId,
                    _fullName,
                    _roleName,
                    1));
        }
    }
}
