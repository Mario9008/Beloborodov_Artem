namespace pgDataAccess.Models
{
    public class Order
    {
        public int Id { get; set; }
        public int ClientId { get; set; }
        public User Client { get; set; } = null!;
        public int PickupPointId { get; set; }
        public PickupPoint PickupPoint { get; set; } = null!;
        public DateTime OrderDate { get; set; }
        public DateTime DeliveryDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public int PickupCode { get; set; }
        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    }
}