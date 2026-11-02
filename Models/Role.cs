namespace lab2_demo_191026.Models
{
    public class Role
    {
        public int RoleId { get; set; }

        public string Name { get; set; }

        public Role()
        {
            Name = string.Empty;
        }

        public override string ToString()
        {
            return Name;
        }
    }
}
