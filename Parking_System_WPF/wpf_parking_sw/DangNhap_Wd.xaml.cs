using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MySql.Data.MySqlClient;
using BCrypt.Net;

namespace wpf_parking_sw
{
    public partial class DangNhap_Wd : Window
    {
        private readonly string connectionString = "Server=localhost;Database=quan_ly_bai_xe;Uid=root;Pwd=123123123;";

        public DangNhap_Wd()
        {
            InitializeComponent();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string username = UsernameTextBox.Text?.Trim() ?? string.Empty;
            string password = PasswordBox.Password?.Trim() ?? string.Empty;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu!", "Lỗi",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                using (MySqlConnection conn = new MySqlConnection(connectionString))
                {
                    conn.Open();
                    string query = "SELECT user_id, password_hash, is_active FROM User_Accounts WHERE username = @username";
                    using (MySqlCommand cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@username", username);

                        using (MySqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                string storedHash = reader["password_hash"]?.ToString() ?? string.Empty;
                                bool isActive = Convert.ToBoolean(reader["is_active"]);
                                int userId = Convert.ToInt32(reader["user_id"]);

                                if (!isActive)
                                {
                                    MessageBox.Show("Tài khoản đã bị khóa!", "Lỗi",
                                        MessageBoxButton.OK, MessageBoxImage.Error);
                                    return;
                                }

                                if (string.IsNullOrEmpty(storedHash) || !BCrypt.Net.BCrypt.Verify(password, storedHash))
                                {
                                    MessageBox.Show("Tên đăng nhập hoặc mật khẩu không đúng!", "Lỗi",
                                        MessageBoxButton.OK, MessageBoxImage.Error);
                                    return;
                                }

                                // If login is successful, update last_login_at and login_count
                                reader.Close();
                                string updateQuery = "UPDATE User_Accounts SET last_login_at = NOW(), " +
                                                    "login_count = login_count + 1 WHERE user_id = @userId";
                                using (MySqlCommand updateCmd = new MySqlCommand(updateQuery, conn))
                                {
                                    updateCmd.Parameters.AddWithValue("@userId", userId);
                                    updateCmd.ExecuteNonQuery();
                                }

                                MessageBox.Show("Đăng nhập thành công!", "Thông báo",
                                    MessageBoxButton.OK, MessageBoxImage.Information);
                                TrangChu trang_chu_wd = new TrangChu();
                                trang_chu_wd.Show();
                                this.Close();
                            }
                            else
                            {
                                MessageBox.Show("Tên đăng nhập không tồn tại!", "Lỗi",
                                    MessageBoxButton.OK, MessageBoxImage.Error);
                            }
                        }
                    }
                }
            }
            catch (MySqlException ex)
            {
                MessageBox.Show($"Lỗi kết nối cơ sở dữ liệu: {ex.Message}", "Lỗi",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi đăng nhập: {ex.Message}", "Lỗi",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            MainWindow loginWindow = new MainWindow();
            loginWindow.Show();
            this.Close();
        }

        private void Window_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                this.DragMove();
            }
        }
    }
}