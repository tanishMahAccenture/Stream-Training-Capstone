namespace Services;

// The API turns expected business errors into Problem Details responses.
public class ServiceException : Exception
{
    public int StatusCode { get; }

    public ServiceException(int statusCode, string message) : base(message)
    {
        StatusCode = statusCode;
    }
}
