using AppEduPro.Models;
using System.Data.SqlClient;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System;

namespace AppEduPro
{
    /// <summary>
    /// Логика взаимодействия для ApplicationsWindow.xaml
    /// </summary>
    public partial class ApplicationsWindow : Window
    {
        private ObservableCollection<Aplic> _aplic = new ObservableCollection<Aplic>();

        public ApplicationsWindow()
        {
            InitializeComponent();
            Loaded += ApplicationsWindow_Loaded;
        }

        private void ApplicationsWindow_Loaded(object sender, RoutedEventArgs e)
        {
            LoadApplications();
        }

        private void LoadApplications(string searchText = "", string statusFilter = "Все")
        {
            try
            {
                _aplic.Clear();

                using (SqlConnection conn = new SqlConnection(DatabaseHelper.ConnectionString))
                {
                    conn.Open();

                    string query = @"
                    SELECT 
                        a.[Код заявки] as Id,
                        a.[Код курса] as CourseId,
                        a.[Код клиента] as ClientId,
                        a.[Дата заявки] as ApplicationDate,
                        a.[Статус заявки] as Status,
                        a.[Количество мест] as SeatsCount,
                        a.[Общая стоимость] as TotalPrice,
                        a.[Комментарий] as Comment,
                        c.[ФИО] as ClientName,
                        crs.[Название курса] as CourseName
                    FROM Aplic a
                    LEFT JOIN Users c ON a.[Код клиента] = c.[Код клиента]
                    LEFT JOIN Cours crs ON a.[Код курса] = crs.[Код курса]
                    WHERE 1=1";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        // Добавляем фильтры
                        if (!string.IsNullOrEmpty(searchText))
                        {
                            query += " AND (c.[ФИО] LIKE @search OR a.[Код заявки] LIKE @searchId)";
                            cmd.Parameters.AddWithValue("@search", $"%{searchText}%");
                            cmd.Parameters.AddWithValue("@searchId", searchText);
                        }

                        if (statusFilter != "Все")
                        {
                            query += " AND a.[Статус заявки] = @status";
                            cmd.Parameters.AddWithValue("@status", statusFilter);
                        }

                        query += " ORDER BY a.[Дата заявки] DESC";
                        cmd.CommandText = query;

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var aplic = new Aplic
                                {
                                    Id = reader.GetInt("Id"),
                                    CourseId = reader.GetInt("CourseId"),
                                    ClientId = reader.GetInt("ClientId"),
                                    AplicDate = reader.GetDateTime("ApplicationDate"),
                                    Status = reader.GetString("Status"),
                                    SeatsCount = reader.GetInt("SeatsCount"),
                                    TotalPrice = reader.GetDecimal("TotalPrice"),
                                    Comment = reader.GetStringOrNull("Comment"),
                                    ClientName = reader.GetString("ClientName"),
                                    CourseName = reader.GetString("CourseName")
                                };

                                _aplic.Add(aplic);
                            }
                        }
                    }
                }

