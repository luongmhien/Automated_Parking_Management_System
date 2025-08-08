using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using MySql.Data.MySqlClient;

namespace wpf_parking_sw
{
    public partial class ThongKe_Pg : Page
    {
        private string connectionString = "Server=localhost;Database=quan_ly_bai_xe;Uid=root;Pwd=123123123;"; // Updated connection string
        private const decimal MonthlyTicketFee = 50000; // 50,000 VND per monthly ticket

        public ThongKe_Pg()
        {
            InitializeComponent();
            DatePicker.SelectedDate = DateTime.Today;
            LoadStatistics(DateTime.Today);
        }

        private void DatePicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DatePicker.SelectedDate.HasValue)
            {
                LoadStatistics(DatePicker.SelectedDate.Value);
            }
        }

        private void LoadStatistics(DateTime selectedDate)
        {
            try
            {
                using (var connection = new MySqlConnection(connectionString))
                {
                    connection.Open();

                    // Load Monthly Tickets Statistics
                    LoadMonthlyTickets(connection, selectedDate);

                    // Load Daily Tickets Statistics
                    LoadDailyTickets(connection, selectedDate);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải thống kê: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadMonthlyTickets(MySqlConnection connection, DateTime selectedDate)
        {
            // Daily: Count tickets activated on the selected date
            string dailyQuery = @"
                SELECT COUNT(*) FROM Monthly_Tickets 
                WHERE DATE(activation_date) = @selectedDate";
            using (var cmd = new MySqlCommand(dailyQuery, connection))
            {
                cmd.Parameters.AddWithValue("@selectedDate", selectedDate.ToString("yyyy-MM-dd"));
                int dailyCount = Convert.ToInt32(cmd.ExecuteScalar());
                MonthlyDailyCount.Text = $"Số lượng đăng ký hàng ngày: {dailyCount}";
                MonthlyDailyRevenue.Text = $"Doanh thu hàng ngày: {dailyCount * MonthlyTicketFee:N0} VND";
            }

            // Monthly: Count tickets activated in the same month
            string monthlyQuery = @"
                SELECT COUNT(*) FROM Monthly_Tickets 
                WHERE YEAR(activation_date) = @year AND MONTH(activation_date) = @month";
            using (var cmd = new MySqlCommand(monthlyQuery, connection))
            {
                cmd.Parameters.AddWithValue("@year", selectedDate.Year);
                cmd.Parameters.AddWithValue("@month", selectedDate.Month);
                int monthlyCount = Convert.ToInt32(cmd.ExecuteScalar());
                MonthlyMonthlyCount.Text = $"Số lượng đăng ký hàng tháng: {monthlyCount}";
                MonthlyMonthlyRevenue.Text = $"Doanh thu hàng tháng: {monthlyCount * MonthlyTicketFee:N0} VND";
            }

            // Yearly: Count tickets activated in the same year
            string yearlyQuery = @"
                SELECT COUNT(*) FROM Monthly_Tickets 
                WHERE YEAR(activation_date) = @year";
            using (var cmd = new MySqlCommand(yearlyQuery, connection))
            {
                cmd.Parameters.AddWithValue("@year", selectedDate.Year);
                int yearlyCount = Convert.ToInt32(cmd.ExecuteScalar());
                MonthlyYearlyCount.Text = $"Số lượng đăng ký hàng năm: {yearlyCount}";
                MonthlyYearlyRevenue.Text = $"Doanh thu hàng năm: {yearlyCount * MonthlyTicketFee:N0} VND";
            }

            // Detailed Monthly Tickets for the selected date
            string detailsQuery = @"
                SELECT license_plate_m AS LicensePlate, owner_name AS OwnerName, 
                       entry_time AS EntryTime, exit_time AS ExitTime, 
                       activation_date AS ActivationDate, expiration_date AS ExpirationDate
                FROM Monthly_Tickets 
                WHERE DATE(activation_date) = @selectedDate";
            using (var cmd = new MySqlCommand(detailsQuery, connection))
            {
                cmd.Parameters.AddWithValue("@selectedDate", selectedDate.ToString("yyyy-MM-dd"));
                var tickets = new List<MonthlyTicket>();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        tickets.Add(new MonthlyTicket
                        {
                            LicensePlate = reader.IsDBNull(reader.GetOrdinal("LicensePlate")) ? null : reader.GetString("LicensePlate"),
                            OwnerName = reader.IsDBNull(reader.GetOrdinal("OwnerName")) ? null : reader.GetString("OwnerName"),
                            EntryTime = reader.IsDBNull(reader.GetOrdinal("EntryTime")) ? (DateTime?)null : reader.GetDateTime("EntryTime"),
                            ExitTime = reader.IsDBNull(reader.GetOrdinal("ExitTime")) ? (DateTime?)null : reader.GetDateTime("ExitTime"),
                            ActivationDate = reader.GetDateTime("ActivationDate"),
                            ExpirationDate = reader.GetDateTime("ExpirationDate")
                        });
                    }
                }
                MonthlyTicketsGrid.ItemsSource = tickets;
            }
        }

        private void LoadDailyTickets(MySqlConnection connection, DateTime selectedDate)
        {
            // Daily: Count vehicles and sum fees for the selected date
            string dailyQuery = @"
                SELECT COUNT(*) AS VehicleCount, COALESCE(SUM(fee), 0) AS TotalFee
                FROM Daily_Tickets_History 
                WHERE DATE(recorded_at) = @selectedDate";
            using (var cmd = new MySqlCommand(dailyQuery, connection))
            {
                cmd.Parameters.AddWithValue("@selectedDate", selectedDate.ToString("yyyy-MM-dd"));
                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        int dailyCount = reader.GetInt32("VehicleCount");
                        decimal dailyRevenue = reader.GetDecimal("TotalFee");
                        DailyDailyCount.Text = $"Số xe hàng ngày: {dailyCount}";
                        DailyDailyRevenue.Text = $"Doanh thu hàng ngày: {dailyRevenue:N0} VND";
                    }
                }
            }

            // Monthly: Count vehicles and sum fees for the same month
            string monthlyQuery = @"
                SELECT COUNT(*) AS VehicleCount, COALESCE(SUM(fee), 0) AS TotalFee
                FROM Daily_Tickets_History 
                WHERE YEAR(recorded_at) = @year AND MONTH(recorded_at) = @month";
            using (var cmd = new MySqlCommand(monthlyQuery, connection))
            {
                cmd.Parameters.AddWithValue("@year", selectedDate.Year);
                cmd.Parameters.AddWithValue("@month", selectedDate.Month);
                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        int monthlyCount = reader.GetInt32("VehicleCount");
                        decimal monthlyRevenue = reader.GetDecimal("TotalFee");
                        DailyMonthlyCount.Text = $"Số xe hàng tháng: {monthlyCount}";
                        DailyMonthlyRevenue.Text = $"Doanh thu hàng tháng: {monthlyRevenue:N0} VND";
                    }
                }
            }

            // Yearly: Count vehicles and sum fees for the same year
            string yearlyQuery = @"
                SELECT COUNT(*) AS VehicleCount, COALESCE(SUM(fee), 0) AS TotalFee
                FROM Daily_Tickets_History 
                WHERE YEAR(recorded_at) = @year";
            using (var cmd = new MySqlCommand(yearlyQuery, connection))
            {
                cmd.Parameters.AddWithValue("@year", selectedDate.Year);
                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        int yearlyCount = reader.GetInt32("VehicleCount");
                        decimal yearlyRevenue = reader.GetDecimal("TotalFee");
                        DailyYearlyCount.Text = $"Số xe hàng năm: {yearlyCount}";
                        DailyYearlyRevenue.Text = $"Doanh thu hàng năm: {yearlyRevenue:N0} VND";
                    }
                }
            }

            // Detailed Daily Tickets for the unselected date
            string detailsQuery = @"
                SELECT license_plate_d AS LicensePlate, 
                       entry_time AS EntryTime, exit_time AS ExitTime, 
                       fee AS Fee
                FROM Daily_Tickets_History 
                WHERE DATE(recorded_at) = @selectedDate";
            using (var cmd = new MySqlCommand(detailsQuery, connection))
            {
                cmd.Parameters.AddWithValue("@selectedDate", selectedDate.ToString("yyyy-MM-dd"));
                var tickets = new List<DailyTicket>();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        tickets.Add(new DailyTicket
                        {
                            LicensePlate = reader.IsDBNull(reader.GetOrdinal("LicensePlate")) ? null : reader.GetString("LicensePlate"),
                            EntryTime = reader.GetDateTime("EntryTime"),
                            ExitTime = reader.IsDBNull(reader.GetOrdinal("ExitTime")) ? (DateTime?)null : reader.GetDateTime("ExitTime"),
                            Fee = reader.GetDecimal("Fee")
                        });
                    }
                }
                DailyTicketsGrid.ItemsSource = tickets;
            }
        }

        // Data models for DataGrid binding
        public class MonthlyTicket
        {
            public string? LicensePlate { get; set; } // Nullable to handle potential nulls from DB
            public string? OwnerName { get; set; } // Nullable to handle potential nulls from DB
            public DateTime? EntryTime { get; set; }
            public DateTime? ExitTime { get; set; }
            public DateTime ActivationDate { get; set; }
            public DateTime ExpirationDate { get; set; }
        }

        public class DailyTicket
        {
            public string? LicensePlate { get; set; } // Nullable to handle potential nulls from DB
            public DateTime EntryTime { get; set; }
            public DateTime? ExitTime { get; set; }
            public decimal Fee { get; set; }
        }
    }
}