using System.Windows;
using System.Windows.Controls;

namespace lab2_demo_191026.Behaviors
{
    /// <summary>
    /// Позволяет привязать PasswordBox.Password к ViewModel без нарушения MVVM.
    /// </summary>
    public static class PasswordBoxHelper
    {
        public static readonly DependencyProperty BoundPasswordProperty =
            DependencyProperty.RegisterAttached(
                "BoundPassword",
                typeof(string),
                typeof(PasswordBoxHelper),
                new FrameworkPropertyMetadata(
                    null,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    OnBoundPasswordChanged));

        private static readonly DependencyProperty UpdatingPasswordProperty =
            DependencyProperty.RegisterAttached(
                "UpdatingPassword",
                typeof(bool),
                typeof(PasswordBoxHelper),
                new PropertyMetadata(false));

        static PasswordBoxHelper()
        {
            EventManager.RegisterClassHandler(
                typeof(PasswordBox),
                FrameworkElement.LoadedEvent,
                new RoutedEventHandler(OnPasswordBoxLoaded));
        }

        private static void OnPasswordBoxLoaded(object sender, RoutedEventArgs e)
        {
            var passwordBox = sender as PasswordBox;

            if (passwordBox == null)
            {
                return;
            }

            // Страховка на случай, если начальное значение привязки совпало
            // со значением по умолчанию и callback не был вызван.
            passwordBox.PasswordChanged -= OnPasswordChanged;
            passwordBox.PasswordChanged += OnPasswordChanged;
        }

        public static string GetBoundPassword(DependencyObject element)
        {
            return (string)element.GetValue(BoundPasswordProperty);
        }

        public static void SetBoundPassword(DependencyObject element, string value)
        {
            element.SetValue(BoundPasswordProperty, value);
        }

        private static void OnBoundPasswordChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
        {
            var passwordBox = element as PasswordBox;

            if (passwordBox == null)
            {
                return;
            }

            passwordBox.PasswordChanged -= OnPasswordChanged;

            if (!GetUpdatingPassword(passwordBox))
            {
                passwordBox.Password = (string)e.NewValue ?? string.Empty;
            }

            passwordBox.PasswordChanged += OnPasswordChanged;
        }

        private static void OnPasswordChanged(object sender, RoutedEventArgs e)
        {
            var passwordBox = (PasswordBox)sender;

            SetUpdatingPassword(passwordBox, true);
            SetBoundPassword(passwordBox, passwordBox.Password);
            SetUpdatingPassword(passwordBox, false);
        }

        private static bool GetUpdatingPassword(DependencyObject element)
        {
            return (bool)element.GetValue(UpdatingPasswordProperty);
        }

        private static void SetUpdatingPassword(DependencyObject element, bool value)
        {
            element.SetValue(UpdatingPasswordProperty, value);
        }
    }
}
