using System.ComponentModel.DataAnnotations;
using RhaGo.Models;

namespace RhaGo.ViewModels;

public class CheckoutViewModel
{
    [Required(ErrorMessage = "Recipient name is required.")]
    [StringLength(120)]
    [Display(Name = "Recipient Name")]
    public string RecipientName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required.")]
    [StringLength(25)]
    [Display(Name = "Phone Number")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Shipping address is required.")]
    [StringLength(500)]
    [Display(Name = "Shipping Address")]
    public string ShippingAddress { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Notes { get; set; }

    public List<CartItem> CartItems { get; set; } = [];
    public decimal GrandTotal => CartItems.Sum(i => i.Subtotal);
}