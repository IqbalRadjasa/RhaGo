namespace RhaGo.Models;

public class AdminDashboardViewModel
{
    public decimal TotalRevenue { get; set; }
    public int TotalOrders { get; set; }
    public int PendingOrders { get; set; }
    public int TotalProducts { get; set; }
    public int LowOrOutOfStockCount { get; set; }
    public int TotalCategories { get; set; }
    public List<Order> RecentOrders { get; set; } = new();
}