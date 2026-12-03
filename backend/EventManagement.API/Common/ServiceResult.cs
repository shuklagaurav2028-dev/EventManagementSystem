namespace EventManagement.API.Common;

public enum ResultStatus { Ok, Created, BadRequest, NotFound, Forbidden, Conflict }

/// <summary>Lightweight result type so services never depend on ASP.NET types.</summary>
public class ServiceResult<T>
{
    public ResultStatus Status { get; private init; }
    public T? Value { get; private init; }
    public string? Error { get; private init; }
    public bool Succeeded => Status is ResultStatus.Ok or ResultStatus.Created;

    public static ServiceResult<T> Ok(T value) => new() { Status = ResultStatus.Ok, Value = value };
    public static ServiceResult<T> Created(T value) => new() { Status = ResultStatus.Created, Value = value };
    public static ServiceResult<T> BadRequest(string error) => new() { Status = ResultStatus.BadRequest, Error = error };
    public static ServiceResult<T> NotFound(string error = "Not found.") => new() { Status = ResultStatus.NotFound, Error = error };
    public static ServiceResult<T> Forbidden(string error = "You are not allowed to do this.") => new() { Status = ResultStatus.Forbidden, Error = error };
    public static ServiceResult<T> Conflict(string error) => new() { Status = ResultStatus.Conflict, Error = error };
}

/// <summary>Identity of the caller, extracted from the JWT.</summary>
public record Actor(int UserId, string Role)
{
    public bool IsAdmin => Role == Models.AppRoles.SuperAdmin;
    public bool IsOrganiser => Role == Models.AppRoles.Organiser;
}
