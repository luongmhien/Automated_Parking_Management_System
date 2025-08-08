using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;
using OpenCvSharp;

namespace wpf_parking_sw
{
    public partial class CaiDat_Pg : Page
    {
        private VideoCapture? _capture;
        private List<(int Index, string Name)>? _webcamList;

        public CaiDat_Pg()
        {
            InitializeComponent();
            InitializeWebcams();
        }

        private void InitializeWebcams()
        {
            try
            {
                _webcamList = new List<(int Index, string Name)>();
                // Enumerate available webcams
                for (int i = 0; i < 10; i++) // Check up to 10 devices
                {
                    using (var tempCapture = new VideoCapture(i, VideoCaptureAPIs.DSHOW))
                    {
                        if (tempCapture.IsOpened())
                        {
                            string name = $"Webcam {i}";
                            _webcamList.Add((i, name));
                            tempCapture.Release();
                        }
                    }
                }

                // Populate WebcamComboBox
                WebcamComboBox.ItemsSource = _webcamList.Select(w => w.Name).ToList();
                if (_webcamList?.Any() == true)
                {
                    // Select the webcam stored in WebcamSettings or default to first
                    int selectedIndex = _webcamList.FindIndex(w => w.Index == CaiDatWebcame_Class.SelectedWebcamIndex);
                    WebcamComboBox.SelectedIndex = selectedIndex >= 0 ? selectedIndex : 0;
                }
                else
                {
                    MessageBox.Show("Không tìm thấy webcam!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }

                // Set default resolution in ComboBox
                string currentResolution = $"{CaiDatWebcame_Class.FrameWidth}x{CaiDatWebcame_Class.FrameHeight}";
                var resolutionItem = ResolutionComboBox.Items.OfType<ComboBoxItem>()
                    .FirstOrDefault(item => item.Content.ToString() == currentResolution);
                if (resolutionItem != null)
                {
                    ResolutionComboBox.SelectedItem = resolutionItem;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi khởi tạo webcam: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void TestWebcamSettings(int deviceIndex, int width, int height)
        {
            try
            {
                _capture?.Dispose();
                _capture = new VideoCapture(deviceIndex, VideoCaptureAPIs.DSHOW);
                if (!_capture.IsOpened())
                {
                    MessageBox.Show($"Không thể mở webcam {deviceIndex}!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                _capture.FrameWidth = width;
                _capture.FrameHeight = height;
                _capture.Fps = CaiDatWebcame_Class.Fps;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi kiểm tra webcam: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ResolutionComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ResolutionComboBox.SelectedItem == null) return;

            try
            {
                var selectedResolution = (ResolutionComboBox.SelectedItem as ComboBoxItem)?.Content.ToString();
                if (string.IsNullOrEmpty(selectedResolution)) return;

                var parts = selectedResolution.Split('x');
                if (parts.Length != 2 || !int.TryParse(parts[0], out int width) || !int.TryParse(parts[1], out int height))
                {
                    MessageBox.Show("Định dạng độ phân giải không hợp lệ!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Update WebcamSettings
                CaiDatWebcame_Class.FrameWidth = width;
                CaiDatWebcame_Class.FrameHeight = height;

                // Test the new settings
                if (_webcamList?.Any() == true) // Added null check for _webcamList (Fixes CS8604)
                {
                    TestWebcamSettings(CaiDatWebcame_Class.SelectedWebcamIndex, width, height);
                    MessageBox.Show($"Đã thiết lập độ phân giải: {width}x{height}", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi thay đổi độ phân giải: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void WebcamComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (WebcamComboBox.SelectedIndex < 0) return;

            try
            {
                if (_webcamList == null) // Added null check for _webcamList (Fixes CS8602)
                {
                    MessageBox.Show("Danh sách webcam chưa được khởi tạo!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var selectedWebcam = _webcamList[WebcamComboBox.SelectedIndex];
                CaiDatWebcame_Class.SelectedWebcamIndex = selectedWebcam.Index;

                // Test the new webcam with current resolution
                TestWebcamSettings(selectedWebcam.Index, CaiDatWebcame_Class.FrameWidth, CaiDatWebcame_Class.FrameHeight);
                MessageBox.Show($"Đã chọn webcam: {selectedWebcam.Name}", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi chọn webcam: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                _capture?.Dispose();
                var trangChu = new TrangChu();
                NavigationService?.Navigate(trangChu);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi đăng xuất: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        protected void OnNavigatedFrom(NavigationEventArgs e)
        {
            _capture?.Dispose();
        }
    }
}