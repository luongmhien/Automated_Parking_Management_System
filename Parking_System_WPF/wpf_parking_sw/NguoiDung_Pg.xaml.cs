using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Data;
using MySql.Data.MySqlClient;

namespace wpf_parking_sw
{
    public partial class NguoiDung_Pg : Page
    {
        private string connectionString = "Server=localhost;Database=quan_ly_bai_xe;Uid=root;Pwd=123123123;";
        private int pageSize = 10;
        private int currentPage = 1;
        private string currentSearch = "";

        public NguoiDung_Pg()
        {
            InitializeComponent();
            LoadUsers();
        }

        private void LoadUsers()
        {
            try
            {
                using (MySqlConnection conn = new MySqlConnection(connectionString))
                {
                    conn.Open();
                    string query = "SELECT user_id AS UserId, username AS Username, full_name AS FullName, " +
                                  "email AS Email, last_login_at AS LastLogin, login_count AS LoginCount, " +
                                  "is_active AS IsActive FROM User_Accounts WHERE 1=1";

                    if (!string.IsNullOrEmpty(currentSearch))
                        query += " AND (username LIKE @search OR full_name LIKE @search OR email LIKE @search)";

                    // Count total records for pagination
                    string countQuery = query.Replace("SELECT user_id AS UserId, username AS Username, full_name AS FullName, email AS Email, last_login_at AS LastLogin, login_count AS LoginCount, is_active AS IsActive", "SELECT COUNT(*)");
                    MySqlCommand countCmd = new MySqlCommand(countQuery, conn);
                    if (!string.IsNullOrEmpty(currentSearch))
                        countCmd.Parameters.AddWithValue("@search", "%" + currentSearch + "%");
                    int totalRecords = Convert.ToInt32(countCmd.ExecuteScalar());
                    int totalPages = (int)Math.Ceiling((double)totalRecords / pageSize);

                    // Adjust current page if out of bounds
                    if (currentPage > totalPages) currentPage = totalPages > 0 ? totalPages : 1;

                    // Add pagination to query
                    query += " LIMIT @offset, @pageSize";
                    MySqlCommand cmd = new MySqlCommand(query, conn);
                    if (!string.IsNullOrEmpty(currentSearch))
                        cmd.Parameters.AddWithValue("@search", "%" + currentSearch + "%");
                    cmd.Parameters.AddWithValue("@offset", (currentPage - 1) * pageSize);
                    cmd.Parameters.AddWithValue("@pageSize", pageSize);

                    MySqlDataAdapter adapter = new MySqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);
                    UsersGrid.ItemsSource = dt.DefaultView;

                    PageInfo.Text = $"Trang {currentPage}/{totalPages}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            currentSearch = SearchBox.Text?.Trim() ?? string.Empty;
            currentPage = 1;
            LoadUsers();
        }

        private void PreviousPage_Click(object sender, RoutedEventArgs e)
        {
            if (currentPage > 1)
            {
                currentPage--;
                LoadUsers();
            }
        }

        private void NextPage_Click(object sender, RoutedEventArgs e)
        {
            currentPage++;
            LoadUsers();
        }

        private void AddUser_Click(object sender, RoutedEventArgs e)
        {
            string fullName = Microsoft.VisualBasic.Interaction.InputBox("Nhập họ tên:");
            if (string.IsNullOrEmpty(fullName)) return;

            string email = Microsoft.VisualBasic.Interaction.InputBox("Nhập email:");
            if (string.IsNullOrEmpty(email)) return;

            string username = Microsoft.VisualBasic.Interaction.InputBox("Nhập tên đăng nhập:");
            if (string.IsNullOrEmpty(username)) return;

            string password = Microsoft.VisualBasic.Interaction.InputBox("Nhập mật khẩu:");
            if (string.IsNullOrEmpty(password)) return;

            try
            {
                using (MySqlConnection conn = new MySqlConnection(connectionString))
                {
                    conn.Open();
                    string query = "INSERT INTO User_Accounts (username, email, password_hash, full_name, created_at) " +
                                   "VALUES (@username, @email, @password_hash, @full_name, NOW())";
                    MySqlCommand cmd = new MySqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@username", username);
                    cmd.Parameters.AddWithValue("@email", email);
                    cmd.Parameters.AddWithValue("@password_hash", BCrypt.Net.BCrypt.HashPassword(password));
                    cmd.Parameters.AddWithValue("@full_name", fullName);
                    cmd.ExecuteNonQuery();
                    MessageBox.Show("Thêm người dùng thành công!", "Thành công",
                        MessageBoxButton.OK, MessageBoxImage.Information);

                    LoadUsers();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void EditUser_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is object userIdObj)
            {
                string? userIdTemp = userIdObj.ToString();
                if (string.IsNullOrEmpty(userIdTemp))
                {
                    MessageBox.Show("Không thể lấy ID người dùng.", "Lỗi",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                string userId = userIdTemp;

                string fullName = Microsoft.VisualBasic.Interaction.InputBox("Nhập họ tên mới:", "Chỉnh sửa người dùng", "");
                if (string.IsNullOrEmpty(fullName)) return;

                string email = Microsoft.VisualBasic.Interaction.InputBox("Nhập email mới:", "Chỉnh sửa người dùng", "");
                if (string.IsNullOrEmpty(email)) return;

                string isActiveInput = Microsoft.VisualBasic.Interaction.InputBox("Tài khoản có hoạt động không? (true/false):", "Chỉnh sửa người dùng", "true");
                if (string.IsNullOrEmpty(isActiveInput)) return;
                bool isActive = isActiveInput.ToLower() == "true";

                try
                {
                    using (MySqlConnection conn = new MySqlConnection(connectionString))
                    {
                        conn.Open();
                        string query = "UPDATE User_Accounts SET full_name = @fullName, email = @email, " +
                                      "is_active = @isActive WHERE user_id = @userId";
                        MySqlCommand cmd = new MySqlCommand(query, conn);
                        cmd.Parameters.AddWithValue("@fullName", fullName);
                        cmd.Parameters.AddWithValue("@email", email);
                        cmd.Parameters.AddWithValue("@isActive", isActive);
                        cmd.Parameters.AddWithValue("@userId", userId);
                        cmd.ExecuteNonQuery();
                        MessageBox.Show("Chỉnh sửa người dùng thành công!", "Thành công",
                            MessageBoxButton.OK, MessageBoxImage.Information);

                        LoadUsers();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Lỗi: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void DeleteUser_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is object userIdObj)
            {
                string? userIdTemp = userIdObj.ToString();
                if (string.IsNullOrEmpty(userIdTemp))
                {
                    MessageBox.Show("Không thể lấy ID người dùng.", "Lỗi",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                string userId = userIdTemp;

                if (MessageBox.Show("Bạn có chắc muốn xóa người dùng này?", "Xác nhận",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    try
                    {
                        using (MySqlConnection conn = new MySqlConnection(connectionString))
                        {
                            conn.Open();
                            string query = "DELETE FROM User_Accounts WHERE user_id = @userId";
                            MySqlCommand cmd = new MySqlCommand(query, conn);
                            cmd.Parameters.AddWithValue("@userId", userId);
                            cmd.ExecuteNonQuery();

                            string countQuery = "SELECT COUNT(*) FROM User_Accounts";
                            MySqlCommand countCmd = new MySqlCommand(countQuery, conn);
                            long remainingUsers = (long)countCmd.ExecuteScalar();

                            if (remainingUsers == 0)
                            {
                                string resetQuery = "ALTER TABLE User_Accounts AUTO_INCREMENT = 1";
                                MySqlCommand resetCmd = new MySqlCommand(resetQuery, conn);
                                resetCmd.ExecuteNonQuery();
                            }

                            MessageBox.Show("Xóa người dùng thành công!", "Thành công",
                                MessageBoxButton.OK, MessageBoxImage.Information);

                            LoadUsers();
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Lỗi: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }

        private void ViewLoginHistory_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is object userIdObj)
            {
                string? userIdTemp = userIdObj.ToString();
                if (string.IsNullOrEmpty(userIdTemp))
                {
                    MessageBox.Show("Không thể lấy ID người dùng.", "Lỗi",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                string userId = userIdTemp;
                try
                {
                    using (MySqlConnection conn = new MySqlConnection(connectionString))
                    {
                        conn.Open();
                        string query = "SELECT last_login_at, login_count FROM User_Accounts WHERE user_id = @userId";
                        MySqlCommand cmd = new MySqlCommand(query, conn);
                        cmd.Parameters.AddWithValue("@userId", userId);
                        using (MySqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                string lastLogin = reader["last_login_at"] != DBNull.Value
                                    ? Convert.ToDateTime(reader["last_login_at"]).ToString("yyyy-MM-dd HH:mm:ss")
                                    : "Chưa đăng nhập";
                                int loginCount = Convert.ToInt32(reader["login_count"]);
                                string history = $"Lần đăng nhập cuối: {lastLogin}\nTổng số lần đăng nhập: {loginCount}";
                                MessageBox.Show(history, "Lịch sử đăng nhập");
                            }
                            else
                            {
                                MessageBox.Show($"Không tìm thấy người dùng với ID: {userId}", "Lỗi",
                                    MessageBoxButton.OK, MessageBoxImage.Error);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Lỗi: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            Window currentWindow = Window.GetWindow(this);
            if (currentWindow != null)
            {
                currentWindow.Close();
            }
        }
    }
}