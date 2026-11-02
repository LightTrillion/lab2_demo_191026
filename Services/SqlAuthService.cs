using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using lab2_demo_191026.Models;

namespace lab2_demo_191026.Services
{
    public class SqlAuthService : IAuthService
    {
        private readonly string _connectionString;

        public SqlAuthService(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("Не задана строка подключения.", "connectionString");
            }

            _connectionString = connectionString;
        }

        public IReadOnlyList<Role> GetRoles()
        {
            var roles = new List<Role>();

            const string sql = @"
                SELECT [RoleId], [Name]
                FROM dbo.[Roles]
                ORDER BY [Name]";

            using (var connection = new SqlConnection(_connectionString))
            using (var command = new SqlCommand(sql, connection))
            {
                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        roles.Add(new Role
                        {
                            RoleId = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                            Name = reader.IsDBNull(1) ? string.Empty : Convert.ToString(reader.GetValue(1))
                        });
                    }
                }
            }

            return roles;
        }

        public User Authenticate(string login, string password, int roleId)
        {
            const string sql = @"
                SELECT TOP (1)
                       u.[UserId],
                       u.[FullName],
                       u.[Login],
                       u.[RoleId],
                       r.[Name] AS [RoleName]
                FROM dbo.[Users] AS u
                LEFT JOIN dbo.[Roles] AS r ON r.[RoleId] = u.[RoleId]
                WHERE LTRIM(RTRIM(CAST(u.[Login] AS NVARCHAR(255)))) = @login
                  AND LTRIM(RTRIM(CAST(u.[Password] AS NVARCHAR(255)))) = @password
                  AND TRY_CAST(u.[RoleId] AS INT) = @roleId";

            using (var connection = new SqlConnection(_connectionString))
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@login", SqlDbType.NVarChar, 255).Value = login;
                command.Parameters.Add("@password", SqlDbType.NVarChar, 255).Value = password;
                command.Parameters.Add("@roleId", SqlDbType.Int).Value = roleId;

                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return null;
                    }

                    return new User
                    {
                        UserId = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                        FullName = reader.IsDBNull(1) ? string.Empty : Convert.ToString(reader.GetValue(1)),
                        Login = reader.IsDBNull(2) ? string.Empty : Convert.ToString(reader.GetValue(2)),
                        RoleId = reader.IsDBNull(3) ? 0 : Convert.ToInt32(reader.GetValue(3)),
                        RoleName = reader.IsDBNull(4) ? string.Empty : Convert.ToString(reader.GetValue(4))
                    };
                }
            }
        }
    }
}
