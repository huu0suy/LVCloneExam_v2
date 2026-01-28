using LVCloneExam.Models;
using Microsoft.AspNetCore.Http;

namespace LVCloneExam.Services;

public interface ICartService
{
    IReadOnlyList<CartItem> GetItems();
    int GetCount();
    decimal GetSubtotal();
    void Add(Product product, int quantity = 1);
    void UpdateQuantity(int productId, int quantity);
    void Remove(int productId);
    void Clear();
}

public class CartService : ICartService
{
    public const string SessionKey = "LV_CART";

    private readonly IHttpContextAccessor _http;

    public CartService(IHttpContextAccessor http)
    {
        _http = http;
    }

    private ISession Session => _http.HttpContext!.Session;

    public IReadOnlyList<CartItem> GetItems()
    {
        return Session.Get<List<CartItem>>(SessionKey) ?? new List<CartItem>();
    }

    public int GetCount()
    {
        return GetItems().Sum(i => i.Quantity);
    }

    public decimal GetSubtotal()
    {
        return GetItems().Sum(i => i.UnitPrice * i.Quantity);
    }

    public void Add(Product product, int quantity = 1)
    {
        var items = Session.Get<List<CartItem>>(SessionKey) ?? new List<CartItem>();
        var existing = items.FirstOrDefault(x => x.ProductId == product.Id);
        if (existing != null)
        {
            existing.Quantity += Math.Max(1, quantity);
        }
        else
        {
            items.Add(new CartItem
            {
                ProductId = product.Id,
                Name = product.Name,
                Slug = product.Slug,
                UnitPrice = product.Price,
                Quantity = Math.Max(1, quantity),
                ImageFile = product.PrimaryImage
            });
        }
        Session.Set(SessionKey, items);
    }

    public void UpdateQuantity(int productId, int quantity)
    {
        var items = Session.Get<List<CartItem>>(SessionKey) ?? new List<CartItem>();
        var existing = items.FirstOrDefault(x => x.ProductId == productId);
        if (existing == null) return;

        if (quantity <= 0)
            items.Remove(existing);
        else
            existing.Quantity = quantity;

        Session.Set(SessionKey, items);
    }

    public void Remove(int productId)
    {
        var items = Session.Get<List<CartItem>>(SessionKey) ?? new List<CartItem>();
        items.RemoveAll(x => x.ProductId == productId);
        Session.Set(SessionKey, items);
    }

    public void Clear()
    {
        Session.Remove(SessionKey);
    }
}
