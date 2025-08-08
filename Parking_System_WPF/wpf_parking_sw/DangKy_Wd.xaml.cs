using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MySql.Data.MySqlClient;
using BCrypt.Net;

namespace wpf_parking_sw
{
    public partial class DangKy_Wd : Window
    {
        private string connectionString = "Server=localhost;Database=quan_ly_bai_xe;Uid=root;Pwd=123123123;";

        public DangKy_Wd()
        {
            InitializeComponent();
        }

        private void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            string username = UsernameTextBox.Text?.Trim() ?? string.Empty;
            string password = PasswordBox.Password?.Trim() ?? string.Empty;
            string confirmPassword = ConfirmPasswordBox.Password?.Trim() ?? string.Empty;
            string email = EmailTextBox.Text?.Trim() ?? string.Empty;
            string fullName = FullNameTextBox.Text?.Trim() ?? string.Empty; // Assuming a FullNameTextBox exists in XAML

            // Validate input
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password) ||
                string.IsNullOrEmpty(confirmPassword) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(fullName))
            {
                MessageBox.Show("Vui lòng nhập đầy đủ thông tin!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (password != confirmPassword)
            {
                MessageBox.Show("Mật khẩu xác nhận không khớp!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Hash the password
            string passwordHash = BCrypt.Net.BCrypt.HashPassword(password);

            try
            {
                using (MySqlConnection conn = new MySqlConnection(connectionString))
                {
                    conn.Open();
                    string query = "INSERT INTO User_Accounts (username, email, password_hash, full_name) " +
                                   "VALUES (@username, @email, @password_hash, @full_name)";
                    MySqlCommand cmd = new MySqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@username", username);
                    cmd.Parameters.AddWithValue("@email", email);
                    cmd.Parameters.AddWithValue("@password_hash", passwordHash);
                    cmd.Parameters.AddWithValue("@full_name", fullName);
                    cmd.ExecuteNonQuery();

                    MessageBox.Show($"Đăng ký thành công!\nTên: {username}\nEmail: {email}", "Thành công",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    MainWindow mWindow = new MainWindow();
                    mWindow.Show(); // Hiển thị cửa sổ đăng ký
                    this.Close();
                }
            }
            catch (MySqlException ex) when (ex.Number == 1062) // Duplicate entry error
            {
                if (ex.Message.Contains("username"))
                    MessageBox.Show("Tên đăng nhập đã tồn tại!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                else if (ex.Message.Contains("email"))
                    MessageBox.Show("Email đã tồn tại!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi đăng ký: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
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