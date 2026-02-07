using System.Data.SqlClient;
using System;
using System.Windows;

namespace AppEduPro
{
    public static class DatabaseHelper
    {
        public static string ConnectionString =>
            @"Server=(localdb)\MSSQLLocalDB;Database=EduProBD;Integrated Security=True;";

        public static bool TestConnection()
        {
            try
            {
                using (var connection = new SqlConnection(ConnectionString))
                {
                    connection.Open();
                    return true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка подключения: {ex.Message}", "Ошибка БД");
                return false;
            }
        }
    }
}