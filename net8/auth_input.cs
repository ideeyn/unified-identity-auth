// Minimal mock input shapes for the auth slice

namespace identity.features.auth;

public sealed class auth_oauth_fromBody
{
    public required string oauth_provider { get; set; }
    public required string oauth_token { get; set; }
    public bool is_confirm { get; set; }
}

public sealed class auth_signin_fromBody
{
    public required string identifier { get; set; } // resolves username, verified email, or +countrycode phone
    public required string password { get; set; }
}
