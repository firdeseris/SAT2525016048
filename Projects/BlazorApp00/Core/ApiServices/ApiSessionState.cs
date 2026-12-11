namespace ApiServices;

// Her Blazor oturumu kendi Identity çerezini tutar; kullanıcılar arasında paylaşılmaz.
public sealed class ApiSessionState
{
    public string? CookieHeader { get; set; }
}
