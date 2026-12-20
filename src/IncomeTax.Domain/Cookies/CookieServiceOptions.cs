namespace IncomeTax.Domain.Cookies;

public sealed class CookieServiceOptions
{
    public TimeSpan IdleTimeout { get; set; }

    public string? Name { get; set; }

    public bool HttpOnly { get; set; }

    public bool IsEssential { get; set; }

    public string? Path { get; set; }

    public bool AlwaysSecure { get; set; }
}
