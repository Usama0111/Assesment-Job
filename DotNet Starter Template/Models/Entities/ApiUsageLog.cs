using System.ComponentModel.DataAnnotations;

namespace DotNet_Starter_Template.Models.Entities
{
    public class ApiUsageLog
    {
        public long Id { get; set; }

        public Guid CustomerId { get; set; }

        public Customer? Customer { get; set; }

        /// <summary>
        /// Optional user identifier provided by the calling system.
        /// </summary>
        [StringLength(100)]
        public string? UserId { get; set; }

        [Required]
        [StringLength(200)]
        public string Endpoint { get; set; } = string.Empty;

        public DateTime TimestampUtc { get; set; }
    }
}

