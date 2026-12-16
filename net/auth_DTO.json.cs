// Minimal mock DTOs: immutable sealed records with static from_model() and co-located dummy()

namespace identity.features.auth;

public sealed record auth_signin_DTO
{
    public required bool is_success { get; init; }
    public required string message { get; init; }
    public required string user_uid { get; init; }
    public required string session_token { get; init; }
    // other fields: roles, mindata_form flags

    public static auth_signin_DTO from_model(auth_signin_model model) => new()
    {
        is_success = model.is_success,
        message = model.message,
        user_uid = model.user_uid,
        session_token = model.session_token
    };

    public static auth_signin_DTO dummy() => new()
    {
        is_success = true,
        message = "Dummy signin",
        user_uid = "user-00000000000000000000000000000000",
        session_token = "session-00000000000000000000000000000000"
    };
}

// auth_oauth_DTO, auth_signout_DTO follow the same pattern
