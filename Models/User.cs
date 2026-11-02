namespace lab2_demo_191026.Models
{
    /// <summary>
    /// Авторизованный пользователь.
    /// </summary>
    public class User
    {
        public int UserId { get; set; }

        public string FullName { get; set; }

        public string Login { get; set; }

        public int RoleId { get; set; }

        public string RoleName { get; set; }

        public User()
        {
            FullName = string.Empty;
            Login = string.Empty;
            RoleName = string.Empty;
        }
    }
}
