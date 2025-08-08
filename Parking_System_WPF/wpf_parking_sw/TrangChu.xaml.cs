using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace wpf_parking_sw
{
    /// <summary>
    /// Interaction logic for TrangChu.xaml
    /// </summary>
    public partial class TrangChu : Window
    {
        public TrangChu()
        {
            InitializeComponent();
        }

        private void btnMayGiuXe_Click(object sender, RoutedEventArgs e)
        {
            GiamSat_Wd gsWindow = new GiamSat_Wd();
            gsWindow.Show(); // Hiển thị cửa sổ đăng ký
            this.Close();          // Đóng MainWindow
        }

        private void btnMayQuanLy_Click(object sender, RoutedEventArgs e)
        {
            QuanLy_Wd registerWindow = new QuanLy_Wd();
            registerWindow.Show(); // Hiển thị cửa sổ đăng ký
            this.Close();          // Đóng MainWindow
        }
        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            MainWindow loginWindow = new MainWindow();
            loginWindow.Show(); // Hiển thị cửa sổ đăng nhập
            this.Close();       // Đóng MainWindow ngay lập tức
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
