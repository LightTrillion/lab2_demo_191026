using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using lab2_demo_191026.Models;

namespace lab2_demo_191026.Services
{
    public class SqlProductService : IProductService
    {
        private readonly string _connectionString;

        public SqlProductService(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("Не задана строка подключения.", "connectionString");
            }

            _connectionString = connectionString;
        }

        public IReadOnlyList<Product> GetProducts()
        {
            var products = new List<Product>();

            const string sql = @"
                SELECT [Артикул],
                       [Наименование товара],
                       [Единица измерения],
                       [Цена],
                       [Поставщик],
                       [Производитель],
                       [Категория товара],
                       [Действующая скидка],
                       [Кол-во на складе],
                       [Описание товара],
                       [Фото]
                FROM dbo.[Tovar]
                ORDER BY [Наименование товара]";

            using (var connection = new SqlConnection(_connectionString))
            using (var command = new SqlCommand(sql, connection))
            {
                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        products.Add(new Product
                        {
                            Article = GetString(reader, 0),
                            Name = GetString(reader, 1),
                            Unit = GetString(reader, 2),
                            Price = GetDecimal(reader, 3),
                            Supplier = GetString(reader, 4),
                            Manufacturer = GetString(reader, 5),
                            Category = GetString(reader, 6),
                            Discount = GetDecimal(reader, 7),
                            Stock = (int)Math.Round(GetDecimal(reader, 8)),
                            Description = GetString(reader, 9),
                            PhotoFileName = GetString(reader, 10)
                        });
                    }
                }
            }

            return products;
        }

        public void AddProduct(Product product)
        {
            if (product == null)
            {
                throw new ArgumentNullException("product");
            }

            const string sql = @"
                INSERT INTO dbo.[Tovar]
                    ([Артикул], [Наименование товара], [Единица измерения], [Цена],
                     [Поставщик], [Производитель], [Категория товара], [Действующая скидка],
                     [Кол-во на складе], [Описание товара], [Фото])
                VALUES
                    (@article, @name, @unit, @price,
                     @supplier, @manufacturer, @category, @discount,
                     @stock, @description, @photo)";

            using (var connection = new SqlConnection(_connectionString))
            using (var command = new SqlCommand(sql, connection))
            {
                FillParameters(command, product);
                connection.Open();
                command.ExecuteNonQuery();
            }
        }

        public void UpdateProduct(string originalArticle, Product product)
        {
            if (product == null)
            {
                throw new ArgumentNullException("product");
            }

            if (string.IsNullOrWhiteSpace(originalArticle))
            {
                throw new ArgumentException("Не указан артикул изменяемого товара.", "originalArticle");
            }

            const string sql = @"
                UPDATE dbo.[Tovar]
                   SET [Артикул] = @article,
                       [Наименование товара] = @name,
                       [Единица измерения] = @unit,
                       [Цена] = @price,
                       [Поставщик] = @supplier,
                       [Производитель] = @manufacturer,
                       [Категория товара] = @category,
                       [Действующая скидка] = @discount,
                       [Кол-во на складе] = @stock,
                       [Описание товара] = @description,
                       [Фото] = @photo
                 WHERE [Артикул] = @originalArticle";

            using (var connection = new SqlConnection(_connectionString))
            using (var command = new SqlCommand(sql, connection))
            {
                FillParameters(command, product);
                command.Parameters.AddWithValue("@originalArticle", originalArticle.Trim());
                connection.Open();

                int affected = command.ExecuteNonQuery();
                if (affected == 0)
                {
                    throw new InvalidOperationException("Товар для изменения не найден.");
                }
            }
        }

        public void DeleteProduct(string article)
        {
            if (string.IsNullOrWhiteSpace(article))
            {
                throw new ArgumentException("Не указан артикул товара.", "article");
            }

            const string sql = @"DELETE FROM dbo.[Tovar] WHERE [Артикул] = @article";

            using (var connection = new SqlConnection(_connectionString))
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.AddWithValue("@article", article.Trim());
                connection.Open();

                int affected = command.ExecuteNonQuery();
                if (affected == 0)
                {
                    throw new InvalidOperationException("Товар для удаления не найден.");
                }
            }
        }

        private static void FillParameters(SqlCommand command, Product product)
        {
            command.Parameters.AddWithValue("@article", (product.Article ?? string.Empty).Trim());
            command.Parameters.AddWithValue("@name", (product.Name ?? string.Empty).Trim());
            command.Parameters.AddWithValue("@unit", (product.Unit ?? string.Empty).Trim());
            command.Parameters.AddWithValue("@price", product.Price);
            command.Parameters.AddWithValue("@supplier", (product.Supplier ?? string.Empty).Trim());
            command.Parameters.AddWithValue("@manufacturer", (product.Manufacturer ?? string.Empty).Trim());
            command.Parameters.AddWithValue("@category", (product.Category ?? string.Empty).Trim());
            command.Parameters.AddWithValue("@discount", product.Discount);
            command.Parameters.AddWithValue("@stock", (decimal)product.Stock);
            command.Parameters.AddWithValue("@description", (product.Description ?? string.Empty).Trim());
            command.Parameters.AddWithValue("@photo", (product.PhotoFileName ?? string.Empty).Trim());
        }

        private static string GetString(SqlDataReader reader, int index)
        {
            return reader.IsDBNull(index) ? string.Empty : Convert.ToString(reader.GetValue(index));
        }

        private static decimal GetDecimal(SqlDataReader reader, int index)
        {
            return reader.IsDBNull(index) ? 0m : Convert.ToDecimal(reader.GetValue(index));
        }
    }
}
