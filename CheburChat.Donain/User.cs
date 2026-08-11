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
        public string РУССКОЕНАЗВАНИЕ { get; set; }

        public void sas()
        {
            bool a; //aaa
        }
    }
}