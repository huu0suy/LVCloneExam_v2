using Microsoft.AspNetCore.Http;

namespace LVCloneExam.Services;

public interface IWishlistService
{
    IReadOnlyCollection<int> GetProductIds();
    int GetCount();
    bool IsLiked(int productId);
    bool Toggle(int productId);
    void Remove(int productId);
    void Clear();
}

public class WishlistService : IWishlistService
{
    public const string SessionKey = "LV_WISHLIST";
    private readonly IHttpContextAccessor _http;

    public WishlistService(IHttpContextAccessor http)
    {
        _http = http;
    }

    private ISession Session => _http.HttpContext!.Session;

    public IReadOnlyCollection<int> GetProductIds()
    {
        return Session.Get<HashSet<int>>(SessionKey) ?? new HashSet<int>();
    }

    public int GetCount() => GetProductIds().Count;

    public bool IsLiked(int productId) => GetProductIds().Contains(productId);

    public bool Toggle(int productId)
    {
        var set = Session.Get<HashSet<int>>(SessionKey) ?? new HashSet<int>();
        var liked = false;

        if (set.Contains(productId))
        {
            set.Remove(productId);
            liked = false;
        }
        else
        {
            set.Add(productId);
            liked = true;
        }

        Session.Set(SessionKey, set);
        return liked;
    }

    public void Remove(int productId)
    {
        var set = Session.Get<HashSet<int>>(SessionKey) ?? new HashSet<int>();
        set.Remove(productId);
        Session.Set(SessionKey, set);
    }

    public void Clear()
    {
        Session.Remove(SessionKey);
    }
}
