// Minimal mock models mapped from multi-resultset SqlDataReader

using Microsoft.Data.SqlClient;

namespace identity.features.auth;

public sealed class auth_signin_model
{
    public bool is_force_logout { get; set; }
    public bool is_success { get; set; }
    public string message { get; set; } = "";
    public string user_uid { get; set; } = "";
    public string session_token { get; set; } = "";
    // other fields: roles, mindata_form flags

    public static Task<auth_signin_model?> from_reader_async(SqlDataReader reader, CancellationToken ct)
        => Task.FromResult<auth_signin_model?>(new());
}

// auth_oauth_model, auth_signout_model follow the same shape
