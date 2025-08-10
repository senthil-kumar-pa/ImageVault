using System.Windows;

namespace ImageVault
{
    public partial class LoginWindow : Window
    {
        // WARNING: hardcoded master secret as requested. This is insecure for production.
        private const string HardcodedMasterPassword = "1234"; // change me

        public LoginWindow()
        {
            InitializeComponent();
        }

        private void OnLoginClick(object sender, RoutedEventArgs e)
        {
            var pw = PasswordBox.Password ?? string.Empty;
            if (pw == HardcodedMasterPassword)
            {
                var main = new MainWindow(pw);
                main.Show();
                this.Close();
            }
            else
            {
                MessageBox.Show("Incorrect password.", "Login failed", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void OnCancel(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}