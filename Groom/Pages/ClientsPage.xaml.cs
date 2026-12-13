
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Groom.Pages
{
    public partial class ClientsPage : Page
    {
        private readonly int _userId;
        private readonly string _fullName;
        private readonly string _roleName;
        private readonly int _roleId;

        private int? _selectedClientId;
        private int? _selectedPetId;

        public ClientsPage(int userId, string fullName, string roleName, int roleId)
        {
            InitializeComponent();

            _userId = userId;
            _fullName = fullName;
            _roleName = roleName;
            _roleId = roleId;

            LoadClients();
        }

        // Загрузка клиентов
        private void LoadClients(string search = "")
        {
            try
            {
                using (var db = new GroomingSalonDBEntities())
                {
                    var clients = db.Clients.AsQueryable();

                    if (!string.IsNullOrWhiteSpace(search))
                    {
                        clients = clients.Where(c =>
                            c.Familiya.Contains(search) ||
                            c.Name.Contains(search) ||
                            c.Phone.Contains(search));
                    }

                    ClientsGrid.ItemsSource = clients
                        .OrderBy(c => c.Familiya)
                        .ToList();
                }

                PetsGrid.ItemsSource = null;
                _selectedClientId = null;
                _selectedPetId = null;
                SelectedClientText.Text = "Выберите клиента";
            }
            catch (Exception)
            {
                MessageBox.Show("Не удалось загрузить клиентов.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Поиск клиентов
        private void SearchClientInput_TextChanged(
            object sender, TextChangedEventArgs e)
        {
            LoadClients(SearchClientInput.Text.Trim());
        }

        // Выбор клиента
        private void ClientsGrid_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            var client = ClientsGrid.SelectedItem as Clients;

            if (client == null)
                return;

            _selectedClientId = client.ClientID;
            _selectedPetId = null;

            SelectedClientText.Text =
                client.Familiya + " " + client.Name;

            LoadPets(client.ClientID);
        }

        // Загрузка питомцев
        private void LoadPets(int clientId)
        {
            try
            {
                using (var db = new GroomingSalonDBEntities())
                {
                    PetsGrid.ItemsSource = db.Pets
                        .Where(p => p.ClientID == clientId)
                        .OrderBy(p => p.PetName)
                        .ToList();
                }
            }
            catch (Exception)
            {
                MessageBox.Show("Не удалось загрузить питомцев.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Добавление клиента

        private void AddClientButton_Click(object sender, RoutedEventArgs e)
        {
            var window = new ClientWindow();

            if (window.ShowDialog() == true)
            {
                LoadClients(SearchClientInput.Text.Trim());
            }
        }

        private void EditClientButton_Click(object sender, RoutedEventArgs e)
        {
            var client = ClientsGrid.SelectedItem as Clients;

            if (client == null)
            {
                MessageBox.Show("Выберите клиента.");
                return;
            }

            var window = new ClientWindow(client);

            if (window.ShowDialog() == true)
            {
                LoadClients(SearchClientInput.Text.Trim());
            }
        }


        private void DeleteClientButton_Click(object sender, RoutedEventArgs e)
        {
            if (ClientsGrid.SelectedItem == null)
            {
                MessageBox.Show("Сначала выберите клиента!",
                    "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Clients selectedClient = ClientsGrid.SelectedItem as Clients;

            MessageBoxResult result = MessageBox.Show(
                "Вы действительно хотите удалить клиента " +
                selectedClient.Familiya + " " + selectedClient.Name +
                "?\n\nВсе его питомцы также будут удалены.",
                "Удаление клиента",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                using (var db = new GroomingSalonDBEntities())
                {
                    Clients client = db.Clients.Find(selectedClient.ClientID);

                    if (client == null)
                    {
                        MessageBox.Show("Клиент не найден!");
                        return;
                    }

                    // Получаем идентификаторы питомцев клиента
                    var petIds = db.Pets
                        .Where(p => p.ClientID == client.ClientID)
                        .Select(p => p.PetID)
                        .ToList();

                    // Проверяем, есть ли записи на груминг
                    bool hasAppointments = db.Appointments
                        .Any(a => petIds.Contains(a.PetID));

                    if (hasAppointments)
                    {
                        MessageBox.Show(
                            "Нельзя удалить клиента, потому что у его питомцев есть записи на груминг.\n\n" +
                            "Удаление запрещено для сохранения истории посещений и оплат.",
                            "Удаление невозможно",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                        return;
                    }

                    // Удаляем клиента.
                    // Питомцы удалятся автоматически через ON DELETE CASCADE.
                    db.Clients.Remove(client);
                    db.SaveChanges();
                }

                _selectedClientId = null;
                _selectedPetId = null;

                PetsGrid.ItemsSource = null;

                LoadClients();

                MessageBox.Show("Клиент и его питомцы успешно удалены!",
                    "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка при удалении клиента:\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }



        // Добавление питомца

        private void AddPetButton_Click(object sender, RoutedEventArgs e)
        {
            if (!_selectedClientId.HasValue)
            {
                MessageBox.Show("Сначала выберите клиента!");
                return;
            }

            PetWindow window = new PetWindow(_selectedClientId.Value);

            if (window.ShowDialog() == true)
            {
                LoadPets(_selectedClientId.Value);
            }
        }

        private void EditPetButton_Click(object sender, RoutedEventArgs e)
        {
            if (PetsGrid.SelectedItem == null)
            {
                MessageBox.Show("Выберите питомца!");
                return;
            }

            Pets pet = PetsGrid.SelectedItem as Pets;

            PetWindow window = new PetWindow(_selectedClientId.Value, pet);

            if (window.ShowDialog() == true)
            {
                LoadPets(_selectedClientId.Value);
            }
        }

        // Удаление питомца

        private void DeletePetButton_Click(object sender, RoutedEventArgs e)
        {
            if (PetsGrid.SelectedItem == null)
            {
                MessageBox.Show("Сначала выберите питомца!",
                    "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Pets selectedPet = PetsGrid.SelectedItem as Pets;

            MessageBoxResult result = MessageBox.Show(
                "Вы действительно хотите удалить питомца " +
                selectedPet.PetName + "?",
                "Удаление питомца",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                using (var db = new GroomingSalonDBEntities())
                {
                    Pets pet = db.Pets.Find(selectedPet.PetID);

                    if (pet == null)
                    {
                        MessageBox.Show("Питомец не найден!");
                        return;
                    }

                    bool hasAppointments = db.Appointments
                        .Any(a => a.PetID == pet.PetID);

                    if (hasAppointments)
                    {
                        MessageBox.Show(
                            "Нельзя удалить питомца, потому что у него есть записи на груминг.\n\n" +
                            "Это необходимо для сохранения истории посещений и оплат.",
                            "Удаление невозможно",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                        return;
                    }

                    db.Pets.Remove(pet);
                    db.SaveChanges();
                }

                LoadPets(_selectedClientId.Value);

                MessageBox.Show("Питомец успешно удалён!",
                    "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка при удалении питомца:\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }


        // Возврат на главную
        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(
                new MainPage(_userId, _fullName, _roleName, _roleId));
        }
    }
}
