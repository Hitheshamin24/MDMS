using System.Net;
using MDMS.Web.Models.Auth;

namespace MDMS.Web.Services;

public class ApiCallResult<T>
{
    public bool Succeeded { get; init; }

    public HttpStatusCode StatusCode { get; init; }

    public T? Data { get; init; }

    public string? ErrorMessage { get; init; }
}

public class ApiAuthCallResult
{
    public bool Succeeded { get; init; }

    public LoginResponseDto? LoginResponse { get; init; }

    public string? RefreshToken { get; init; }

    public string? ErrorMessage { get; init; }
}

public class ApiFileResult
{
    public bool Succeeded { get; init; }

    public HttpStatusCode StatusCode { get; init; }

    public byte[] Bytes { get; init; } = Array.Empty<byte>();

    public string ContentType { get; init; } = "application/octet-stream";

    public string FileName { get; init; } = "download";

    public string? ErrorMessage { get; init; }
}

public class ApiUnauthorizedException : Exception
{
    public ApiUnauthorizedException(string message = "Your session has expired. Please log in again.")
        : base(message)
    {
    }
}
