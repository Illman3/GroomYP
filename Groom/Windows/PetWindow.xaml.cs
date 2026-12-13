
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Groom.Pages
{
    public partial class PetWindow : Window
    {
        private readonly int _clientId;
        private int? _petId;

        // Добавление питомца
        public PetWindow(int clientId)
        {
            InitializeComponent();

            _clientId = clientId;
            WindowTitle.Text = "Добавление питомца";

            LoadBreeds();
        }

        // Редактирование питомца
        public PetWindow(int clientId, Pets pet)
        {
            InitializeComponent();

            _clientId = clientId;
            _petId = pet.PetID;

            WindowTitle.Text = "Редактирование питомца";

            LoadBreeds();

            PetNameInput.Text = pet.PetName;
            BreedInput.SelectedValue = pet.BreedID;
            BirthDateInput.SelectedDate = pet.BirthDate;

            GenderInput.SelectedValue = pet.Gender;

            NotesInput.Text = pet.Notes;
        }

        private void LoadBreeds()
        {
            using (var db = new GroomingSalonDBEntities())
            {
                BreedInput.ItemsSource = db.Breeds
                    .OrderBy(b => b.BreedName)
                    .ToList();
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(PetNameInput.Text))
            {
                ErrorText.Text = "Введите кличку питомца!";
                PetNameInput.Focus();
                return;
            }

            if (BreedInput.SelectedValue == null)
            {
                ErrorText.Text = "Выберите породу питомца!";
                BreedInput.Focus();
                return;
            }

            if (BirthDateInput.SelectedDate == null)
            {
                ErrorText.Text = "Укажите дату рождения!";
                BirthDateInput.Focus();
                return;
            }

            if (GenderInput.SelectedValue == null)
            {
                ErrorText.Text = "Выберите пол питомца!";
                GenderInput.Focus();
                return;
            }

            try
            {
                using (var db = new GroomingSalonDBEntities())
                {
                    Pets pet;

                    if (_petId.HasValue)
                    {
                        pet = db.Pets.Find(_petId.Value);

                        if (pet == null)
                        {
                            ErrorText.Text = "Питомец не найден!";
                            return;
                        }
                    }
                    else
                    {
                        pet = new Pets();
                        pet.ClientID = _clientId;
                        db.Pets.Add(pet);
                    }

                    pet.PetName = PetNameInput.Text.Trim();
                    pet.BreedID = (int)BreedInput.SelectedValue;
                    pet.BirthDate = BirthDateInput.SelectedDate.Value;
                    pet.Gender = GenderInput.SelectedValue.ToString();
                    pet.Notes = NotesInput.Text.Trim();

                    db.SaveChanges();
                }

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                string error = ex.Message;

                if (ex.InnerException != null)
                {
                    error += "\n\nПричина: " + ex.InnerException.Message;

                    if (ex.InnerException.InnerException != null)
                    {
                        error += "\n\nПодробности: " +
                                 ex.InnerException.InnerException.Message;
                    }
                }

                MessageBox.Show(
                    error,
                    "Ошибка сохранения питомца",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
