using Planer.Services;
using System.Printing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace Planer.Page
{
    public partial class LoginPage 
    {
        public LoginPage() { InitializeComponent();
            LoginBox.Focus();
        }
        private void Field_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter) return;

            if (sender == LoginBox)
            {
                e.Handled = true;
                PassBox.Focus();
                return;
            }

            if (sender == PassBox)
            {
                e.Handled = true;
                Login_Click(Login, new RoutedEventArgs());
            }
        }
        private void Login_Click(object sender, RoutedEventArgs e)
        {

            var user = DatabaseService.Login(LoginBox.Text.Trim(), PassBox.Password);
            if (user == null) { Msg.Text = "Неверный логин или пароль"; return; }

            Session.CurrentUser = user;
            Session.CurrentPersona = user.IdPersona is int pid
                ? DatabaseService.GetPersona(pid)
                : null;

            if (Window.GetWindow(this) is MainWindow mw)
                mw.ShowAfterLogin();
        }

        private void Register_Click(object sender, RoutedEventArgs e)
        {
            var login = LoginBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(login)) { Msg.Text = "Введи логин"; return; }

            if (DatabaseService.UserExists(login))
            {
                Msg.Text = "Такой логин уже занят";
                return;
            }

            DatabaseService.Register(login, PassBox.Password);
            Msg.Text = "Аккаунт создан";
            Login_Click(Login, new RoutedEventArgs());
        }
    }
}