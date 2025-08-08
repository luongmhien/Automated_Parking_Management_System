using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace wpf_parking_sw
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        // Sự kiện khi nhấn nút "Đăng ký"
        private void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            DangKy_Wd registerWindow = new DangKy_Wd();
            registerWindow.Show(); // Hiển thị cửa sổ đăng ký
            this.Close();          // Đóng MainWindow
        }

        // Sự kiện khi nhấn nút "Đăng nhập"
        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            DangNhap_Wd dang_nhap = new DangNhap_Wd();
            dang_nhap.Show(); // Hiển thị cửa sổ đăng nhập
            this.Close();       // Đóng MainWindow ngay lập tức
        }
        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxResult result = MessageBox.Show(
                    "Bạn có chắc chắn muốn thoát khỏi phần mềm không?",
                    "Xác nhận thoát",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                Application.Current.Shutdown(); // Đóng toàn bộ ứng dụng
                                                // Hoặc có thể dùng: this.Close(); nếu chỉ muốn đóng cửa sổ hiện tại
            }
        }
        // Cho phép kéo cửa sổ khi không có thanh tiêu đề
        private void Window_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                this.DragMove();
            }
        }

        // Đóng cửa sổ khi nhấn phím Esc (tùy chọn)
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Key == Key.Escape)
            {
                this.Close();
            }
        }
    }
}