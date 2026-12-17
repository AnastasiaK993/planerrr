using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Planer.Services;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using static System.Collections.Specialized.BitVector32;
namespace Planer
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent(); 
            //try
            //{
            //    using var conn = new Microsoft.Data.SqlClient.SqlConnection(
            //        @"Server=localhost\SQLEXPRESS;Database=BDplaner;Trusted_Connection=True;TrustServerCertificate=True;");
            //    conn.Open();
            //    MessageBox.Show("БД подключена!");
            //}
            //catch (Exception ex)
            //{
            //    MessageBox.Show("Ошибка БД: " + ex.Message);
            //}
            MainFrame.Navigate(new Page.LoginPage()); 
            SideMenu.Visibility = Visibility.Collapsed; 
            AvatarButton.Visibility = Visibility.Collapsed;
        }
        public void ShowAfterLogin()
        {
            SideMenu.Visibility = Visibility.Visible;
            AvatarButton.Visibility = Visibility.Visible;
            MainFrame.Navigate(new Page.CalendarPage());
            RefreshAvatar();
        }
        public void HideAfterLogout()
        {
            SideMenu.Visibility = Visibility.Collapsed;
            AvatarButton.Visibility = Visibility.Collapsed;
            AvatarImage.ImageSource = null; 
            MainFrame.Navigate(new Page.LoginPage());
        }
        public void RefreshAvatar()
        {
            var persona = Session.CurrentUser?.IdPersona;
            if (persona == null) return;
            var link = Session.CurrentPersona?.PhotoLink;
            if (!string.IsNullOrWhiteSpace(link) && System.IO.File.Exists(link))
            {
                AvatarImage.ImageSource = new BitmapImage(new Uri(link));
            }
        }
        private void Avatar_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new Page.AccountPage());
        }

        private void ButtonCalendarPage(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new Page.CalendarPage());
        }

        private void ButtonTargetPage(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new Page.TargetPage());
        }

        private void ButtonTaskPage(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new Page.TaskPage());
        }

        private void ButtonPersonaPage(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new Page.PersonaPage());
        }

        private void ButtonHistoryPage(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new Page.HistoryPage());
        }
    }
}