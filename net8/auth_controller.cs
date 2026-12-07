// Mock controller just for demo on how likely the code was done

using Microsoft.AspNetCore.Mvc;

namespace identity.features.auth;

[LaravelGenerator]
[FlutterGenerator] // this has another story (separate repo), related to automated versioning for endpoints (so swagger and postman-like are optional)
[ApiController]
[Route(AppRoute.Auth.Controller)]
public sealed class authController : ControllerBase
{
    [HttpPost(AppRoute.Auth.oauth)]
    public async Task<ActionResult<auth_oauth_DTO>> oauth([FromBody] auth_oauth_fromBody input, CancellationToken ct)
    {
        if (Request.is_dummy()) return Ok(auth_oauth_DTO.dummy());
        (bool is_dev, string language) = (Request.is_dev(), Request.header_language());

        string provider = (input.oauth_provider ?? "").Trim().ToLowerInvariant();
        string oauthUserId = (input.oauth_token ?? "").Trim();
        string resolvedEmail = "";

        if (provider == "google")
        {
            var (isValid, email, uid, oauthError) = await GoogleService.VerifyOAuthTokenAsync(input.oauth_token, ct);
            if (!isValid) return Ok(Failure_DTO.with_message(oauthError ?? "Invalid OAuth token"));
            oauthUserId = uid;
            resolvedEmail = email;
        }

        auth_oauth_model model = await auth_query.oauth(is_dev, language, provider, oauthUserId, resolvedEmail, input.is_confirm, ct);
        if (model.is_force_logout) return Unauthorized();
        if (!model.is_success) return Ok(Failure_DTO.with_message(model.message));

        return Ok(auth_oauth_DTO.from_model(model));
    }

    [HttpPost(AppRoute.Auth.signin)]
    public async Task<ActionResult<auth_signin_DTO>> signin([FromBody] auth_signin_fromBody input, CancellationToken ct)
    {
        if (Request.is_dummy()) return Ok(auth_signin_DTO.dummy());
        (bool is_dev, string language) = (Request.is_dev(), Request.header_language());

        // Identifier resolves by username, verified email, or E.164 phone inside SQL proc
        auth_signin_model model = await auth_query.signin(is_dev, language, input, ct);
        if (model.is_force_logout) return Unauthorized();
        if (!model.is_success) return Ok(Failure_DTO.with_message(model.message));

        return Ok(auth_signin_DTO.from_model(model));
    }

    [NeedToken]
    [HttpPost(AppRoute.Auth.signout)]
    public async Task<ActionResult<auth_signout_DTO>> signout(CancellationToken ct)
    {
        if (Request.is_dummy()) return Ok(auth_signout_DTO.dummy());
        (bool is_dev, string language, string session) = (Request.is_dev(), Request.header_language(), Request.header_session());
        if (session.missing_in(HttpContext, out var error)) return StatusCode(500, error);
        if (session.token_invalid()) return Unauthorized(); // this also has another story, related to "kill a specific session" capability

        auth_signout_model model = await auth_query.signout(is_dev, language, session, ct);
        if (model.is_force_logout) return Unauthorized();
        if (!model.is_success) return Ok(Failure_DTO.with_message(model.message));

        return Ok(auth_signout_DTO.from_model(model));
    }
}
