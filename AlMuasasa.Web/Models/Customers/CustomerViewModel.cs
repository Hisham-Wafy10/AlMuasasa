namespace AlMuasasa.Web.Models.Customers
{
    /// <summary>
    /// ViewModel for displaying customer information
    /// </summary>
    public class CustomerViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public string PhoneNumber { get; set; } = null!;
        public string? Email { get; set; }
        public string? Address { get; set; }
        public string? Notes { get; set; }
        public decimal CurrentBalance { get; set; }
    }
}
