using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Threading;
using lab2_demo_191026.Commands;
using lab2_demo_191026.Models;
using lab2_demo_191026.Services;

namespace lab2_demo_191026.ViewModels
{
    public class LoginViewModel : ViewModelBase
    {
        private const int MaxFailedAttempts = 3;
        private const int LockSeconds = 60;

        private readonly IAuthService _authService;
        private readonly Random _random = new Random();
        private readonly DispatcherTimer _lockTimer;

        private Role _selectedRole;
        private string _login;
        private string _password;
        private string _captchaQuestion;
        private string _captchaAnswer;
        private bool _isCaptchaVisible;
        private string _statusMessage;
        private StatusKind _statusKind;
        private int _failedAttempts;
        private int _secondsRemaining;
        private int _captchaCorrectAnswer;

        public LoginViewModel(IAuthService authService)
        {
            if (authService == null)
            {
                throw new ArgumentNullException("authService");
            }

            _authService = authService;
            _login = string.Empty;
            _password = string.Empty;
            _statusMessage = string.Empty;

            Roles = new ObservableCollection<Role>();
            CaptchaOptions = new ObservableCollection<int>();

            _lockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _lockTimer.Tick += OnLockTimerTick;

            LoginCommand = new AsyncRelayCommand(LoginAsync, CanLogin);
            RefreshCaptchaCommand = new RelayCommand(parameter => GenerateCaptcha());

            LoadRoles();
        }

        public event EventHandler<User> LoginSucceeded;

        public ObservableCollection<Role> Roles { get; private set; }

        public ObservableCollection<int> CaptchaOptions { get; private set; }

        public AsyncRelayCommand LoginCommand { get; private set; }

        public RelayCommand RefreshCaptchaCommand { get; private set; }

        public Role SelectedRole
        {
            get { return _selectedRole; }
            set { SetProperty(ref _selectedRole, value); }
        }

        public string Login
        {
            get { return _login; }
            set { SetProperty(ref _login, value); }
        }

        public string Password
        {
            get { return _password; }
            set { SetProperty(ref _password, value); }
        }

        public string CaptchaQuestion
        {
            get { return _captchaQuestion; }
            set { SetProperty(ref _captchaQuestion, value); }
        }

        public string CaptchaAnswer
        {
            get { return _captchaAnswer; }
            set { SetProperty(ref _captchaAnswer, value); }
        }

        public bool IsCaptchaVisible
        {
            get { return _isCaptchaVisible; }
            set { SetProperty(ref _isCaptchaVisible, value); }
        }

        public string StatusMessage
        {
            get { return _statusMessage; }
            set { SetProperty(ref _statusMessage, value); }
        }

        public StatusKind StatusKind
        {
            get { return _statusKind; }
            set { SetProperty(ref _statusKind, value); }
        }

        public string LoginButtonText
        {
            get
            {
                if (_lockTimer.IsEnabled)
                {
                    return string.Format("Заблокировано ({0} с)", _secondsRemaining);
                }

                return "Войти";
            }
        }

        private void LoadRoles()
        {
            try
            {
                foreach (Role role in _authService.GetRoles())
                {
                    Roles.Add(role);
                }

                SelectedRole = Roles.FirstOrDefault();

                if (Roles.Count == 0)
                {
                    SetStatus("В базе данных не найдено ни одной роли.", StatusKind.Error);
                }
            }
            catch (Exception ex)
            {
                SetStatus("Не удалось загрузить роли. Проверьте подключение к БД. " + ex.Message,
                    StatusKind.Error);
            }
        }

        private bool CanLogin(object parameter)
        {
            return !_lockTimer.IsEnabled && SelectedRole != null;
        }

        private async Task LoginAsync(object parameter)
        {
            SetStatus(string.Empty, StatusKind.None);

            if (SelectedRole == null)
            {
                SetStatus("Выберите роль.", StatusKind.Error);
                return;
            }

            string login = (Login ?? string.Empty).Trim();
            string password = Password ?? string.Empty;

            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
            {
                SetStatus("Введите логин и пароль.", StatusKind.Error);
                return;
            }

            if (IsCaptchaVisible && !IsCaptchaCorrect())
            {
                RegisterFailure("Неверный код подтверждения.");
                return;
            }

            try
            {
                User user = await Task.Run(
                    () => _authService.Authenticate(login, password, SelectedRole.RoleId));

                if (user == null)
                {
                    RegisterFailure("Неверный логин, пароль или выбранная роль.");
                    return;
                }

                _failedAttempts = 0;
                IsCaptchaVisible = false;
                SetStatus("Вход выполнен успешно.", StatusKind.Success);

                EventHandler<User> handler = LoginSucceeded;

                if (handler != null)
                {
                    handler(this, user);
                }
            }
            catch (Exception ex)
            {
                SetStatus("Ошибка работы с БД: " + ex.Message, StatusKind.Error);
            }
        }

        private bool IsCaptchaCorrect()
        {
            int answer;

            return int.TryParse((CaptchaAnswer ?? string.Empty).Trim(), out answer)
                   && answer == _captchaCorrectAnswer;
        }

        private void RegisterFailure(string message)
        {
            _failedAttempts++;
            IsCaptchaVisible = true;
            GenerateCaptcha();

            if (_failedAttempts >= MaxFailedAttempts)
            {
                SetStatus(message + " Превышен лимит попыток. Вход заблокирован на 1 минуту.",
                    StatusKind.Error);
                LockLogin();
                return;
            }

            SetStatus(
                string.Format("{0} Осталось попыток: {1}. Введите код подтверждения.",
                    message,
                    MaxFailedAttempts - _failedAttempts),
                StatusKind.Error);
        }

        private void LockLogin()
        {
            _secondsRemaining = LockSeconds;
            _lockTimer.Start();

            LoginCommand.RaiseCanExecuteChanged();
            OnPropertyChanged("LoginButtonText");
        }

        private void OnLockTimerTick(object sender, EventArgs e)
        {
            _secondsRemaining--;

            if (_secondsRemaining > 0)
            {
                OnPropertyChanged("LoginButtonText");
                return;
            }

            _lockTimer.Stop();
            _failedAttempts = 0;
            IsCaptchaVisible = false;
            CaptchaAnswer = string.Empty;

            LoginCommand.RaiseCanExecuteChanged();
            OnPropertyChanged("LoginButtonText");

            SetStatus("Блокировка снята. Можно повторить вход.", StatusKind.Info);
        }

        private void GenerateCaptcha()
        {
            int a = _random.Next(1, 10);
            int b = _random.Next(1, 10);

            _captchaCorrectAnswer = a + b;
            CaptchaQuestion = string.Format("Сколько будет {0} + {1}?", a, b);
            CaptchaAnswer = string.Empty;

            var options = new System.Collections.Generic.HashSet<int>();
            options.Add(_captchaCorrectAnswer);

            while (options.Count < 4)
            {
                int candidate = _captchaCorrectAnswer + _random.Next(-5, 6);

                if (candidate > 0)
                {
                    options.Add(candidate);
                }
            }

            CaptchaOptions.Clear();

            foreach (int option in options.OrderBy(x => _random.Next()))
            {
                CaptchaOptions.Add(option);
            }
        }

        private void SetStatus(string message, StatusKind kind)
        {
            StatusMessage = message;
            StatusKind = kind;
        }
    }
}
