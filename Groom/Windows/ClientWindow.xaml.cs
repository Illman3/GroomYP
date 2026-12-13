
using System;
using System.Windows;

namespace Groom.Pages
{
    public partial class ClientWindow : Window
    {
        private int? _clientId;

        // Добавление клиента
        public ClientWindow()
        {
            InitializeComponent();
            WindowTitle.Text = "Добавление клиента";
        }

        // Редактирование клиента
        public ClientWindow(Clients client)
        {
            InitializeComponent();

            _clientId = client.ClientID;
            WindowTitle.Text = "Редактирование клиента";

            FamiliyaInput.Text = client.Familiya;
            NameInput.Text = client.Name;
            OtchestvoInput.Text = client.Otchestvo;
            PhoneInput.Text = client.Phone;
            EmailInput.Text = client.Email;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            // Проверка обязательных полей
            if (string.IsNullOrWhiteSpace(FamiliyaInput.Text))
            {
                ErrorText.Text = "Введите фамилию клиента!";
                FamiliyaInput.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(NameInput.Text))
            {
                ErrorText.Text = "Введите имя клиента!";
                NameInput.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(PhoneInput.Text))
            {
                ErrorText.Text = "Введите номер телефона!";
                PhoneInput.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(EmailInput.Text))
            {
                ErrorText.Text = "Введите электронную почту!";
                EmailInput.Focus();
                return;
            }

            try
            {
                using (var db = new GroomingSalonDBEntities())
                {
                    Clients client;

                    if (_clientId.HasValue)
                    {
                        client = db.Clients.Find(_clientId.Value);

                        if (client == null)
                        {
                            ErrorText.Text = "Клиент не найден!";
                            return;
                        }
                    }
                    else
                    {
                        client = new Clients();
                        db.Clients.Add(client);
                    }

                    client.Familiya = FamiliyaInput.Text.Trim();
                    client.Name = NameInput.Text.Trim();
                    client.Otchestvo = OtchestvoInput.Text.Trim();
                    client.Phone = PhoneInput.Text.Trim();
                    client.Email = EmailInput.Text.Trim();

                    db.SaveChanges();
                }

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                ErrorText.Text = "Ошибка при сохранении клиента: " + ex.Message;
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
