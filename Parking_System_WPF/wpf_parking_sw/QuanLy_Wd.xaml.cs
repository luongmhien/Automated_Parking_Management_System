using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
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
    /// Interaction logic for QuanLy_Wd.xaml
    /// </summary>
    public partial class QuanLy_Wd : Window
    {
        public QuanLy_Wd()
        {
            InitializeComponent();
        }
        private void User_Click(object sender, RoutedEventArgs e)
        {
            NguoiDung_Pg userPage = new NguoiDung_Pg();
            Window window = new Window
            {
                Content = userPage,
                Title = "Quản lý người dùng",
                Width = 800,
                Height = 600,
                WindowStartupLocation = WindowStartupLocation.CenterScreen
            };
            window.Show();
        }

        // Xử lý nút "Vé tháng"
        private void MonthlyTicket_Click(object sender, RoutedEventArgs e)
        {
            TheThang_Pg monthlyPage = new TheThang_Pg();
            Window window = new Window
            {
                Content = monthlyPage,
                Title = "Quản lý thẻ tháng",
                Width = 800,
                Height = 600,
                WindowStartupLocation = WindowStartupLocation.CenterScreen
            };
            window.Show();
        }

        // Xử lý nút "Vé lượt"
        private void DailyTicket_Click(object sender, RoutedEventArgs e)
        {
            TheLuot_Pg dailyPage = new TheLuot_Pg();
            Window window = new Window
            {
                Content = dailyPage,
                Title = "Quản lý thẻ lượt",
                Width = 800,
                Height = 600,
                WindowStartupLocation = WindowStartupLocation.CenterScreen
            };
            window.Show();
        }

        // Xử lý nút "Xe vào, ra"
        private void VehicleInOut_Click(object sender, RoutedEventArgs e)
        {
            LichSuRaVao_Wd lsrvWindow = new LichSuRaVao_Wd();
            lsrvWindow.Show(); // Hiển thị cửa sổ đăng ký
        }

        // Xử lý nút "Thống kê quẹt thẻ"
        private void CardSwipeStats_Click(object sender, RoutedEventArgs e)
        {
            ThongKe_Pg tkPage = new ThongKe_Pg();
            Window window = new Window
            {
                Content = tkPage,
                Title = "Thống kê",
                Width = 800,
                Height = 600,
                WindowStartupLocation = WindowStartupLocation.CenterScreen
            };
            window.Show();
        }

        // Xử lý nút "Người dùng"
        private void UserManagement_Click(object sender, RoutedEventArgs e)
        {
            CaiDat_Pg cdPage = new CaiDat_Pg();
            Window window = new Window
            {
                Content = cdPage,
                Title = "Cài Đặt",
                Width = 800,
                Height = 600,
                WindowStartupLocation = WindowStartupLocation.CenterScreen
            };
            window.Show();
        }
        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            TrangChu tcWindow = new TrangChu();
            tcWindow.Show(); // Hiển thị cửa sổ đăng ký
            this.Close();          // Đóng MainWindow
        }
    }
}
