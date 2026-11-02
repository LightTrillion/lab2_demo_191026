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
