using Microsoft.EntityFrameworkCore;
using Pearl_Poetry.Data;
using Pearl_Poetry.Data.Entities;
using Pearl_Poetry.Services.Interfaces;
using Pearl_Poetry.ViewModels.Admin.Product;
using Pearl_Poetry.Enums;
using Pearl_Poetry.Models.Enums;

namespace Pearl_Poetry.Services
{
    public class ProductService : IProductService
    {
        private readonly EcommerceSystemContext _context;
        private readonly IWebHostEnvironment _environment;

        public ProductService(
            EcommerceSystemContext context,
            IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        // =========================================================
        // PRODUCT LIST
        // =========================================================

        public async Task<ProductListViewModel> GetProductsAsync(
            int page = 1,
            int pageSize = 10)
        {
            if (page < 1)
                page = 1;

            var query = _context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .Where(p => p.DeletedAt == null)
                .OrderByDescending(p => p.Id);

            int totalItems = await query.CountAsync();

            var products = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => new ProductListItemViewModel
                {
                    Id = p.Id,
                    Title = p.Title ?? string.Empty,
                    Sku = p.Sku,
                    CategoryName = p.Category != null
                        ? p.Category.Name
                        : null,
                    Price = p.Price,
                    DiscountPrice = p.DiscountPrice,
                    // variant products: real stock lives on the variants
                    Quantity = p.ProductVariants.Any(v => v.IsActive == true)
                        ? p.ProductVariants
                            .Where(v => v.IsActive == true)
                            .Sum(v => v.Quantity ?? 0)
                        : (p.Quantity ?? 0),
                    CoverImagePath = p.CoverImagePath,
                    IsFeatured = (bool)p.IsFeatured,
                    IsActive = (bool)p.IsActive
                })
                .ToListAsync();

            int totalPages =
                (int)Math.Ceiling(
                    totalItems / (double)pageSize);

            return new ProductListViewModel
            {
                Products = products,
                CurrentPage = page,
                PageSize = pageSize,
                TotalItems = totalItems,
                TotalPages = totalPages
            };
        }


        // =========================================================
        // PRODUCT DETAILS
        // =========================================================

        public async Task<ProductDetailsViewModel?> GetDetailsAsync(int id)
        {
            var product = await _context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .Include(p => p.ProductImages)
                .Include(p => p.ProductVariants)
                .FirstOrDefaultAsync(p =>
                    p.Id == id &&
                    p.DeletedAt == null);

            if (product == null)
                return null;

            return new ProductDetailsViewModel
            {
                Id = product.Id,

                Title = product.Title ?? string.Empty,

                Slug = product.Slug ?? string.Empty,

                Sku = product.Sku,

                ProductType = product.ProductType,

                CategoryName = product.Category?.Name,

                Description = product.Description,

                ShortDescription = product.ShortDescription,

                Price = product.Price,

                DiscountPrice = product.DiscountPrice,

                Quantity = (int)product.Quantity,

                CoverImagePath = product.CoverImagePath,

                IsFeatured = (bool)product.IsFeatured,

                IsActive = (bool)product.IsActive,

                CreatedAt = product.CreatedAt,

                UpdatedAt = product.UpdatedAt,

                Images = product.ProductImages
                    .OrderBy(i => i.SortOrder)
                    .Select(i => new ProductImageViewModel
                    {
                        Id = i.Id,
                        ImagePath = i.ImagePath,
                        SortOrder = (int)i.SortOrder
                    })
                    .ToList(),

                Variants = product.ProductVariants
                    .OrderBy(v => v.Id)
                    .Select(v => new ProductVariantViewModel
                    {
                        Id = v.Id,
                        Sku = v.Sku,
                        Color = v.Color,
                        Size = v.Size,
                        Price = v.Price,
                        DiscountPrice = v.DiscountPrice,
                        Quantity = (int)v.Quantity,
                        IsActive = (bool)v.IsActive
                    })
                    .ToList()
            };
        }


