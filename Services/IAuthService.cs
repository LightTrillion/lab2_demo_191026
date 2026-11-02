using System.Collections.Generic;
using lab2_demo_191026.Models;

namespace lab2_demo_191026.Services
{
    public interface IAuthService
    {
        IReadOnlyList<Role> GetRoles();

        User Authenticate(string login, string password, int roleId);
    }
}
