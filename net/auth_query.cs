// Example on how the stored-procedure calls are done:

using System.Data;
using Microsoft.Data.SqlClient;

namespace identity.features.auth;

public static partial class auth_query
{
    public static async Task<auth_signin_model> signin(
        bool is_dev, string language, auth_signin_fromBody input, CancellationToken ct)
    {
        await using var conn = new SqlConnection(GLOBAL.ConnectionString_mssql(is_dev));
        await conn.OpenAsync(ct);

        await using var cmd = new SqlCommand("EXEC dbo.sp_auth_login @identifier, @password, @language", conn)
        {
            CommandType = CommandType.Text
        };
        cmd.Parameters.AddWithValue("@identifier", input.identifier);
        cmd.Parameters.AddWithValue("@password", input.password);
        cmd.Parameters.AddWithValue("@language", language);
        // why I used positional argument and addwithvalue instead of explicit types? because not many that know API
        // while many of them might change the procedure parameter names or types. so this is just my pragmatic take,
        // this will work as long the param orders are not changed.

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await auth_signin_model.from_reader_async(reader, ct) ?? new();
    }

    // oauth, signout, password_forgot/reset/change follow the exact same thin proc-dispatch pattern
}
