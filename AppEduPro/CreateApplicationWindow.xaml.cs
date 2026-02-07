using AppEduPro.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace AppEduPro
{
    /// <summary>
    /// Логика взаимодействия для CreateApplicationWindow.xaml
    /// </summary>
    public partial class CreateApplicationWindow : Window
    {
        private ObservableCollection<Course> _courses = new ObservableCollection<Course>();
        private Course _selectedCourse;

        public CreateApplicationWindow()
        {
            InitializeComponent();
            Loaded += CreateApplicationWindow_Loaded;
        }

        private void CreateApplicationWindow_Loaded(object sender, RoutedEventArgs e)
        {
            LoadCourses();
            txtSeatsCount.TextChanged += TxtSeatsCount_TextChanged;
        }

        private void LoadCourses()
        {
            try
            {
                _courses.Clear();

                using (SqlConnection conn = new SqlConnection(DatabaseHelper.ConnectionString))
                {
                    conn.Open();
                    string query = @"
                    SELECT 
                        [Код курса] as Id,
                        [Название курса] as Name,
                        [Длительность] as Duration,
                        [Дата начала] as StartDate,
                        [Стоимость] as Price,
                        [Вместимость группы] as GroupCapacity,
                        [Свободных мест] as FreeSlots
                    FROM Cours
                    WHERE [Свободных мест] > 0
                    ORDER BY [Название курса]";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var course = new Course
                            {
                                Id = reader.GetInt("Id"),
                                Name = reader.GetString("Name"),
                                Duration = reader.GetInt("Duration"),
                                StartDate = reader.GetDateTime("StartDate"),
                                Price = reader.GetDecimal("Price"),
                                GroupCapacity = reader.GetInt("GroupCapacity"),
                                FreeSlots = reader.GetInt("FreeSlots")
                            };

                            _courses.Add(course);
                        }
                    }
                }

                cbCourses.ItemsSource = _courses;
                if (_courses.Count > 0)
                    cbCourses.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки курсов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CbCourses_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            _selectedCourse = cbCourses.SelectedItem as Course;
            if (_selectedCourse != null)
            {
                UpdateCourseInfo();
            }
        }

        private void UpdateCourseInfo()
        {
            if (_selectedCourse != null)
            {
                txtDirection.Text = _selectedCourse.Direction;
                txtDuration.Text = $"{_selectedCourse.Duration} часов";
                txtStartDate.Text = _selectedCourse.StartDate.ToString("dd.MM.yyyy");
                txtPrice.Text = $"{_selectedCourse.Price:N0} руб.";
                txtFreeSlots.Text = _selectedCourse.FreeSlots.ToString();
                txtCapacity.Text = _selectedCourse.GroupCapacity.ToString();

                UpdateTotalPrice();
            }
        }

        private void TxtSeatsCount_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            UpdateTotalPrice();
        }

        private void UpdateTotalPrice()
        {
            if (_selectedCourse != null && int.TryParse(txtSeatsCount.Text, out int seats))
            {
                decimal totalPrice = _selectedCourse.Price * seats;
                txtTotalPrice.Text = $"{totalPrice:N0} руб.";
            }
            else
            {
                txtTotalPrice.Text = "0 руб.";
            }
        }

        private void BtnCreate_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedCourse == null)
            {
                MessageBox.Show("Выберите курс!", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(txtSeatsCount.Text, out int seatsCount) || seatsCount <= 0)
            {
                MessageBox.Show("Введите корректное количество мест!", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (seatsCount > _selectedCourse.FreeSlots)
            {
                MessageBox.Show($"Недостаточно свободных мест!\n" +
                               $"Требуется: {seatsCount}\n" +
                               $"Доступно: {_selectedCourse.FreeSlots}",
                               "Ошибка",
                               MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(DatabaseHelper.ConnectionString))
                {
                    conn.Open();

                    // Получаем следующий ID заявки
                    string getMaxIdQuery = "SELECT ISNULL(MAX([Код заявки]), 0) + 1 FROM Заявки";
                    int newId;

                    using (SqlCommand cmdId = new SqlCommand(getMaxIdQuery, conn))
                    {
                        newId = (int)cmdId.ExecuteScalar();
                    }

                    decimal totalPrice = _selectedCourse.Price * seatsCount;

                    string query = @"
                    INSERT INTO Aplic (
                        [Код заявки],
                        [Код курса],
                        [Код клиента],
                        [Дата заявки],
                        [Статус заявки],
                        [Количество мест],
                        [Общая стоимость],
                        [Комментарий]
                    ) VALUES (
                        @id,
                        @courseId,
                        @clientId,
                        @date,
                        @status,
                        @seats,
                        @totalPrice,
                        @comment
                    )";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", newId);
                        cmd.Parameters.AddWithValue("@courseId", _selectedCourse.Id);
                        cmd.Parameters.AddWithValue("@clientId", App.CurrentUser?.ClientId ?? 0);
                        cmd.Parameters.AddWithValue("@date", DateTime.Now);
                        cmd.Parameters.AddWithValue("@status", "Новая");
                        cmd.Parameters.AddWithValue("@seats", seatsCount);
                        cmd.Parameters.AddWithValue("@totalPrice", totalPrice);
                        cmd.Parameters.AddWithValue("@comment", txtComment);

                        cmd.ExecuteNonQuery();
                    }

                    // Уменьшаем количество свободных мест
                    string updateSlotsQuery = @"
                    UPDATE Cours 
                    SET [Свободных мест] = [Свободных мест] - @seats
                    WHERE [Код курса] = @courseId";

                    using (SqlCommand updateCmd = new SqlCommand(updateSlotsQuery, conn))
                    {
                        updateCmd.Parameters.AddWithValue("@seats", seatsCount);
                        updateCmd.Parameters.AddWithValue("@courseId", _selectedCourse.Id);
                        updateCmd.ExecuteNonQuery();
                    }

                    MessageBox.Show($"Заявка №{newId} успешно создана!\n" +
                                  $"С вами свяжется менеджер для подтверждения.",
                                  "Успех",
                                  MessageBoxButton.OK,
                                  MessageBoxImage.Information);

                    DialogResult = true;
                    Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка создания заявки: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
