using Microsoft.Win32;
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Planer.Services;

namespace Planer.Page
{
    public partial class AccountPage
    {
        private string? _newPhotoPath;

        public AccountPage()
        {
            InitializeComponent();

            if (Session.CurrentUser != null)
                UsernameBox.Text = Session.CurrentUser.Username ?? "";

            if (Session.CurrentPersona != null)
            {
                NameBox.Text = Session.CurrentPersona.Name;
                if (!string.IsNullOrWhiteSpace(Session.CurrentPersona.PhotoLink) &&
                    File.Exists(Session.CurrentPersona.PhotoLink))
                {
                    Preview.Source = new BitmapImage(new Uri(Session.CurrentPersona.PhotoLink));
                }
            }
        }

        private void PickPhoto_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Filter = "Изображения|*.png;*.jpg;*.jpeg;*.bmp"
            };
            if (dlg.ShowDialog() == true)
            {
                _newPhotoPath = dlg.FileName;
                Preview.Source = new BitmapImage(new Uri(_newPhotoPath));
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (Session.CurrentUser == null || Session.CurrentPersona == null) return;

            string? finalPhoto = Session.CurrentPersona.PhotoLink;
            if (_newPhotoPath != null)
            {
                var dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Avatars");
                Directory.CreateDirectory(dir);
                var dest = Path.Combine(dir,
                    $"persona_{Session.CurrentPersona.IdPersona}_{DateTime.Now.Ticks}{Path.GetExtension(_newPhotoPath)}");
                File.Copy(_newPhotoPath, dest, overwrite: true);
                finalPhoto = dest;
            }

            Session.CurrentPersona.Name = NameBox.Text;
            Session.CurrentPersona.PhotoLink = finalPhoto;
            DatabaseService.UpdatePersona(Session.CurrentPersona);

            Session.CurrentUser.Username = UsernameBox.Text.Trim();
            DatabaseService.UpdateUsername(Session.CurrentUser.IdProfile, Session.CurrentUser.Username);

            if (Window.GetWindow(this) is MainWindow mw) mw.RefreshAvatar();

            Msg.Text = "Сохранено";
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            Session.CurrentUser = null;
            Session.CurrentPersona = null;

            if (Window.GetWindow(this) is MainWindow mw)
                mw.HideAfterLogout();
        }
    }
}