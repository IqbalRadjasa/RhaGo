using RhaGo.Models;

namespace RhaGo.Services;

public interface ICartService
{
    List<CartItem> GetCart();
    void SaveCart(List<CartItem> cart);
    void ClearCart();
}