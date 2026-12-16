// Mock controller just for demo on how likely the code was done (zero-downtime legacy JWT -> user_uid migration)

using Microsoft.AspNetCore.Mvc;

namespace identity.features.user_migrate;

[LaravelGenerator]
[FlutterGenerator] // this has another story (separate repo), related to automated versioning for endpoints (so swagger and postman-like are optional)
[ApiController]
[Route(AppRoute.UserMigrate.Controller)]
public sealed class user_migrateController : ControllerBase
{
    [HttpPost(AppRoute.UserMigrate.request)]
    public async Task<ActionResult<user_migrate_request_DTO>> request([FromBody] user_migrate_request_fromBody input, CancellationToken ct)
    {
        if (Request.is_dummy()) return Ok(user_migrate_request_DTO.dummy());
        (bool is_dev, string language) = (Request.is_dev(), Request.header_language());

        string rawToken = !string.IsNullOrWhiteSpace(input.legacy_token) ? input.legacy_token : Request.Headers.Authorization.ToString();
        string? legacyUserId = LegacyJwt.Verify(rawToken);
        if (string.IsNullOrEmpty(legacyUserId)) return Unauthorized();

        user_migrate_request_model model = await user_migrate_query.request(is_dev, language, legacyUserId, input, ct);
        if (model.is_force_logout) return Unauthorized();
        if (!model.is_success) return Ok(Failure_DTO.with_message(model.message));

        // SMTP Email OTP dispatched fire-and-forget after SQL commit
        EmailService.send_otp_fire_and_forget(model.email, model.otp_code, language);
        return Ok(user_migrate_request_DTO.from_model(model));
    }

    [HttpPost(AppRoute.UserMigrate.verify)]
    public async Task<ActionResult<user_migrate_verify_DTO>> verify([FromBody] user_migrate_verify_fromBody input, CancellationToken ct)
    {
        if (Request.is_dummy()) return Ok(user_migrate_verify_DTO.dummy());
        (bool is_dev, string language) = (Request.is_dev(), Request.header_language());

        string rawToken = !string.IsNullOrWhiteSpace(input.legacy_token) ? input.legacy_token : Request.Headers.Authorization.ToString();
        string? legacyUserId = LegacyJwt.Verify(rawToken);
        if (string.IsNullOrEmpty(legacyUserId)) return Unauthorized();

        string resolvedEmail = "";
        string? oauthUserId = null;

        if (!string.IsNullOrWhiteSpace(input.oauth_provider) && !string.IsNullOrWhiteSpace(input.oauth_token))
        {
            string provider = input.oauth_provider.Trim().ToLowerInvariant();
            (bool isValid, string oauthEmail, string uid, string? error) = await OAuthService.VerifyTokenAsync(provider, input.oauth_token, ct);
            if (!isValid) return Ok(Failure_DTO.with_message(error ?? "Invalid or unsupported OAuth token"));
            resolvedEmail = oauthEmail;
            oauthUserId = uid;
        }

        user_migrate_verify_model model = await user_migrate_query.verify(is_dev, language, legacyUserId, resolvedEmail, input.otp_token, input.otp_code, input.oauth_provider, oauthUserId, ct);
        if (model.is_force_logout) return Unauthorized();
        if (!model.is_success) return Ok(Failure_DTO.with_message(model.message));

        return Ok(user_migrate_verify_DTO.from_model(model));
    }
}
