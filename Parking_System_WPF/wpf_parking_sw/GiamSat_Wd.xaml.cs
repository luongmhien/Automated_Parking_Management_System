using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using OpenCvSharp;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Diagnostics;
using System.Net.Sockets;
using System.Text;
using Newtonsoft.Json;
using MySql.Data.MySqlClient;

namespace wpf_parking_sw
{
    public class OcrResponse
    {
        [JsonProperty("status")]
        public string? Status { get; set; }

        [JsonProperty("plate_text")]
        public string? PlateText { get; set; }

        [JsonProperty("message")]
        public string? Message { get; set; }
    }

    public partial class GiamSat_Wd : System.Windows.Window
    {
        private VideoCapture? _capture;
        private bool _isRunning;
        private Thread? _captureThread;
        private DateTime? entryTime;
        private Mat? lastFrame;
        private readonly object _frameLock = new object();
        private InferenceSession? _onnxSession;
        private readonly string _onnxModelPath = @"D:\python_prj_1\best.onnx";
        private readonly string _resultDir = @"D:\result_img";
        private readonly string _pythonExePath = @"C:\Users\luong\AppData\Local\Programs\Python\Python312\python.exe";
        private readonly string _pythonScriptPath = @"D:\python_prj_1\ocr.py";
        private Process? _pythonServerProcess;
        private readonly string _connectionString = "Server=localhost;Database=quan_ly_bai_xe;Uid=root;Pwd=123123123;";

        public GiamSat_Wd()
        {
            InitializeComponent();
            InitializeOnnxModel();
            StartPythonServer();
        }

