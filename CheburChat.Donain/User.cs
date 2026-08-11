using CheburChat.Donain;
using System.ComponentModel.DataAnnotations;

namespace CheburChat.Donain
{
    public class User : BaseEntity
    {
        public string UserName { get; set; } = "TestUser";
        public string? Email { get; set; }
        public string? Bio { get; set; }
    }

    public class Pivo : BaseEntity
    {
<<<<<<< HEAD
        public string РУССКОЕНАЗВАНИЕ { get; set; }

        public void sas()
        {
            bool a; //aaa
        }
=======
        public str{ get; set; }
>>>>>>> e17820f60253e60e654e39426087a10f4f71daee
    }
}