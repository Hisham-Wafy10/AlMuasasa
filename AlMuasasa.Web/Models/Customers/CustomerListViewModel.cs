namespace AlMuasasa.Web.Models.Customers
{
    /// <summary>
    /// ViewModel for customer list page
    /// </summary>
    public class CustomerListViewModel
    {
        public List<CustomerViewModel> Customers { get; set; } = new();
    }
}
