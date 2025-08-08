using System;
using System.Windows;
using System.Windows.Controls;
using MySql.Data.MySqlClient;
using System.Data;

namespace wpf_parking_sw
{
    /// <summary>
    /// Interaction logic for TheLuot_Pg.xaml
    /// </summary>
    public partial class TheLuot_Pg : Page
    {
        private string connectionString = "Server=localhost;Database=quan_ly_bai_xe;Uid=root;Pwd=123123123;";
        private int pageSize = 10;
        private int currentPage = 1;
        private string currentSearch = "";
        private string currentStatusFilter = "";
        private const decimal FeePerHour = 5000; // 5,000 VND/giờ

        public TheLuot_Pg()
        {
            InitializeComponent();
            LoadTickets();
        }

        private void LoadTickets()
        {
            try
            {
                using (MySqlConnection conn = new MySqlConnection(connectionString))
                {
                    conn.Open();
                    string query = "SELECT owner_id AS OwnerId, license_plate_d AS LicensePlate, " +
                                   "entry_time AS EntryTime, exit_time AS ExitTime, fee AS Fee, status AS Status " +
                                   "FROM Daily_Tickets WHERE 1=1";

                    if (!string.IsNullOrEmpty(currentSearch))
                        query += " AND license_plate_d LIKE @search";
                    if (!string.IsNullOrEmpty(currentStatusFilter) && currentStatusFilter != "Tất cả")
                        query += " AND status = @status";

                    // Count total records for pagination
                    string countQuery = query.Replace("SELECT owner_id AS OwnerId, license_plate_d AS LicensePlate, " +
                                                     "entry_time AS EntryTime, exit_time AS ExitTime, fee AS Fee, status AS Status",
                                                     "SELECT COUNT(*)");
                    MySqlCommand countCmd = new MySqlCommand(countQuery, conn);
                    if (!string.IsNullOrEmpty(currentSearch))
                        countCmd.Parameters.AddWithValue("@search", "%" + currentSearch + "%");
                    if (!string.IsNullOrEmpty(currentStatusFilter) && currentStatusFilter != "Tất cả")
                        countCmd.Parameters.AddWithValue("@status", currentStatusFilter);
                    int totalRecords = Convert.ToInt32(countCmd.ExecuteScalar());
                    int totalPages = (int)Math.Ceiling((double)totalRecords / pageSize);

                    // Adjust current page if out of bounds
                    if (currentPage > totalPages) currentPage = totalPages > 0 ? totalPages : 1;

                    // Add pagination to query
                    query += " LIMIT @offset, @pageSize";
                    MySqlCommand cmd = new MySqlCommand(query, conn);
                    if (!string.IsNullOrEmpty(currentSearch))
                        cmd.Parameters.AddWithValue("@search", "%" + currentSearch + "%");
                    if (!string.IsNullOrEmpty(currentStatusFilter) && currentStatusFilter != "Tất cả")
                        cmd.Parameters.AddWithValue("@status", currentStatusFilter);
                    cmd.Parameters.AddWithValue("@offset", (currentPage - 1) * pageSize);
                    cmd.Parameters.AddWithValue("@pageSize", pageSize);

                    MySqlDataAdapter adapter = new MySqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);
                    TicketsGrid.ItemsSource = dt.DefaultView;

                    PageInfo.Text = $"Trang {currentPage}/{totalPages}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi: {ex.Message}");
            }
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            currentSearch = SearchBox.Text;
            currentPage = 1;
            LoadTickets();
        }

        private void StatusFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            currentStatusFilter = (StatusFilter.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "";
            currentPage = 1;
            LoadTickets();
        }

        private void PreviousPage_Click(object sender, RoutedEventArgs e)
        {
            if (currentPage > 1)
            {
                currentPage--;
                LoadTickets();
            }
        }

        private void NextPage_Click(object sender, RoutedEventArgs e)
        {
            currentPage++;
            LoadTickets();
        }

