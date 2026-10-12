namespace PickleballSystem.Application.Common;

public enum ResultStatus {
    Ok,
    Invalid,
    Unauthorized,
    NotFound,
    Conflict,
    Forbidden
}

/// <summary>Simple outcome type so services can report expected failures without exceptions.</summary>
public class Result<T> {
    private Result(ResultStatus status, T? value, IReadOnlyList<string> errors) {
        Status = status;
        Value = value;
        Errors = errors;
    }

    public ResultStatus Status { get; }

    public T? Value { get; }

    public IReadOnlyList<string> Errors { get; }

    public bool Succeeded => Status == ResultStatus.Ok;

    public static Result<T> Ok(T value) {
        return new Result<T>(ResultStatus.Ok, value, Array.Empty<string>());
    }

    public static Result<T> Invalid(params string[] errors) {
        return new Result<T>(ResultStatus.Invalid, default, errors);
    }

    public static Result<T> Unauthorized(string error) {
        return new Result<T>(ResultStatus.Unauthorized, default, new[] { error });
    }

    public static Result<T> NotFound(string error) {
        return new Result<T>(ResultStatus.NotFound, default, new[] { error });
    }

    public static Result<T> Conflict(string error) {
        return new Result<T>(ResultStatus.Conflict, default, new[] { error });
    }

    public static Result<T> Forbidden(string error) {
        return new Result<T>(ResultStatus.Forbidden, default, new[] { error });
    }
}
