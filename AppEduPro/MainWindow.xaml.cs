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
    /// Логика взаимодействия для MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private ObservableCollection<Course> _courses = new ObservableCollection<Course>();

        public MainWindow()
        {
            InitializeComponent();
            Loaded += MainWindow_Loaded;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (App.CurrentUser != null)
            {
                txtUserInfo.Text = $"{App.CurrentUser.FullName} ({App.CurrentUser.Role})";

                // Настраиваем видимость кнопок в зависимости от роли
                if (App.CurrentUser.Role == "Менеджер по обучению" ||
                    App.CurrentUser.Role == "Администратор")
                {
                    btnManageCourses.Visibility = Visibility.Visible;
                    btnApplications.Visibility = Visibility.Visible;
                }

                // Клиенты могут создавать заявки
                if (App.CurrentUser.Role == "Клиент")
                {
                    btnCreateApplication.Visibility = Visibility.Visible;
                }
                else
                {
                    btnCreateApplication.Visibility = Visibility.Collapsed;
                }
            }
            else
            {
                txtUserInfo.Text = "Гость";
            }

            LoadCourses();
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
                    [Код курса],
                    [Название курса],
                    [Направление],
                    [Длительность],
                    [Дата начала],
                    [Стоимость],
                    [Тип преподавателя],
                    [Вместимость группы],
                    [Свободных мест],
                    [Имя файла изображения]
                    FROM Cours
                    ORDER BY [Дата начала]";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var course = new Course
                            {
                                Id = reader.GetInt("Код курса"),
                                Name = reader.GetString("Название курса"),
                                Direction = reader.GetString("Направление"),
                                Duration = reader.GetInt("Длительность"),
                                StartDate = reader.GetDateTime("Дата начала"),
                                Price = reader.GetDecimal("Стоимость"),
                                TeacherType = reader.GetString("Тип преподавателя"),
                                GroupCapacity = reader.GetInt("Вместимость группы"),
                                FreeSlots = reader.GetInt("Свободных мест"),
                                ImageFileName = reader.GetStringOrNull("Имя файла изображения")
                            };

                            // Проверяем скидку (пример: если цена меньше средней)
                            course.HasDiscount = course.Price < 50000; // Пример условия

                            _courses.Add(course);
                        }
                    }
                }

                itemsCourses.ItemsSource = _courses;
                txtStatus.Text = "Курсы загружены";
                txtCoursesCount.Text = _courses.Count.ToString();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки курсов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnManageCourses_Click(object sender, RoutedEventArgs e)
        {
            //var manageWindow = new ManageCoursesWindow();
            //manageWindow.Show();
            //this.Close();
        }

        private void BtnApplications_Click(object sender, RoutedEventArgs e)
        {
            var applicationsWindow = new ApplicationsWindow();
            applicationsWindow.Show();
            this.Close();
        }

        private void BtnCreateApplication_Click(object sender, RoutedEventArgs e)
        {
            var createAppWindow = new CreateApplicationWindow();
            if (createAppWindow.ShowDialog() == true)
            {
                LoadCourses(); // Обновляем список курсов
            }
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            App.CurrentUser = null;
            var loginWindow = new LoginWindow();
            loginWindow.Show();
            this.Close();
        }
    }
}