        // =========================================================
        // GET EDIT FORM
        // =========================================================

        public async Task<ProductEditViewModel?> GetEditAsync(int id)
        {
            var product = await _context.Products
                .AsNoTracking()
                .Include(p => p.ProductVariants)
                .FirstOrDefaultAsync(p =>
                    p.Id == id &&
                    p.DeletedAt == null);

            if (product == null)
                return null;

            var variants = product.ProductVariants
                .OrderBy(v => v.Id)
                .Select(v => new VariantStockEditViewModel
                {
                    Id = v.Id,
                    Color = v.Color,
                    Size = v.Size,
                    Sku = v.Sku,
                    Quantity = v.Quantity ?? 0,
                    IsActive = v.IsActive == true
                })
                .ToList();

            return new ProductEditViewModel
            {
                Id = product.Id,

                CategoryId = (int)product.CategoryId,

                Title = product.Title ?? string.Empty,

                Sku = product.Sku ?? string.Empty,

                ProductType = Enum.TryParse<
                    ProductType>(
                        product.ProductType,
                        true,
                        out var productType)
                    ? productType
                    : default,

                Description = product.Description,

                ShortDescription = product.ShortDescription,

                Price = product.Price,

                DiscountPrice = product.DiscountPrice,

                Quantity = (int)product.Quantity,

                IsFeatured = (bool)product.IsFeatured,

                IsActive = (bool)product.IsActive,

                ExistingCoverImagePath =
                    product.CoverImagePath,

                Variants = variants
            };
        }


        // =========================================================
        // UPDATE PRODUCT
        // =========================================================

        public async Task<bool> UpdateAsync(
            ProductEditViewModel model)
        {
            var product = await _context.Products
                .Include(p => p.ProductVariants)
                .FirstOrDefaultAsync(p =>
                    p.Id == model.Id &&
                    p.DeletedAt == null);

            if (product == null)
                return false;


            // Check duplicate SKU
            // the unique index also counts soft-deleted products
            bool duplicateSku = await _context.Products
                .AnyAsync(p =>
                    p.Id != model.Id &&
                    p.Sku == model.Sku);

            if (duplicateSku)
                throw new InvalidOperationException(
                    "Another product already uses this SKU.");


            // Update basic information
            product.CategoryId = model.CategoryId;

            product.Title = model.Title;

            product.Sku = model.Sku;

            product.ProductType =
                model.ProductType
                    .ToString()
                    .ToLowerInvariant();

            product.Description = model.Description;

            product.ShortDescription =
                model.ShortDescription;

            product.Price = model.Price;

            product.DiscountPrice =
                model.DiscountPrice;

            if (product.ProductVariants.Any())
            {
                // stock is per variant: update each one
                var now = DateTime.UtcNow;

                foreach (var posted in model.Variants)
                {
                    var variant = product.ProductVariants
                        .FirstOrDefault(v => v.Id == posted.Id);

                    // ignore ids that do not belong to this product
                    if (variant == null) continue;

                    int qty = Math.Max(posted.Quantity, 0);

                    if ((variant.Quantity ?? 0) != qty)
                    {
                        variant.Quantity = qty;
                        variant.UpdatedAt = now;
                    }
                }

                // keep the product total in sync (sum of active variants)
                product.Quantity = product.ProductVariants
                    .Where(v => v.IsActive == true)
                    .Sum(v => v.Quantity ?? 0);
            }
            else
            {
                product.Quantity = model.Quantity;
            }

            product.IsFeatured =
                model.IsFeatured;

            product.IsActive =
                model.IsActive;


            // Generate new slug if title changed
            product.Slug = await GenerateUniqueSlugAsync(
                model.Title,
                model.Id);


            // Upload new image
            if (model.CoverImage != null)
            {
                string? oldImage =
                    product.CoverImagePath;

                string newImagePath =
                    await SaveImageAsync(
                        model.CoverImage);

                product.CoverImagePath =
                    newImagePath;

                // Delete old image
                DeletePhysicalImage(oldImage);
            }


            product.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return true;
        }


