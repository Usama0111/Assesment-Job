using System.ComponentModel.DataAnnotations;

namespace DotNet_Starter_Template.Models.Entities
{
    public class Tier
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Maximum successful requests allowed per month for this tier.
        /// </summary>
        public int MonthlyQuota { get; set; }

        /// <summary>
        /// Maximum requests allowed per second for this tier.
        /// </summary>
        public int RateLimitPerSecond { get; set; }

        /// <summary>
        /// Fixed monthly subscription price for this tier.
        /// </summary>
        [Range(0, double.MaxValue)]
        public decimal MonthlyPrice { get; set; }

        public bool IsActive { get; set; } = true;
    }
}

