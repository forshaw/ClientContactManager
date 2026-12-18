using System.ComponentModel.DataAnnotations;

namespace ClientContactManager.Models
{
    public class Client
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Client name is required.")]
        [StringLength(150)]
        public string Name { get; set; } = string.Empty;

        [StringLength(6)]
        public string ClientCode { get; set; } = string.Empty;

        public ICollection<ClientContact> ClientContacts
            { get; set; } = new List<ClientContact>();
    }
}