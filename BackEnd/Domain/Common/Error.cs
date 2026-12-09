namespace Domain.Common
{
    public record Error
    {
        public static readonly Error None = new(string.Empty, string.Empty, ErrorType.Failure);

        public static readonly Error NullValue = new(
            "General.Null",
            "Null value was provided",
            ErrorType.Failure);
        public Error(string code, string description, ErrorType type, string? propertyName = null)
        {
            Code = code;
            Description = description;
            Type = type;
            PropertyName = propertyName;
        }


        public string Code { get; }

        public string Description { get; }

        public ErrorType Type { get; }
        public string? PropertyName { get; }

        public static Error Failure(string code, string description) =>
            new(code, description, ErrorType.Failure);
        public static Error NotFound(string code, string description) =>
            new(code, description, ErrorType.NotFound);
        public static Error Problem(string code, string description) =>
            new(code, description, ErrorType.Problem);
        public static Error Confilct(string code, string description) =>
            new(code, description, ErrorType.Conflict);
        public static Error Unauthorized(string code, string description) =>
            new(code, description, ErrorType.Unauthorized);
        public static Error Forbidden(string code, string description) =>
            new(code, description, ErrorType.Forbidden);
    }
}
