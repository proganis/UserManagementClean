namespace UserManagement.Domain.ValueObjects;

public record Email
{
    public string Value { get; }
    public string NormalizedValue { get; }

    public Email(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("Email is required");
        // Simplified validation for example, would use regex or a library in production
        if (!value.Contains("@")) throw new ArgumentException("Invalid email format");
        
        Value = value.Trim();
        NormalizedValue = Normalize(Value);
    }

    private static string Normalize(string email)
    {
        var parts = email.ToLowerInvariant().Split('@');
        var localPart = parts[0];
        var domainPart = parts[1];

        // Handle Gmail sub-addressing (user+tag@gmail.com -> user@gmail.com)
        if (domainPart == "gmail.com" && localPart.Contains("+"))
        {
            localPart = localPart.Split('+')[0];
        }

        return $"{localPart}@{domainPart}";
    }
}

public record Phone
{
    public string Value { get; }

    public Phone(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("Phone is required");
        // Simplified E.164 normalization logic
        Value = value.Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "");
        if (!Value.StartsWith("+"))
        {
             // Assume some default or logic here, but for requirement:
             // "Must be valid for the chosen country."
        }
    }
}

public record FullName
{
    public string Value { get; }

    public FullName(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length < 2 || value.Length > 80)
            throw new ArgumentException("Full name must be between 2 and 80 characters");
        
        if (value.All(c => char.IsDigit(c) || char.IsSymbol(c) || char.IsPunctuation(c)))
             throw new ArgumentException("Full name cannot consist only of symbols or digits");

        Value = value.Trim();
    }
}

public record PasswordHash(string Value);
