using System;
using System.Windows;
using System.Windows.Controls;
using MySql.Data.MySqlClient;
using System.Data;

namespace wpf_parking_sw
{
    /// <summary>
    /// Interaction logic for TheThang_Pg.xaml
    /// </summary>
    public partial class TheThang_Pg : Page
    {
        private string connectionString = "Server=localhost;Database=quan_ly_bai_xe;Uid=root;Pwd=123123123;";
        private int pageSize = 10;
        private int currentPage = 1;
        private string currentSearch = "";
        private string currentStatusFilter = "";

        public TheThang_Pg()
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
                    string query = "SELECT mt.owner_id AS OwnerId, mt.license_plate_m AS LicensePlateM, mt.owner_name AS OwnerName, " +
                                   "mt.entry_time AS EntryTime, mt.exit_time AS ExitTime, mt.activation_date AS ActivationDate, " +
                                   "mt.expiration_date AS ExpirationDate, mt.status AS Status " +
                                   "FROM Monthly_Tickets mt WHERE 1=1";

                    if (!string.IsNullOrEmpty(currentSearch))
                        query += " AND mt.license_plate_m LIKE @search";
                    if (!string.IsNullOrEmpty(currentStatusFilter) && currentStatusFilter != "Tất cả")
                        query += " AND mt.status = @status";

