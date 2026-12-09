using System.Security.Claims;
using RhaGo.Extensions;
using RhaGo.Models;

namespace RhaGo.Services;

public class CartService : ICartService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CartService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ISession Session =>
        _httpContextAccessor.HttpContext?.Session
        ?? throw new InvalidOperationException("Session is not available.");

    private string GetCartSessionKey()
    {
        var userId = _httpContextAccessor.HttpContext?.User
            .FindFirstValue(ClaimTypes.NameIdentifier);

        return string.IsNullOrEmpty(userId)
            ? "RhaGo_Cart_Guest"
            : $"RhaGo_Cart_{userId}";
    }

    public List<CartItem> GetCart()
    {
        return Session.GetJson<List<CartItem>>(GetCartSessionKey()) ?? [];
    }

    public void SaveCart(List<CartItem> cart)
    {
        Session.SetJson(GetCartSessionKey(), cart);
    }

    public void ClearCart()
    {
        Session.Remove(GetCartSessionKey());
    }
}