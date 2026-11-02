using System.Windows;
using lab2_demo_191026.Models;
using lab2_demo_191026.Services;
using lab2_demo_191026.ViewModels;
using lab2_demo_191026.Views;

namespace lab2_demo_191026
{
    /// <summary>
    /// Точка входа приложения. Здесь выполняется переход между экраном
    /// авторизации и каталогом товаров.
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            ShutdownMode = ShutdownMode.OnLastWindowClose;
            ShowLogin();
        }

        public void ShowLogin()
        {
            var viewModel = new LoginViewModel(new SqlAuthService(DatabaseConfig.ConnectionString));
            var window = new LoginWindow(viewModel);

            viewModel.LoginSucceeded += (sender, user) =>
            {
                ShowCatalog(user);
                window.Close();
            };

            MainWindow = window;
            window.Show();
        }

        public void ShowCatalog(User user)
        {
            var viewModel = new ProductsViewModel(new SqlProductService(DatabaseConfig.ConnectionString), user);
            var window = new MainWindow(viewModel);

            viewModel.LogoutRequested += (sender, args) =>
            {
                ShowLogin();
                window.Close();
            };

            MainWindow = window;
            window.Show();
        }
    }
}
