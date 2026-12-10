namespace api.Helpers;

public static class AuthCookie
{
    public static bool Secure { get; set; } = true;

    public static CookieOptions Options(DateTime? expires = null) => new()
    {
        Expires = expires,
        SameSite = SameSiteMode.Lax,
        HttpOnly = true,
        Secure = Secure
    };
}
