using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using MySql.Data.MySqlClient;
using System.Data;

namespace wpf_parking_sw
{
    public partial class LichSuRaVao_Wd : Window
    {
        private string connectionString = "Server=localhost;Database=quan_ly_bai_xe;Uid=root;Pwd=123123123;";

        public LichSuRaVao_Wd()
        {
            InitializeComponent();
            LoadVehicleRecords();
        }

        private void LoadVehicleRecords(string licensePlateFilter = "")
        {
            try
            {
                using (MySqlConnection conn = new MySqlConnection(connectionString))
                {
                    conn.Open();

                    string query = @"SELECT license_plate, 
                                  CONCAT(entry_date, ' ', entry_time) as EntryDateTime,
                                  CONCAT(exit_date, ' ', exit_time) as ExitDateTime,
                                  entry_plate_image,
                                  exit_plate_image,
                                  ticket_type
                                  FROM Vehicle_Records";

                    if (!string.IsNullOrEmpty(licensePlateFilter))
                    {
                        query += " WHERE license_plate LIKE @licensePlate";
                    }

                    query += " ORDER BY entry_date DESC, entry_time DESC";

                    MySqlCommand cmd = new MySqlCommand(query, conn);

                    if (!string.IsNullOrEmpty(licensePlateFilter))
                    {
                        cmd.Parameters.AddWithValue("@licensePlate", $"%{licensePlateFilter}%");
                    }

                    MySqlDataAdapter adapter = new MySqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);

                    // Create a list for data binding
                    List<VehicleRecord> records = new List<VehicleRecord>();
                    foreach (DataRow row in dt.Rows)
                    {
                        // Safely handle null values with null-coalescing operator
                        string licensePlate = row["license_plate"]?.ToString() ?? string.Empty;
                        string entryPlateImagePath = row["entry_plate_image"]?.ToString() ?? string.Empty;
                        string? exitPlateImagePath = row["exit_plate_image"]?.ToString(); // Make variable nullable
                        string ticketType = row["ticket_type"]?.ToString() ?? string.Empty;

                        records.Add(new VehicleRecord
                        {
                            LicensePlate = licensePlate,
                            EntryDateTime = row["EntryDateTime"] != DBNull.Value ? Convert.ToDateTime(row["EntryDateTime"]) : (DateTime?)null,
                            ExitDateTime = row["ExitDateTime"] != DBNull.Value ? Convert.ToDateTime(row["ExitDateTime"]) : (DateTime?)null,
                            EntryPlateImagePath = entryPlateImagePath,
                            ExitPlateImagePath = exitPlateImagePath,
                            TicketType = ticketType
                        });
                    }

                    HistoryGrid.ItemsSource = records;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải dữ liệu: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            LoadVehicleRecords(SearchBox.Text?.Trim() ?? string.Empty);
        }

        private void HistoryGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (HistoryGrid.SelectedItem is VehicleRecord selectedRecord)
            {
                // Load entry plate image
                try
                {
                    if (!string.IsNullOrEmpty(selectedRecord.EntryPlateImagePath))
                    {
                        EntryPlateImage.Source = new BitmapImage(new Uri(selectedRecord.EntryPlateImagePath, UriKind.Absolute));
                    }
                    else
                    {
                        EntryPlateImage.Source = null;
                    }
                }
                catch
                {
                    EntryPlateImage.Source = null;
                }

                // Load exit plate image
                try
                {
                    if (!string.IsNullOrEmpty(selectedRecord.ExitPlateImagePath))
                    {
                        ExitPlateImage.Source = new BitmapImage(new Uri(selectedRecord.ExitPlateImagePath, UriKind.Absolute));
                    }
                    else
                    {
                        ExitPlateImage.Source = null;
                    }
                }
                catch
                {
                    ExitPlateImage.Source = null;
                }
            }
            else
            {
                EntryPlateImage.Source = null;
                ExitPlateImage.Source = null;
            }
        }
    }

    public class VehicleRecord
    {
        public string LicensePlate { get; set; } = string.Empty; // Initialize to avoid CS8618
        public DateTime? EntryDateTime { get; set; }
        public DateTime? ExitDateTime { get; set; }
        public string EntryPlateImagePath { get; set; } = string.Empty; // Initialize to avoid CS8618
        public string? ExitPlateImagePath { get; set; } // Nullable since exit_plate_image can be null in DB
        public string TicketType { get; set; } = string.Empty; // Initialize to avoid CS8618
    }
}