        #region ONNX Model Initialization
        private void InitializeOnnxModel()
        {
            try
            {
                if (!File.Exists(_onnxModelPath))
                {
                    MessageBox.Show($"ONNX model not found at {_onnxModelPath}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                _onnxSession = new InferenceSession(_onnxModelPath);
                Directory.CreateDirectory(_resultDir);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to initialize ONNX model: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        #endregion

        #region Python Server Management
        private void StartPythonServer()
        {
            try
            {
                if (!File.Exists(_pythonExePath) || !File.Exists(_pythonScriptPath))
                {
                    MessageBox.Show($"Python executable or script not found.", "Error");
                    return;
                }

                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = _pythonExePath,
                    Arguments = $"\"{_pythonScriptPath}\"",
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                _pythonServerProcess = Process.Start(startInfo);
                if (_pythonServerProcess == null)
                {
                    MessageBox.Show("Failed to start Python OCR server.", "Error");
                    return;
                }

                Thread.Sleep(5000);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to start Python server: {ex.Message}", "Error");
            }
        }

        private void StopPythonServer()
        {
            try
            {
                if (_pythonServerProcess != null && !_pythonServerProcess.HasExited)
                {
                    _pythonServerProcess.Kill();
                    _pythonServerProcess.Dispose();
                    _pythonServerProcess = null;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to stop Python server: {ex.Message}", "Error");
            }
        }
        #endregion

        #region Webcam Handling
        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            await InitializeWebcamAsync();
        }

        private async Task InitializeWebcamAsync()
        {
            try
            {
                await Task.Run(() =>
                {
                    _capture = new VideoCapture(CaiDatWebcame_Class.SelectedWebcamIndex, VideoCaptureAPIs.DSHOW);
                    if (!_capture.IsOpened())
                    {
                        Dispatcher.Invoke(() =>
                        {
                            MessageBox.Show($"Không thể mở webcam {CaiDatWebcame_Class.SelectedWebcamIndex}!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                        });
                        return;
                    }
                    _capture.FrameWidth = CaiDatWebcame_Class.FrameWidth;
                    _capture.FrameHeight = CaiDatWebcame_Class.FrameHeight;
                    _capture.Fps = CaiDatWebcame_Class.Fps;
                });

                if (_capture == null || !_capture.IsOpened()) return;

                _isRunning = true;
                _captureThread = new Thread(CaptureLoop)
                {
                    IsBackground = true
                };
                _captureThread.Start();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi khởi tạo webcam: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Window_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
                DragMove();
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            _isRunning = false;
            _captureThread?.Join();
            _capture?.Dispose();
            lock (_frameLock)
            {
                lastFrame?.Dispose();
            }
            _onnxSession?.Dispose();
            StopPythonServer();
        }

        private void CaptureLoop()
        {
            using var frame = new Mat();
            while (_isRunning)
            {
                if (!_capture!.Read(frame) || frame.Empty()) continue;

                lock (_frameLock)
                {
                    lastFrame?.Dispose();
                    lastFrame = frame.Clone();
                }

                Dispatcher.Invoke(() =>
                {
                    lock (_frameLock)
                    {
                        if (lastFrame != null && !lastFrame.IsDisposed)
                        {
                            EntryWebcamPreview.Source = lastFrame.ToBitmapSource();
                            ExitWebcamPreview.Source = lastFrame.ToBitmapSource();
                        }
                    }
                });

                Thread.Sleep(33);
            }
        }
        #endregion

        #region Button Events
        private void CaptureEntryButton_Click(object sender, RoutedEventArgs e)
        {
            if (!_isRunning)
            {
                MessageBox.Show("Webcam chưa sẵn sàng!", "Lỗi");
                return;
            }

            DateTime currentTime = DateTime.Now;
            entryTime = currentTime;

            if (EntryTime != null)
            {
                EntryTime.Text = $"Ngày vào: {currentTime:dd/MM/yyyy HH:mm:ss}";
            }
            else
            {
                MessageBox.Show("Không tìm thấy EntryTime trong giao diện!", "Lỗi");
                return;
            }

            Mat? frameClone = null;
            lock (_frameLock)
            {
                if (lastFrame != null && !lastFrame.IsDisposed)
                {
                    frameClone = lastFrame.Clone();
                }
            }

            if (frameClone == null)
            {
                MessageBox.Show("Không thể chụp khung hình!", "Lỗi");
                return;
            }

            var (plateNumber, croppedPlate) = RecognizeLicensePlate(frameClone, "entry");
            if (EntryPlate != null)
            {
                EntryPlate.Text = $"Biển số xe vào: {plateNumber ?? "Unknown"}";
            }
            else
            {
                MessageBox.Show("Không tìm thấy EntryPlate trong giao diện!", "Lỗi");
                return;
            }

            if (Status != null)
            {
                Status.Text = "LAN VAO";
            }
            else
            {
                MessageBox.Show("Không tìm thấy Status trong giao diện!", "Lỗi");
                return;
            }

            string? entryImagePath = null;
            if (croppedPlate != null)
            {
                if (EntryImage != null)
                {
                    EntryImage.Source = croppedPlate.ToBitmapSource();
                }
                entryImagePath = Path.Combine(_resultDir, $"plate_entry_{currentTime:yyyyMMdd_HHmmss}.jpg");
                croppedPlate.SaveImage(entryImagePath);
                croppedPlate.Dispose();
            }
            else
            {
                if (EntryImage != null)
                {
                    EntryImage.Source = frameClone.ToBitmapSource();
                }
                entryImagePath = Path.Combine(_resultDir, $"frame_entry_{currentTime:yyyyMMdd_HHmmss}.jpg");
                frameClone.SaveImage(entryImagePath);
            }

            string ticketType = "Thẻ Lượt";
            if (plateNumber != null && plateNumber != "Unknown" && plateNumber != "Not Detected" && plateNumber != "OCR Failed" && plateNumber != "Error")
            {
                try
                {
                    using (MySqlConnection conn = new MySqlConnection(_connectionString))
                    {
                        conn.Open();
                        string checkMonthlyQuery = "SELECT COUNT(*) FROM Monthly_Tickets WHERE license_plate_m = @licensePlate";
                        MySqlCommand checkCmd = new MySqlCommand(checkMonthlyQuery, conn);
                        checkCmd.Parameters.AddWithValue("@licensePlate", plateNumber);
                        int isMonthly = Convert.ToInt32(checkCmd.ExecuteScalar());
                        ticketType = isMonthly > 0 ? "Thẻ Tháng" : "Thẻ Lượt";

                        if (ticketType == "Thẻ Tháng")
                        {
                            string updateMonthlyQuery = "UPDATE Monthly_Tickets SET entry_time = @entryTime, status = 'In' " +
                                                       "WHERE license_plate_m = @licensePlate AND status = 'Out'";
                            MySqlCommand updateCmd = new MySqlCommand(updateMonthlyQuery, conn);
                            updateCmd.Parameters.AddWithValue("@licensePlate", plateNumber);
                            updateCmd.Parameters.AddWithValue("@entryTime", currentTime);
                            int rowsAffected = updateCmd.ExecuteNonQuery();

                            if (rowsAffected == 0)
                            {
                                MessageBox.Show("Không thể cập nhật thông tin xe vào trong Monthly_Tickets!", "Thông báo");
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Lỗi khi kiểm tra loại thẻ: {ex.Message}", "Lỗi");
                }
            }

            if (TicketType != null)
            {
                TicketType.Text = $"Loại thẻ: {ticketType}";
            }
            else
            {
                MessageBox.Show("Không tìm thấy TicketType trong giao diện!", "Lỗi");
                return;
            }

            if (plateNumber != null && plateNumber != "Unknown" && plateNumber != "Not Detected" && plateNumber != "OCR Failed" && plateNumber != "Error")
            {
                SaveVehicleEntry(plateNumber, currentTime, entryImagePath, ticketType == "Thẻ Tháng" ? "Monthly" : "Daily");
            }

            frameClone.Dispose();
        }

        private void CaptureExitButton_Click(object sender, RoutedEventArgs e)
        {
            if (!_isRunning)
            {
                MessageBox.Show("Webcam chưa sẵn sàng!", "Lỗi");
                return;
            }

            DateTime currentTime = DateTime.Now;

            if (ExitTime != null)
            {
                ExitTime.Text = $"Ngày ra: {currentTime:dd/MM/yyyy HH:mm:ss}";
            }
            else
            {
                MessageBox.Show("Không tìm thấy ExitTime trong giao diện!", "Lỗi");
                return;
            }

            Mat? frameClone = null;
            lock (_frameLock)
            {
                if (lastFrame != null && !lastFrame.IsDisposed)
                {
                    frameClone = lastFrame.Clone();
                }
            }

            if (frameClone == null)
            {
                MessageBox.Show("Không thể chụp khung hình!", "Lỗi");
                return;
            }

            var (plateNumber, croppedPlate) = RecognizeLicensePlate(frameClone, "exit");
            if (ExitPlate != null)
            {
                ExitPlate.Text = $"Biển số xe ra: {plateNumber ?? "Unknown"}";
            }
            else
            {
                MessageBox.Show("Không tìm thấy ExitPlate trong giao diện!", "Lỗi");
                return;
            }

            string? exitImagePath = null;
            if (croppedPlate != null)
            {
                exitImagePath = Path.Combine(_resultDir, $"plate_exit_{currentTime:yyyyMMdd_HHmmss}.jpg");
                croppedPlate.SaveImage(exitImagePath);
                if (ExitImage != null)
                {
                    ExitImage.Source = croppedPlate.ToBitmapSource();
                }
                croppedPlate.Dispose();
            }
            else
            {
                exitImagePath = Path.Combine(_resultDir, $"frame_exit_{currentTime:yyyyMMdd_HHmmss}.jpg");
                frameClone.SaveImage(exitImagePath);
                if (ExitImage != null)
                {
                    ExitImage.Source = frameClone.ToBitmapSource();
                }
            }

            if (plateNumber != null && plateNumber != "Unknown" && plateNumber != "Not Detected" && plateNumber != "OCR Failed" && plateNumber != "Error")
            {
                try
                {
                    using (MySqlConnection conn = new MySqlConnection(_connectionString))
                    {
                        conn.Open();
                        string query = "SELECT entry_plate_image, license_plate, entry_date, entry_time " +
                                      "FROM Vehicle_Records " +
                                      "WHERE license_plate = @licensePlate AND entry_plate_image IS NOT NULL " +
                                      "ORDER BY entry_date DESC, entry_time DESC LIMIT 1";
                        MySqlCommand cmd = new MySqlCommand(query, conn);
                        cmd.Parameters.AddWithValue("@licensePlate", plateNumber);

                        using (MySqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                string? storedImagePath = reader["entry_plate_image"]?.ToString();
                                string entryPlateNumber = reader["license_plate"]?.ToString() ?? "Unknown";
                                DateTime entryDate = reader.GetDateTime("entry_date");
                                string entryTimeStr = reader["entry_time"]?.ToString() ?? "00:00:00";

                                reader.Close();

                                if (!string.IsNullOrEmpty(storedImagePath) && File.Exists(storedImagePath))
                                {
                                    BitmapImage bitmap = new BitmapImage();
                                    bitmap.BeginInit();
                                    bitmap.UriSource = new Uri(storedImagePath, UriKind.Absolute);
                                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                                    bitmap.EndInit();

                                    if (EntryImage != null)
                                    {
                                        EntryImage.Source = bitmap;
                                    }
                                }

                                if (EntryPlate != null)
                                {
                                    EntryPlate.Text = $"Biển số xe vào: {entryPlateNumber}";
                                }
                                if (EntryTime != null)
                                {
                                    DateTime entryDateTime = entryDate.Add(TimeSpan.Parse(entryTimeStr));
                                    EntryTime.Text = $"Ngày vào: {entryDateTime:dd/MM/yyyy HH:mm:ss}";
                                }
                            }
                            else
                            {
                                reader.Close();
                                MessageBox.Show("Không tìm thấy bản ghi xe vào tương ứng!", "Thông báo");
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Lỗi khi lấy thông tin từ database: {ex.Message}", "Lỗi");
                }
            }

            if (Status != null)
            {
                string entryPlateNumber = EntryPlate != null ? (EntryPlate.Text?.Replace("Biển số xe vào: ", "").Trim() ?? "Unknown") : "Unknown";
                string exitPlateNumber = ExitPlate.Text?.Replace("Biển số xe ra: ", "").Trim() ?? "Unknown";
                Status.Text = entryPlateNumber == exitPlateNumber ? "Trùng khớp" : "Không trùng khớp";
            }
            else
            {
                MessageBox.Show("Không tìm thấy Status trong giao diện!", "Lỗi");
                return;
            }

            if (entryTime.HasValue)
            {
                double hours = (currentTime - entryTime.Value).TotalHours;
                decimal fee = CalculateParkingFee(hours);
                if (ParkingFee != null)
                {
                    ParkingFee.Text = $"Gửi xe: {fee:N0} Đ";
                }
                else
                {
                    MessageBox.Show("Không tìm thấy ParkingFee trong giao diện!", "Lỗi");
                    return;
                }
            }

            if (plateNumber != null && plateNumber != "Unknown" && plateNumber != "Not Detected" && plateNumber != "OCR Failed" && plateNumber != "Error")
            {
                UpdateVehicleExit(plateNumber, currentTime, exitImagePath);
            }

            frameClone.Dispose();
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            _isRunning = false;
            _captureThread?.Join();
            _capture?.Dispose();
            lock (_frameLock)
            {
                lastFrame?.Dispose();
            }
            TrangChu tcWindow = new TrangChu();
            tcWindow.Show();
            this.Close();
        }
        #endregion

        #region Database Operations
        private void SaveVehicleEntry(string licensePlate, DateTime entryTime, string entryImagePath, string ticketType)
        {
            try
            {
                using (MySqlConnection conn = new MySqlConnection(_connectionString))
                {
                    conn.Open();

                    string vehicleQuery = "INSERT INTO Vehicle_Records (license_plate, entry_date, entry_time, entry_plate_image, ticket_type) " +
                                        "VALUES (@licensePlate, @entryDate, @entryTime, @entryPlateImage, @ticketType)";
                    MySqlCommand vehicleCmd = new MySqlCommand(vehicleQuery, conn);
                    vehicleCmd.Parameters.AddWithValue("@licensePlate", licensePlate);
                    vehicleCmd.Parameters.AddWithValue("@entryDate", entryTime.Date);
                    vehicleCmd.Parameters.AddWithValue("@entryTime", entryTime.ToString("HH:mm:ss"));
                    vehicleCmd.Parameters.AddWithValue("@entryPlateImage", entryImagePath);
                    vehicleCmd.Parameters.AddWithValue("@ticketType", ticketType);
                    vehicleCmd.ExecuteNonQuery();

                    if (ticketType == "Daily")
                    {
                        string dailyQuery = "INSERT INTO Daily_Tickets (license_plate_d, entry_time, status) " +
                                          "VALUES (@licensePlate, @entryTime, 'In')";
                        MySqlCommand dailyCmd = new MySqlCommand(dailyQuery, conn);
                        dailyCmd.Parameters.AddWithValue("@licensePlate", licensePlate);
                        dailyCmd.Parameters.AddWithValue("@entryTime", entryTime);
                        try
                        {
                            dailyCmd.ExecuteNonQuery();
                        }
                        catch (MySqlException ex) when (ex.Number == 1062)
                        {
                            MessageBox.Show($"Biển số {licensePlate} đã tồn tại trong Daily_Tickets!", "Lỗi");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi lưu thông tin xe vào: {ex.Message}", "Lỗi");
            }
        }

        private void UpdateVehicleExit(string licensePlate, DateTime exitTime, string? exitImagePath)
        {
            try
            {
                using (MySqlConnection conn = new MySqlConnection(_connectionString))
                {
                    conn.Open();

                    string vehicleQuery = "UPDATE Vehicle_Records SET exit_date = @exitDate, exit_time = @exitTime, exit_plate_image = @exitPlateImage " +
                                        "WHERE license_plate = @licensePlate AND exit_time IS NULL " +
                                        "ORDER BY entry_date DESC, entry_time DESC LIMIT 1";
                    MySqlCommand vehicleCmd = new MySqlCommand(vehicleQuery, conn);
                    vehicleCmd.Parameters.AddWithValue("@licensePlate", licensePlate);
                    vehicleCmd.Parameters.AddWithValue("@exitDate", exitTime.Date);
                    vehicleCmd.Parameters.AddWithValue("@exitTime", exitTime.ToString("HH:mm:ss"));
                    vehicleCmd.Parameters.AddWithValue("@exitPlateImage", exitImagePath ?? (object)DBNull.Value);
                    int vehicleRowsAffected = vehicleCmd.ExecuteNonQuery();

                    if (vehicleRowsAffected == 0)
                    {
                        MessageBox.Show("Không tìm thấy bản ghi xe vào tương ứng!", "Thông báo");
                    }

                    string checkMonthlyQuery = "SELECT COUNT(*) FROM Monthly_Tickets WHERE license_plate_m = @licensePlate AND status = 'In'";
                    MySqlCommand checkMonthlyCmd = new MySqlCommand(checkMonthlyQuery, conn);
                    checkMonthlyCmd.Parameters.AddWithValue("@licensePlate", licensePlate);
                    int isMonthly = Convert.ToInt32(checkMonthlyCmd.ExecuteScalar());

                    if (isMonthly > 0)
                    {
                        string getMonthlyQuery = "SELECT owner_id, license_plate_m, owner_name, entry_time, exit_time, activation_date, expiration_date, status " +
                                               "FROM Monthly_Tickets WHERE license_plate_m = @licensePlate AND status = 'In'";
                        MySqlCommand getMonthlyCmd = new MySqlCommand(getMonthlyQuery, conn);
                        getMonthlyCmd.Parameters.AddWithValue("@licensePlate", licensePlate);
                        using (MySqlDataReader reader = getMonthlyCmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                int ownerId = reader.GetInt32("owner_id");
                                string licensePlateM = reader.GetString("license_plate_m");
                                string ownerName = reader.GetString("owner_name");
                                DateTime entryTimeFromMonthly = reader.GetDateTime("entry_time");
                                DateTime? exitTimeFromMonthly = reader.IsDBNull(reader.GetOrdinal("exit_time")) ? (DateTime?)null : reader.GetDateTime("exit_time");
                                DateTime activationDate = reader.GetDateTime("activation_date");
                                DateTime expirationDate = reader.GetDateTime("expiration_date");
                                string statusFromMonthly = reader.GetString("status");

                                reader.Close();

                                string historyQuery = "INSERT INTO Monthly_Tickets_History (owner_id, license_plate_m, owner_name, entry_time, exit_time, activation_date, expiration_date, status) " +
                                                    "VALUES (@ownerId, @licensePlateM, @ownerName, @entryTime, @exitTime, @activationDate, @expirationDate, @status)";
                                MySqlCommand historyCmd = new MySqlCommand(historyQuery, conn);
                                historyCmd.Parameters.AddWithValue("@ownerId", ownerId);
                                historyCmd.Parameters.AddWithValue("@licensePlateM", licensePlateM);
                                historyCmd.Parameters.AddWithValue("@ownerName", ownerName);
                                historyCmd.Parameters.AddWithValue("@entryTime", entryTimeFromMonthly);
                                historyCmd.Parameters.AddWithValue("@exitTime", exitTime);
                                historyCmd.Parameters.AddWithValue("@activationDate", activationDate);
                                historyCmd.Parameters.AddWithValue("@expirationDate", expirationDate);
                                historyCmd.Parameters.AddWithValue("@status", "Out");
                                historyCmd.ExecuteNonQuery();

                                string updateMonthlyQuery = "UPDATE Monthly_Tickets SET entry_time = NULL, exit_time = NULL, status = 'Out' " +
                                                          "WHERE license_plate_m = @licensePlate AND status = 'In'";
                                MySqlCommand updateMonthlyCmd = new MySqlCommand(updateMonthlyQuery, conn);
                                updateMonthlyCmd.Parameters.AddWithValue("@licensePlate", licensePlate);
                                int monthlyRowsAffected = updateMonthlyCmd.ExecuteNonQuery();

                                if (monthlyRowsAffected == 0)
                                {
                                    MessageBox.Show("Không thể cập nhật thông tin xe ra!", "Thông báo");
                                }
                            }
                            else
                            {
                                reader.Close();
                                MessageBox.Show("Không tìm thấy bản ghi xe vào tương ứng!", "Thông báo");
                            }
                        }
                    }
                    else
                    {
                        string checkDailyQuery = "SELECT COUNT(*) FROM Daily_Tickets WHERE license_plate_d = @licensePlate AND status = 'In'";
                        MySqlCommand checkDailyCmd = new MySqlCommand(checkDailyQuery, conn);
                        checkDailyCmd.Parameters.AddWithValue("@licensePlate", licensePlate);
                        int isDaily = Convert.ToInt32(checkDailyCmd.ExecuteScalar());

                        if (isDaily > 0)
                        {
                            string getDailyQuery = "SELECT owner_id, license_plate_d, entry_time, exit_time, fee, status " +
                                                "FROM Daily_Tickets WHERE license_plate_d = @licensePlate AND status = 'In'";
                            MySqlCommand getDailyCmd = new MySqlCommand(getDailyQuery, conn);
                            getDailyCmd.Parameters.AddWithValue("@licensePlate", licensePlate);
                            using (MySqlDataReader reader = getDailyCmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    int ownerId = reader.GetInt32("owner_id");
                                    string licensePlateD = reader.GetString("license_plate_d");
                                    DateTime entryTimeFromDaily = reader.GetDateTime("entry_time");
                                    DateTime? exitTimeFromDaily = reader.IsDBNull(reader.GetOrdinal("exit_time")) ? (DateTime?)null : reader.GetDateTime("exit_time");
                                    decimal feeFromDaily = reader.GetDecimal("fee");
                                    string statusFromDaily = reader.GetString("status");

                                    reader.Close();

                                    double hours = (exitTime - entryTimeFromDaily).TotalHours;
                                    decimal fee = CalculateParkingFee(hours);

                                    string dailyQuery = "UPDATE Daily_Tickets SET exit_time = @exitTime, fee = @fee, status = 'Out' " +
                                                      "WHERE license_plate_d = @licensePlate AND status = 'In'";
                                    MySqlCommand dailyCmd = new MySqlCommand(dailyQuery, conn);
                                    dailyCmd.Parameters.AddWithValue("@licensePlate", licensePlate);
                                    dailyCmd.Parameters.AddWithValue("@exitTime", exitTime);
                                    dailyCmd.Parameters.AddWithValue("@fee", fee);
                                    int dailyRowsAffected = dailyCmd.ExecuteNonQuery();

                                    if (dailyRowsAffected == 0)
                                    {
                                        MessageBox.Show("Không tìm thấy bản ghi xe vào tương ứng!", "Thông báo");
                                    }

                                    string historyQuery = "INSERT INTO Daily_Tickets_History (owner_id, license_plate_d, entry_time, exit_time, fee, status) " +
                                                        "VALUES (@ownerId, @licensePlate, @entryTime, @exitTime, @fee, @status)";
                                    MySqlCommand historyCmd = new MySqlCommand(historyQuery, conn);
                                    historyCmd.Parameters.AddWithValue("@ownerId", ownerId);
                                    historyCmd.Parameters.AddWithValue("@licensePlate", licensePlateD);
                                    historyCmd.Parameters.AddWithValue("@entryTime", entryTimeFromDaily);
                                    historyCmd.Parameters.AddWithValue("@exitTime", exitTime);
                                    historyCmd.Parameters.AddWithValue("@fee", fee);
                                    historyCmd.Parameters.AddWithValue("@status", "Out");
                                    historyCmd.ExecuteNonQuery();

                                    string deleteDailyQuery = "DELETE FROM Daily_Tickets WHERE license_plate_d = @licensePlate AND status = 'Out'";
                                    MySqlCommand deleteDailyCmd = new MySqlCommand(deleteDailyQuery, conn);
                                    deleteDailyCmd.Parameters.AddWithValue("@licensePlate", licensePlate);
                                    int deleteRowsAffected = deleteDailyCmd.ExecuteNonQuery();

                                    if (deleteRowsAffected == 0)
                                    {
                                        MessageBox.Show("Không thể xóa bản ghi sau khi cập nhật!", "Thông báo");
                                    }
                                }
                                else
                                {
                                    reader.Close();
                                    MessageBox.Show("Không tìm thấy bản ghi xe vào tương ứng!", "Thông báo");
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi cập nhật thông tin xe ra: {ex.Message}", "Lỗi");
            }
        }
        #endregion

        #region Helper Methods
        private decimal CalculateParkingFee(double hours)
        {
            int periods = (int)Math.Ceiling(hours / 3.0);
            return periods * 10000;
        }

        private (string, Mat?) RecognizeLicensePlate(Mat? frame, string mode)
        {
            if (frame == null || frame.IsDisposed || _onnxSession == null)
            {
                SaveResult(null, null, mode, "no_frame_or_model");
                return ("Unknown", null);
            }

            try
            {
                Mat resized = new Mat();
                Cv2.Resize(frame, resized, new OpenCvSharp.Size(640, 640));
                float[] inputData = ImageToFloatArray(resized);
                var inputTensor = new DenseTensor<float>(inputData, new[] { 1, 3, 640, 640 });

                var inputs = new List<NamedOnnxValue> { NamedOnnxValue.CreateFromTensor("images", inputTensor) };
                using var results = _onnxSession.Run(inputs);
                var output = results.First().AsTensor<float>();

                var boxes = ProcessYoloOutput(output, frame.Width, frame.Height);

                if (boxes.Any())
                {
                    var bestBox = boxes.OrderByDescending(b => b.Confidence).First();
                    var rect = new OpenCvSharp.Rect(
                        (int)bestBox.X,
                        (int)bestBox.Y,
                        (int)bestBox.Width,
                        (int)bestBox.Height
                    );

                    rect.X = Math.Max(0, rect.X);
                    rect.Y = Math.Max(0, rect.Y);
                    rect.Width = Math.Min(frame.Width - rect.X, rect.Width);
                    rect.Height = Math.Min(frame.Height - rect.Y, rect.Height);

                    if (rect.Width <= 0 || rect.Height <= 0)
                    {
                        SaveResult(frame, null, mode, "invalid_rect");
                        return ("Invalid Rect", null);
                    }

                    Mat cropped = new Mat(frame, rect);

                    Mat frameWithBox = frame.Clone();
                    Cv2.Rectangle(frameWithBox, rect, Scalar.Red, 2);

                    string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                    string croppedImagePath = Path.Combine(_resultDir, $"plate_{mode}_{timestamp}.jpg");
                    cropped.SaveImage(croppedImagePath);

                    string outputTextPath = Path.Combine(_resultDir, $"ocr_result_{mode}_{timestamp}.txt");
                    string plateNumber = RunPythonOcr(croppedImagePath, outputTextPath);

                    SaveResult(frameWithBox, cropped, mode, timestamp);

                    frameWithBox.Dispose();
                    return (plateNumber, cropped);
                }

                SaveResult(frame, null, mode, "no_detection");
                return ("Not Detected", null);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error in license plate detection: {ex.Message}", "Error");
                SaveResult(frame, null, mode, "error");
                return ("Error", null);
            }
        }

        private string RunPythonOcr(string imagePath, string outputTextPath)
        {
            try
            {
                using (TcpClient client = new TcpClient())
                {
                    client.Connect("127.0.0.1", 9999);
                    client.ReceiveTimeout = 5000;
                    using (NetworkStream stream = client.GetStream())
                    {
                        var request = new { image_path = imagePath, output_text_path = outputTextPath };
                        string jsonRequest = JsonConvert.SerializeObject(request);
                        byte[] requestData = Encoding.UTF8.GetBytes(jsonRequest);
                        stream.Write(requestData, 0, requestData.Length);

                        byte[] buffer = new byte[4096];
                        int bytesRead = stream.Read(buffer, 0, buffer.Length);
                        string jsonResponse = Encoding.UTF8.GetString(buffer, 0, bytesRead);

                        string logPath = Path.Combine(_resultDir, "ocr_log.txt");
                        File.AppendAllText(logPath, $"[{DateTime.Now}] Response: {jsonResponse}\n");

                        OcrResponse? response = JsonConvert.DeserializeObject<OcrResponse>(jsonResponse);

                        if (response == null)
                        {
                            MessageBox.Show("Failed to parse OCR response.", "Error");
                            return "OCR Failed";
                        }

                        if (response.Status == "success")
                        {
                            return response.PlateText ?? "No Text Detected";
                        }
                        else
                        {
                            MessageBox.Show($"Python OCR failed: {response.Message ?? "Unknown error"}", "Error");
                            return "OCR Failed";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error running Python OCR: {ex.Message}", "Error");
                return "OCR Error";
            }
        }

        private float[] ImageToFloatArray(Mat image)
        {
            int width = image.Width;
            int height = image.Height;
            float[] result = new float[3 * width * height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    var pixel = image.Get<Vec3b>(y, x);
                    result[0 * height * width + y * width + x] = pixel[2] / 255.0f;
                    result[1 * height * width + y * width + x] = pixel[1] / 255.0f;
                    result[2 * height * width + y * width + x] = pixel[0] / 255.0f;
                }
            }
            return result;
        }

        private List<(float X, float Y, float Width, float Height, float Confidence)> ProcessYoloOutput(Tensor<float> output, int origWidth, int origHeight)
        {
            var boxes = new List<(float X, float Y, float Width, float Height, float Confidence)>();
            int numProposals = output.Dimensions[2];
            float scaleX = origWidth / 640.0f;
            float scaleY = origHeight / 640.0f;

            for (int i = 0; i < numProposals; i++)
            {
                float confidence = output[0, 4, i];
                if (confidence > 0.5f)
                {
                    float x = output[0, 0, i] * scaleX;
                    float y = output[0, 1, i] * scaleY;
                    float w = output[0, 2, i] * scaleX;
                    float h = output[0, 3, i] * scaleY;

                    float xMin = x - w / 2;
                    float yMin = y - h / 2;

                    boxes.Add((xMin, yMin, w, h, confidence));
                }
            }

            return boxes;
        }

        private void SaveResult(Mat? fullFrame, Mat? croppedPlate, string mode, string suffix)
        {
            try
            {
                string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                if (fullFrame != null && !fullFrame.IsDisposed)
                {
                    string fullPath = Path.Combine(_resultDir, $"frame_{mode}_{suffix}.jpg");
                    fullFrame.SaveImage(fullPath);
                }
                if (croppedPlate != null && !croppedPlate.IsDisposed)
                {
                    string cropPath = Path.Combine(_resultDir, $"plate_{mode}_{suffix}.jpg");
                    croppedPlate.SaveImage(cropPath);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to save result: {ex.Message}", "Error");
            }
        }
        #endregion
    }

    public static class OpenCvSharpExtensions
    {
        public static BitmapSource ToBitmapSource(this Mat mat)
        {
            using var stream = mat.ToMemoryStream();
            var bitmap = new System.Drawing.Bitmap(stream);
            var hBitmap = bitmap.GetHbitmap();
            var source = System.Windows.Interop.Imaging.CreateBitmapSourceFromHBitmap(
                hBitmap, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            DeleteObject(hBitmap);
            bitmap.Dispose();
            return source;
        }

        [System.Runtime.InteropServices.DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);
    }
}