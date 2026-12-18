namespace LAGOON.Models
{
    public class CustomerOrderHistoryViewModel
    {
        public string CustomerName { get; set; } = string.Empty;
        public List<Order> ActiveOrders { get; set; } = new();
        public List<Order> PastOrders { get; set; } = new();
        public int TotalOrdersCount => ActiveOrders.Count + PastOrders.Count;
    }
}