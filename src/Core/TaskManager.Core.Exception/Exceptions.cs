namespace TaskManager.Core.Exception;

public class NotFoundException : System.Exception
{
    public NotFoundException(string message) : base(message) { }
}

public class ConflictException : System.Exception
{
    public ConflictException(string message) : base(message) { }
}

public class ValidationException : System.Exception
{
    public ValidationException(string message) : base(message) { }
}

public class ForbiddenException : System.Exception
{
    public ForbiddenException(string message) : base(message) { }
}
