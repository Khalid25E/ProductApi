namespace ProductsApi.Models
{
    public class CustomerPayment
    {
        public int Id { get; set; }

        public int StoreId { get; set; }

        public Store? Store { get; set; }

        public int CustomerId { get; set; }

        public Customer? Customer { get; set; }

        public int? InvoiceId { get; set; }

        public Invoice? Invoice { get; set; }

        public decimal Amount { get; set; }

        public string? Notes { get; set; }

        public string? ReceivedByUserId { get; set; }

        public DateTime PaidAt { get; set; } = DateTime.UtcNow;
    }
}
