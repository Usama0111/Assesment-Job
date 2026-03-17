using System.ComponentModel.DataAnnotations;

namespace DotNet_Starter_Template.Models.Entities
{
    public class Customer
    {
        public Guid Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// API key used by external clients to authenticate against the gateway.
        /// </summary>
        [Required]
        [StringLength(128)]
        public string ApiKey { get; set; } = string.Empty;

        /// <summary>
        /// Optional contact email for the customer.
        /// </summary>
        [StringLength(256)]
        public string? Email { get; set; }

        public int TierId { get; set; }

        public Tier? Tier { get; set; }

        public bool IsActive { get; set; } = true;
    }
}