                dgApplications.ItemsSource = _aplic;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки заявок: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DgApplications_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            bool hasSelection = dgApplications.SelectedItem != null;
            btnViewDetails.IsEnabled = hasSelection;
            btnConfirm.IsEnabled = hasSelection;
            btnCancelApp.IsEnabled = hasSelection;
        }

        private void BtnViewDetails_Click(object sender, RoutedEventArgs e)
        {
            if (dgApplications.SelectedItem is Aplic selectedApp)
            {
                string details = $"Детали заявки №{selectedApp.Id}\n\n" +
                               $"Клиент: {selectedApp.ClientName}\n" +
                               $"Курс: {selectedApp.CourseName}\n" +
                               $"Дата подачи: {selectedApp.AplicDate:dd.MM.yyyy}\n" +
                               $"Статус: {selectedApp.Status}\n" +
                               $"Количество мест: {selectedApp.SeatsCount}\n" +
                               $"Общая стоимость: {selectedApp.TotalPrice:N0} руб.\n" +
                               $"Комментарий: {selectedApp.Comment ?? "нет"}";

                MessageBox.Show(details, "Детали заявки",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void BtnConfirm_Click(object sender, RoutedEventArgs e)
        {
            if (dgApplications.SelectedItem is Aplic selectedApp)
            {
                // Проверяем свободные места
                try
                {
                    using (SqlConnection conn = new SqlConnection(DatabaseHelper.ConnectionString))
                    {
                        conn.Open();

                        // Получаем информацию о курсе
                        string checkQuery = @"
                        SELECT [Свободных мест], [Вместимость группы]
                        FROM Cours 
                        WHERE [Код курса] = @courseId";

                        using (SqlCommand checkCmd = new SqlCommand(checkQuery, conn))
                        {
                            checkCmd.Parameters.AddWithValue("@courseId", selectedApp.CourseId);
                            using (SqlDataReader reader = checkCmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    int freeSlots = reader.GetInt("Свободных мест", 0);
                                    int capacity = reader.GetInt("Вместимость группы", 0);

                                    if (freeSlots < selectedApp.SeatsCount)
                                    {
                                        MessageBox.Show($"Недостаточно свободных мест!\n" +
                                                       $"Требуется: {selectedApp.SeatsCount}\n" +
                                                       $"Доступно: {freeSlots}",
                                                       "Ошибка подтверждения",
                                                       MessageBoxButton.OK, MessageBoxImage.Error);
                                        return;
                                    }
                                }
                            }
                        }

                        // Обновляем статус заявки
                        string updateQuery = @"
                        UPDATE Aplic 
                        SET [Статус заявки] = 'Подтверждена'
                        WHERE [Код заявки] = @appId";

                        using (SqlCommand updateCmd = new SqlCommand(updateQuery, conn))
                        {
                            updateCmd.Parameters.AddWithValue("@appId", selectedApp.Id);
                            updateCmd.ExecuteNonQuery();
                        }

                        // Уменьшаем количество свободных мест
                        string updateSlotsQuery = @"
                        UPDATE Cours 
                        SET [Свободных мест] = [Свободных мест] - @seats
                        WHERE [Код курса] = @courseId";

                        using (SqlCommand updateSlotsCmd = new SqlCommand(updateSlotsQuery, conn))
                        {
                            updateSlotsCmd.Parameters.AddWithValue("@seats", selectedApp.SeatsCount);
                            updateSlotsCmd.Parameters.AddWithValue("@courseId", selectedApp.CourseId);
                            updateSlotsCmd.ExecuteNonQuery();
                        }

                        MessageBox.Show("Заявка успешно подтверждена!", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);

                        LoadApplications();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка подтверждения заявки: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnCancelApp_Click(object sender, RoutedEventArgs e)
        {
            if (dgApplications.SelectedItem is Aplic selectedApp)
            {
                var result = MessageBox.Show(
                    $"Вы уверены, что хотите отменить заявку №{selectedApp.Id}?\n" +
                    $"Клиент: {selectedApp.ClientName}\n" +
                    $"Курс: {selectedApp.CourseName}",
                    "Подтверждение отмены",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        using (SqlConnection conn = new SqlConnection(DatabaseHelper.ConnectionString))
                        {
                            conn.Open();

                            // Если заявка была подтверждена, возвращаем места
                            if (selectedApp.Status == "Подтверждена")
                            {
                                string returnSlotsQuery = @"
                                UPDATE Cours 
                                SET [Свободных мест] = [Свободных мест] + @seats
                                WHERE [Код курса] = @courseId";

                                using (SqlCommand returnCmd = new SqlCommand(returnSlotsQuery, conn))
                                {
                                    returnCmd.Parameters.AddWithValue("@seats", selectedApp.SeatsCount);
                                    returnCmd.Parameters.AddWithValue("@courseId", selectedApp.CourseId);
                                    returnCmd.ExecuteNonQuery();
                                }
                            }

                            // Обновляем статус заявки
                            string updateQuery = @"
                            UPDATE Aplic 
                            SET [Статус заявки] = 'Отменена'
                            WHERE [Код заявки] = @appId";

                            using (SqlCommand updateCmd = new SqlCommand(updateQuery, conn))
                            {
                                updateCmd.Parameters.AddWithValue("@appId", selectedApp.Id);
                                updateCmd.ExecuteNonQuery();
                            }

                            MessageBox.Show("Заявка успешно отменена!", "Успех",
                                MessageBoxButton.OK, MessageBoxImage.Information);

                            LoadApplications();
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка отмены заявки: {ex.Message}", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }

        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            string searchText = txtSearch.Text;
            string statusFilter = (cbStatusFilter.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "Все";
            LoadApplications(searchText, statusFilter);
        }

        private void CbStatusFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            string searchText = txtSearch.Text;
            string statusFilter = (cbStatusFilter.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "Все";
            LoadApplications(searchText, statusFilter);
        }

        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            LoadApplications();
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = new MainWindow();
            mainWindow.Show();
            this.Close();
        }
    }
}