                    // Count total records for pagination
                    string countQuery = query.Replace("SELECT mt.owner_id AS OwnerId, mt.license_plate_m AS LicensePlateM, mt.owner_name AS OwnerName, " +
                                                     "mt.entry_time AS EntryTime, mt.exit_time AS ExitTime, mt.activation_date AS ActivationDate, " +
                                                     "mt.expiration_date AS ExpirationDate, mt.status AS Status",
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
            string licensePlateM = Microsoft.VisualBasic.Interaction.InputBox("Nhập biển số xe tháng:");
            if (string.IsNullOrEmpty(licensePlateM)) return;

            string ownerName = Microsoft.VisualBasic.Interaction.InputBox("Nhập tên người sở hữu xe:");
            if (string.IsNullOrEmpty(ownerName)) return;

            DateTime activationDate = DateTime.Now;
            DateTime expirationDate = activationDate.AddMonths(1);

            try
            {
                using (MySqlConnection conn = new MySqlConnection(connectionString))
                {
                    conn.Open();
                    // Kiểm tra license_plate_m đã tồn tại chưa
                    string checkPlateQuery = "SELECT COUNT(*) FROM Monthly_Tickets WHERE license_plate_m = @licensePlateM";
                    MySqlCommand checkCmd = new MySqlCommand(checkPlateQuery, conn);
                    checkCmd.Parameters.AddWithValue("@licensePlateM", licensePlateM);
                    int plateExists = Convert.ToInt32(checkCmd.ExecuteScalar());
                    if (plateExists > 0)
                    {
                        MessageBox.Show("Biển số xe tháng đã tồn tại!");
                        return;
                    }

                    string query = "INSERT INTO Monthly_Tickets (license_plate_m, owner_name, activation_date, expiration_date, status) " +
                                   "VALUES (@licensePlateM, @ownerName, @activationDate, @expirationDate, 'Out')";
                    MySqlCommand cmd = new MySqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@licensePlateM", licensePlateM);
                    cmd.Parameters.AddWithValue("@ownerName", ownerName);
                    cmd.Parameters.AddWithValue("@activationDate", activationDate);
                    cmd.Parameters.AddWithValue("@expirationDate", expirationDate);
                    cmd.ExecuteNonQuery();
                    MessageBox.Show("Thêm thẻ tháng thành công!");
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
                    MessageBox.Show("Không thể lấy ID thẻ tháng.");
                    return;
                }

                int ownerId;
                if (!int.TryParse(ownerIdTemp, out ownerId))
                {
                    MessageBox.Show("ID thẻ tháng không hợp lệ.");
                    return;
                }

                string licensePlateM = Microsoft.VisualBasic.Interaction.InputBox("Nhập biển số xe tháng mới:", "Chỉnh sửa thẻ tháng", "");
                if (string.IsNullOrEmpty(licensePlateM)) return;

                string ownerName = Microsoft.VisualBasic.Interaction.InputBox("Nhập tên người sở hữu xe mới:", "Chỉnh sửa thẻ tháng", "");
                if (string.IsNullOrEmpty(ownerName)) return;

                string status = Microsoft.VisualBasic.Interaction.InputBox("Nhập trạng thái mới (In/Out):", "Chỉnh sửa thẻ tháng", "");
                if (string.IsNullOrEmpty(status) || (status != "In" && status != "Out")) return;

                try
                {
                    using (MySqlConnection conn = new MySqlConnection(connectionString))
                    {
                        conn.Open();
                        // Kiểm tra license_plate_m đã tồn tại chưa (ngoại trừ bản ghi hiện tại)
                        string checkPlateQuery = "SELECT COUNT(*) FROM Monthly_Tickets WHERE license_plate_m = @licensePlateM AND owner_id != @ownerId";
                        MySqlCommand checkCmd = new MySqlCommand(checkPlateQuery, conn);
                        checkCmd.Parameters.AddWithValue("@licensePlateM", licensePlateM);
                        checkCmd.Parameters.AddWithValue("@ownerId", ownerId);
                        int plateExists = Convert.ToInt32(checkCmd.ExecuteScalar());
                        if (plateExists > 0)
                        {
                            MessageBox.Show("Biển số xe tháng đã tồn tại!");
                            return;
                        }

                        // Lấy activation_date và expiration_date hiện tại
                        string getDateQuery = "SELECT activation_date, expiration_date FROM Monthly_Tickets WHERE owner_id = @ownerId";
                        MySqlCommand dateCmd = new MySqlCommand(getDateQuery, conn);
                        dateCmd.Parameters.AddWithValue("@ownerId", ownerId);
                        DateTime? entryTime = null;
                        DateTime? exitTime = null;
                        DateTime activationDate;
                        DateTime expirationDate;

                        using (MySqlDataReader reader = dateCmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                activationDate = reader.GetDateTime("activation_date");
                                expirationDate = reader.GetDateTime("expiration_date");
                                reader.Close();
                            }
                            else
                            {
                                reader.Close();
                                MessageBox.Show("Không tìm thấy thẻ tháng!");
                                return;
                            }
                        }

                        // Lấy entry_time và exit_time từ Vehicle_Records mới nhất nếu trạng thái là 'In'
                        if (status == "In")
                        {
                            string getRecordQuery = "SELECT entry_time, exit_time " +
                                                   "FROM Vehicle_Records " +
                                                   "WHERE license_plate = @licensePlate AND ticket_type = 'Monthly' " +
                                                   "ORDER BY entry_date DESC, entry_time DESC LIMIT 1";
                            MySqlCommand recordCmd = new MySqlCommand(getRecordQuery, conn);
                            recordCmd.Parameters.AddWithValue("@licensePlate", licensePlateM);
                            using (MySqlDataReader recordReader = recordCmd.ExecuteReader())
                            {
                                if (recordReader.Read())
                                {
                                    entryTime = recordReader.IsDBNull(recordReader.GetOrdinal("entry_time"))
                                                ? (DateTime?)null
                                                : recordReader.GetDateTime("entry_time");
                                    exitTime = recordReader.IsDBNull(recordReader.GetOrdinal("exit_time"))
                                               ? (DateTime?)null
                                               : recordReader.GetDateTime("exit_time");
                                }
                                recordReader.Close();
                            }
                        }

                        string query = "UPDATE Monthly_Tickets SET license_plate_m = @licensePlateM, owner_name = @ownerName, " +
                                       "entry_time = @entryTime, exit_time = @exitTime, activation_date = @activationDate, " +
                                       "expiration_date = @expirationDate, status = @status WHERE owner_id = @ownerId";
                        MySqlCommand cmd = new MySqlCommand(query, conn);
                        cmd.Parameters.AddWithValue("@licensePlateM", licensePlateM);
                        cmd.Parameters.AddWithValue("@ownerName", ownerName);
                        cmd.Parameters.AddWithValue("@entryTime", entryTime.HasValue ? entryTime : DBNull.Value);
                        cmd.Parameters.AddWithValue("@exitTime", exitTime.HasValue ? exitTime : DBNull.Value);
                        cmd.Parameters.AddWithValue("@activationDate", activationDate);
                        cmd.Parameters.AddWithValue("@expirationDate", expirationDate);
                        cmd.Parameters.AddWithValue("@status", status);
                        cmd.Parameters.AddWithValue("@ownerId", ownerId);
                        cmd.ExecuteNonQuery();
                        MessageBox.Show("Chỉnh sửa thẻ tháng thành công!");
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
                    MessageBox.Show("Không thể lấy ID thẻ tháng.");
                    return;
                }

                int ownerId;
                if (!int.TryParse(ownerIdTemp, out ownerId))
                {
                    MessageBox.Show("ID thẻ tháng không hợp lệ.");
                    return;
                }

                string currentUserRole = "Admin"; // Replace with actual role check
                if (currentUserRole != "Admin")
                {
                    MessageBox.Show("Chỉ Admin mới được xóa thẻ tháng!");
                    return;
                }

                if (MessageBox.Show("Bạn có chắc muốn xóa thẻ tháng này?", "Xác nhận", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                {
                    try
                    {
                        using (MySqlConnection conn = new MySqlConnection(connectionString))
                        {
                            conn.Open();
                            string query = "DELETE FROM Monthly_Tickets WHERE owner_id = @ownerId";
                            MySqlCommand cmd = new MySqlCommand(query, conn);
                            cmd.Parameters.AddWithValue("@ownerId", ownerId);
                            cmd.ExecuteNonQuery();

                            string countQuery = "SELECT COUNT(*) FROM Monthly_Tickets";
                            MySqlCommand countCmd = new MySqlCommand(countQuery, conn);
                            long remainingTickets = (long)countCmd.ExecuteScalar();

                            if (remainingTickets == 0)
                            {
                                string resetQuery = "ALTER TABLE Monthly_Tickets AUTO_INCREMENT = 1";
                                MySqlCommand resetCmd = new MySqlCommand(resetQuery, conn);
                                resetCmd.ExecuteNonQuery();
                            }

                            MessageBox.Show("Xóa thẻ tháng thành công!");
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