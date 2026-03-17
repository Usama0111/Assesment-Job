using System.ComponentModel.DataAnnotations;

namespace DotNet_Starter_Template.Models.Entities
{
    public class MonthlyUsageSummary
    {
        public long Id { get; set; }

        public Guid CustomerId { get; set; }

        public Customer? Customer { get; set; }

        /// <summary>
        /// Month represented by the first day of the month in UTC.
        /// </summary>
        public DateTime MonthUtc { get; set; }

        [Required]
        [StringLength(200)]
        public string Endpoint { get; set; } = string.Empty;

        public int TotalRequests { get; set; }

        [StringLength(50)]
        public string TierName { get; set; } = string.Empty;

        /// <summary>
        /// Fixed monthly price of the tier at the time of calculation.
        /// </summary>
        [Range(0, double.MaxValue)]
        public decimal MonthlyPrice { get; set; }

        /// <summary>
        /// Calculated cost for this customer and endpoint for the month.
        /// For this challenge we keep it equal to MonthlyPrice but schema allows more complex models.
        /// </summary>
        [Range(0, double.MaxValue)]
        public decimal CalculatedCost { get; set; }
    }
}

