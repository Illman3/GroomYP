
using System;
using System.Linq;
using System.Windows;
using System.Globalization;

namespace Groom.Pages
{
    public partial class AppointmentWindow : Window
    {
        private int? _appointmentId;

        public AppointmentWindow()
        {
            InitializeComponent();

            WindowTitle.Text = "Добавление записи";
            LoadData();

            DateInput.SelectedDate = DateTime.Today;
            TimeInput.Text = "10:00";
        }

        public AppointmentWindow(Appointments appointment)
        {
            InitializeComponent();

            _appointmentId = appointment.AppointmentID;

            WindowTitle.Text = "Редактирование записи";

            LoadData();

            PetInput.SelectedValue = appointment.PetID;
            GroomerInput.SelectedValue = appointment.UserID;
            StatusInput.SelectedValue = appointment.StatusID;

            DateInput.SelectedDate = appointment.AppointmentDateTime.Date;

            TimeInput.Text = appointment.AppointmentDateTime.ToString("HH:mm");

            CommentInput.Text = appointment.Comment;
        }

        private void LoadData()
        {
            using (var db = new GroomingSalonDBEntities())
            {
                PetInput.ItemsSource = db.Pets
                    .OrderBy(p => p.PetName)
                    .ToList()
                    .Select(p => new
                    {
                        p.PetID,
                        DisplayName = p.PetName
                    })
                    .ToList();

                GroomerInput.ItemsSource = db.Users
                    .Where(u => u.RoleID == 2)
                    .OrderBy(u => u.Familiya)
                    .ToList()
                    .Select(u => new
                    {
                        u.UserID,
                        DisplayName = u.Familiya + " " + u.Name
                    })
                    .ToList();

                StatusInput.ItemsSource = db.AppointmentStatuses
                    .OrderBy(s => s.StatusName)
                    .ToList();
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (PetInput.SelectedValue == null)
            {
                ErrorText.Text = "Выберите питомца!";
                return;
            }

            if (GroomerInput.SelectedValue == null)
            {
                ErrorText.Text = "Выберите грумера!";
                return;
            }

            if (DateInput.SelectedDate == null)
            {
                ErrorText.Text = "Выберите дату записи!";
                return;
            }

            TimeSpan time;

            if (!TimeSpan.TryParseExact(
                TimeInput.Text.Trim(),
                @"hh\:mm",
                CultureInfo.InvariantCulture,
                out time))
            {
                ErrorText.Text = "Введите время в формате ЧЧ:ММ, например 14:30!";
                TimeInput.Focus();
                return;
            }

            if (time >= TimeSpan.FromDays(1))
            {
                ErrorText.Text = "Укажите корректное время!";
                return;
            }

            if (StatusInput.SelectedValue == null)
            {
                ErrorText.Text = "Выберите статус записи!";
                return;
            }

            DateTime appointmentDateTime =
                DateInput.SelectedDate.Value.Date.Add(time);

            if (appointmentDateTime < DateTime.Now)
            {
                ErrorText.Text = "Нельзя создать запись на прошедшую дату!";
                return;
            }

            try
            {
                using (var db = new GroomingSalonDBEntities())
                {
                    Appointments appointment;

                    if (_appointmentId.HasValue)
                    {
                        appointment = db.Appointments.Find(_appointmentId.Value);

                        if (appointment == null)
                        {
                            ErrorText.Text = "Запись не найдена!";
                            return;
                        }
                    }
                    else
                    {
                        appointment = new Appointments();
                        db.Appointments.Add(appointment);
                    }

                    appointment.PetID = (int)PetInput.SelectedValue;
                    appointment.UserID = (int)GroomerInput.SelectedValue;
                    appointment.StatusID = (int)StatusInput.SelectedValue;
                    appointment.AppointmentDateTime = appointmentDateTime;
                    appointment.Comment = CommentInput.Text.Trim();

                    db.SaveChanges();
                }

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                string error = ex.Message;

                if (ex.InnerException != null)
                    error += "\n\nПричина: " + ex.InnerException.Message;

                MessageBox.Show(
                    error,
                    "Ошибка сохранения записи",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
