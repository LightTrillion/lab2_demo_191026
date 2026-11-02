using System;
using System.Globalization;
using System.IO;
using System.Windows.Data;

namespace lab2_demo_191026.Converters
{
    /// <summary>
    /// Преобразует имя файла из БД в полный путь к изображению в папке import.
    /// Если файл не найден — возвращает картинку-заглушку.
    /// </summary>
    public class ImagePathConverter : IValueConverter
    {
        private static readonly string ImageFolder =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "import");

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string fileName = value as string;

            if (!string.IsNullOrWhiteSpace(fileName))
            {
                string path = Path.Combine(ImageFolder, fileName);

                if (File.Exists(path))
                {
                    return path;
                }
            }

            string fallback = Path.Combine(ImageFolder, "picture.png");
            return File.Exists(fallback) ? (object)fallback : null;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