        private void AddTicket_Click(object sender, RoutedEventArgs e)
        {
            string licensePlate = Microsoft.VisualBasic.Interaction.InputBox("Nhập biển số xe:");
            if (string.IsNullOrEmpty(licensePlate)) return;

            DateTime entryTime = DateTime.Now;

            try
            {
                using (MySqlConnection conn = new MySqlConnection(connectionString))
                {
                    conn.Open();
                    // Kiểm tra license_plate_d đã tồn tại chưa
                    string checkPlateQuery = "SELECT COUNT(*) FROM Daily_Tickets WHERE license_plate_d = @licensePlate";
                    MySqlCommand checkCmd = new MySqlCommand(checkPlateQuery, conn);
                    checkCmd.Parameters.AddWithValue("@licensePlate", licensePlate);
                    int plateExists = Convert.ToInt32(checkCmd.ExecuteScalar());
                    if (plateExists > 0)
                    {
                        MessageBox.Show("Biển số xe đã tồn tại!");
                        return;
                    }

                    string query = "INSERT INTO Daily_Tickets (license_plate_d, entry_time, status) " +
                                   "VALUES (@licensePlate, @entryTime, 'In')";
                    MySqlCommand cmd = new MySqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@licensePlate", licensePlate);
                    cmd.Parameters.AddWithValue("@entryTime", entryTime);
                    cmd.ExecuteNonQuery();
                    MessageBox.Show("Thêm thẻ lượt thành công!");
                    LoadTickets();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi: {ex.Message}");
            }
        }

        private void EditTicket_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is object ownerIdObj)
            {
                string? ownerIdTemp = ownerIdObj.ToString();
                if (ownerIdTemp == null)
                {
                    MessageBox.Show("Không thể lấy ID thẻ lượt.");
                    return;
                }

                int ownerId;
                if (!int.TryParse(ownerIdTemp, out ownerId))
                {
                    MessageBox.Show("ID thẻ lượt không hợp lệ.");
                    return;
                }

                string licensePlate = Microsoft.VisualBasic.Interaction.InputBox("Nhập biển số xe mới:", "Chỉnh sửa thẻ lượt", "");
                if (string.IsNullOrEmpty(licensePlate)) return;

                string status = Microsoft.VisualBasic.Interaction.InputBox("Nhập trạng thái mới (In/Out):", "Chỉnh sửa thẻ lượt", "");
                if (string.IsNullOrEmpty(status) || (status != "In" && status != "Out")) return;

                DateTime? exitTime = null;
                decimal fee = 0;
                if (status == "Out")
                {
                    exitTime = DateTime.Now;
                    try
                    {
                        using (MySqlConnection conn = new MySqlConnection(connectionString))
                        {
                            conn.Open();
                            // Lấy entry_time để tính phí
                            string getEntryTimeQuery = "SELECT entry_time FROM Daily_Tickets WHERE owner_id = @ownerId";
                            MySqlCommand timeCmd = new MySqlCommand(getEntryTimeQuery, conn);
                            timeCmd.Parameters.AddWithValue("@ownerId", ownerId);
                            DateTime entryTime = Convert.ToDateTime(timeCmd.ExecuteScalar());

                            // Tính phí: 5,000 VND/giờ, làm tròn lên
                            TimeSpan duration = exitTime.Value - entryTime;
                            double hours = Math.Ceiling(duration.TotalHours);
                            fee = (decimal)hours * FeePerHour;
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Lỗi khi tính phí: {ex.Message}");
                        return;
                    }
                }

                try
                {
                    using (MySqlConnection conn = new MySqlConnection(connectionString))
                    {
                        conn.Open();
                        // Kiểm tra license_plate_d mới đã tồn tại chưa (ngoại trừ bản ghi hiện tại)
                        string checkPlateQuery = "SELECT COUNT(*) FROM Daily_Tickets WHERE license_plate_d = @newLicensePlate AND owner_id != @ownerId";
                        MySqlCommand checkCmd = new MySqlCommand(checkPlateQuery, conn);
                        checkCmd.Parameters.AddWithValue("@newLicensePlate", licensePlate);
                        checkCmd.Parameters.AddWithValue("@ownerId", ownerId);
                        int plateExists = Convert.ToInt32(checkCmd.ExecuteScalar());
                        if (plateExists > 0)
                        {
                            MessageBox.Show("Biển số xe mới đã tồn tại!");
                            return;
                        }

                        string query = "UPDATE Daily_Tickets SET license_plate_d = @licensePlate, " +
                                       "exit_time = @exitTime, fee = @fee, status = @status WHERE owner_id = @ownerId";
                        MySqlCommand cmd = new MySqlCommand(query, conn);
                        cmd.Parameters.AddWithValue("@licensePlate", licensePlate);
                        cmd.Parameters.AddWithValue("@exitTime", exitTime.HasValue ? exitTime : DBNull.Value);
                        cmd.Parameters.AddWithValue("@fee", fee);
                        cmd.Parameters.AddWithValue("@status", status);
                        cmd.Parameters.AddWithValue("@ownerId", ownerId);
                        cmd.ExecuteNonQuery();
                        MessageBox.Show("Chỉnh sửa thẻ lượt thành công!");
                        LoadTickets();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Lỗi: {ex.Message}");
                }
            }
        }

        private void DeleteTicket_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is object ownerIdObj)
            {
                string? ownerIdTemp = ownerIdObj.ToString();
                if (ownerIdTemp == null)
                {
                    MessageBox.Show("Không thể lấy ID thẻ lượt.");
                    return;
                }

                int ownerId;
                if (!int.TryParse(ownerIdTemp, out ownerId))
                {
                    MessageBox.Show("ID thẻ lượt không hợp lệ.");
                    return;
                }

                string currentUserRole = "Admin"; // Replace with actual role check
                if (currentUserRole != "Admin")
                {
                    MessageBox.Show("Chỉ Admin mới được xóa thẻ lượt!");
                    return;
                }

                if (MessageBox.Show("Bạn có chắc muốn xóa thẻ lượt này?", "Xác nhận", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                {
                    try
                    {
                        using (MySqlConnection conn = new MySqlConnection(connectionString))
                        {
                            conn.Open();
                            string query = "DELETE FROM Daily_Tickets WHERE owner_id = @ownerId";
                            MySqlCommand cmd = new MySqlCommand(query, conn);
                            cmd.Parameters.AddWithValue("@ownerId", ownerId);
                            cmd.ExecuteNonQuery();
                            MessageBox.Show("Xóa thẻ lượt thành công!");
                            LoadTickets();
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Lỗi: {ex.Message}");
                    }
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