        // =========================================================
        // DELETE PRODUCT - SOFT DELETE
        // =========================================================

        public async Task<bool> DeleteAsync(int id)
        {
            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
                return false;

            product.DeletedAt = DateTime.UtcNow;

            product.IsActive = false;

            await _context.SaveChangesAsync();

            return true;
        }


        // =========================================================
        // CREATE PRODUCT
        // =========================================================

        public async Task<bool> CreateAsync(
            ProductCreateViewModel model)
        {
            model.Sku = model.Sku.Trim();

            // ---- 1. product SKU must be unique (the DB also counts deleted products) ----
            bool skuTaken = await _context.Products
                .AnyAsync(p => p.Sku == model.Sku);

            if (skuTaken)
                throw new InvalidOperationException(
                    $"SKU \"{model.Sku}\" is already used by another product. Please use a different SKU.");

            // ---- 2. clean + validate variants BEFORE saving anything ----
            var variants = await BuildVariantsAsync(model);

            string? imagePath = null;

            if (model.CoverImage != null)
            {
                imagePath =
                    await SaveImageAsync(
                        model.CoverImage);
            }

            string slug =
                await GenerateUniqueSlugAsync(
                    model.Title,
                    null);

            var now = DateTime.UtcNow;

            var product = new Product
            {
                CategoryId = model.CategoryId,

                Title = model.Title,

                Slug = slug,

                ProductType =
                    model.ProductType
                        .ToString()
                        .ToLowerInvariant(),

                Description =
                    model.Description,

                ShortDescription =
                    model.ShortDescription,

                Price = model.Price,

                DiscountPrice =
                    model.DiscountPrice,

                // with variants, product stock = total of all variants
                Quantity = variants.Count > 0
                    ? variants.Sum(v => v.Quantity ?? 0)
                    : model.Quantity,

                CoverImagePath =
                    imagePath,

                Sku = model.Sku,

                IsFeatured =
                    model.IsFeatured,

                IsActive =
                    model.IsActive,

                CreatedAt = now
            };

            foreach (var v in variants)
            {
                v.CreatedAt = now;
                v.UpdatedAt = now;
                product.ProductVariants.Add(v);
            }

            _context.Products.Add(product);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (IsUniqueViolation(ex))
            {
                // product was not saved => remove the uploaded image
                DeletePhysicalImage(imagePath);
                throw new InvalidOperationException(
                    "This SKU is already used. Please use a different SKU.");
            }
            catch
            {
                DeletePhysicalImage(imagePath);
                throw;
            }

            return true;
        }


        // Turns the posted variant rows into entities.
        // Empty rows are skipped; bad rows throw InvalidOperationException
        // (the controller shows the message on the form).
        private async Task<List<ProductVariant>> BuildVariantsAsync(
            ProductCreateViewModel model)
        {
            var result = new List<ProductVariant>();

            if (model.Variants == null || model.Variants.Count == 0)
                return result;

            var combos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var skus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            int rowNo = 0;

            foreach (var row in model.Variants)
            {
                rowNo++;

                string? color = Clean(row.Color);
                string? size = Clean(row.Size);

                // a row without color and size is treated as an empty row
                if (color == null && size == null)
                    continue;

                string combo = $"{color}|{size}";
                if (!combos.Add(combo))
                    throw new InvalidOperationException(
                        $"Variant row {rowNo}: the same color / size combination is added twice.");

                if (row.Quantity < 0)
                    throw new InvalidOperationException(
                        $"Variant row {rowNo}: stock cannot be negative.");

                decimal price = row.Price ?? 0;   // 0 => product price is used

                if (row.DiscountPrice.HasValue)
                {
                    decimal basePrice = price > 0 ? price : model.Price;

                    if (row.DiscountPrice.Value >= basePrice)
                        throw new InvalidOperationException(
                            $"Variant row {rowNo}: discount price must be lower than the price.");
                }

                // the sku column is unique => always give every variant its own sku
                string sku = Clean(row.Sku)
                    ?? BuildVariantSku(model.Sku, color, size, result.Count + 1);

                if (!skus.Add(sku))
                    throw new InvalidOperationException(
                        $"Variant row {rowNo}: SKU \"{sku}\" is used more than once.");

                result.Add(new ProductVariant
                {
                    Color = color,
                    Size = size,
                    Sku = sku,
                    Price = price,
                    DiscountPrice = row.DiscountPrice,
                    Quantity = row.Quantity,
                    IsActive = true
                });
            }

            // SKU must not exist on another variant or product
            if (skus.Count > 0)
            {
                var skuList = skus.ToList();

                bool taken =
                    await _context.ProductVariants.AnyAsync(v => v.Sku != null && skuList.Contains(v.Sku)) ||
                    await _context.Products.AnyAsync(p => p.Sku != null && skuList.Contains(p.Sku));

                if (taken)
                    throw new InvalidOperationException(
                        "One of the variant SKUs is already used. Please use a different SKU.");
            }

            return result;
        }

