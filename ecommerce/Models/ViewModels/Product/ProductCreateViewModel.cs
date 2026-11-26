using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Pearl_Poetry.Models.Enums;

public class ProductCreateViewModel
{
    [Required(ErrorMessage = "Product title is required")]
    public string Title { get; set; }

    [Required(ErrorMessage = "Category is required")]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Product type is required")]
    [EnumDataType(typeof(ProductType), ErrorMessage = "Please select a valid product type")]
    public ProductType ProductType { get; set; }

    [Required(ErrorMessage = "Price is required")]
    public decimal Price { get; set; }

    // Ignored when the product has variants (total = sum of variant stock)
    [Range(0, int.MaxValue, ErrorMessage = "Quantity cannot be negative")]
    public int Quantity { get; set; }

    public decimal? DiscountPrice { get; set; }

    [Required(ErrorMessage = "SKU is required")]
    public string Sku { get; set; }

    public string? Description { get; set; }
    public string? ShortDescription { get; set; }

    [Required(ErrorMessage = "Product image is required")]
    public IFormFile CoverImage { get; set; }

    public bool IsFeatured { get; set; }
    public bool IsActive { get; set; } = true;

    // Optional color / size variants
    public List<VariantCreateViewModel> Variants { get; set; } = new();
}

public class VariantCreateViewModel
{
    [StringLength(50)]
    public string? Color { get; set; }

    [StringLength(50)]
    public string? Size { get; set; }

    [StringLength(100)]
    public string? Sku { get; set; }

    // empty = use the product price
    [Range(0, double.MaxValue, ErrorMessage = "Variant price cannot be negative")]
    public decimal? Price { get; set; }

    [Range(0, double.MaxValue, ErrorMessage = "Variant discount price cannot be negative")]
    public decimal? DiscountPrice { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Variant stock cannot be negative")]
    public int Quantity { get; set; }
}