
namespace Domain.Entities   // IMPORTANT
{
    public class User
    {
        public int Id { get; set; }              // ✔ PRIMARY KEY
        public string Username { get; set; }     // ✔ required for login
        public string Email { get; set; }        // ✔ used as ClaimTypes.Email
        public string PasswordHash { get; set; } // ✔ NOT plain password
        public string Role { get; set; }
    }

}