        private static string BuildVariantSku(string productSku, string? color, string? size, int index)
        {
            var parts = new List<string> { productSku.Trim() };

            if (color != null) parts.Add(color);
            if (size != null) parts.Add(size);

            string sku = string.Join("-", parts)
                .Replace(" ", "")
                .ToUpperInvariant();

            if (sku.Length > 100)
                sku = $"{productSku.Trim().ToUpperInvariant()}-V{index}";

            return sku.Length > 100 ? sku[..100] : sku;
        }

        private static string? Clean(string? value)
            => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        // SQL Server: 2627 = unique constraint, 2601 = unique index
        private static bool IsUniqueViolation(DbUpdateException ex)
            => ex.InnerException is Microsoft.Data.SqlClient.SqlException sql
               && (sql.Number == 2627 || sql.Number == 2601);


        // =========================================================
        // IMAGE UPLOAD
        // =========================================================

        private async Task<string> SaveImageAsync(
            IFormFile image)
        {
            string uploadsFolder =
                Path.Combine(
                    _environment.WebRootPath,
                    "images",
                    "products");

            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(
                    uploadsFolder);
            }

            string extension =
                Path.GetExtension(
                    image.FileName);

            string fileName =
                Guid.NewGuid().ToString()
                + extension;

            string fullPath =
                Path.Combine(
                    uploadsFolder,
                    fileName);

            using var stream =
                new FileStream(
                    fullPath,
                    FileMode.Create);

            await image.CopyToAsync(stream);

            return "/images/products/" + fileName;
        }


        // =========================================================
        // DELETE PHYSICAL IMAGE
        // =========================================================

        private void DeletePhysicalImage(
            string? imagePath)
        {
            if (string.IsNullOrEmpty(imagePath))
                return;

            string relativePath =
                imagePath.TrimStart('/')
                    .Replace(
                        '/',
                        Path.DirectorySeparatorChar);

            string fullPath =
                Path.Combine(
                    _environment.WebRootPath,
                    relativePath);

            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }


        // =========================================================
        // UNIQUE SLUG
        // =========================================================

        private async Task<string> GenerateUniqueSlugAsync(
            string title,
            int? currentProductId)
        {
            string baseSlug =
                title.Trim()
                    .ToLowerInvariant()
                    .Replace(" ", "-");

            // Remove basic unwanted characters
            baseSlug = new string(
                baseSlug
                    .Where(c =>
                        char.IsLetterOrDigit(c)
                        || c == '-')
                    .ToArray());

            string slug = baseSlug;

            int counter = 1;

            while (await _context.Products.AnyAsync(p =>
                p.Slug == slug &&
                p.Id != currentProductId))
            {
                slug =
                    $"{baseSlug}-{counter}";

                counter++;
            }

            return slug;
        }
    }
}