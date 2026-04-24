namespace Herkules.Sdk;

public partial class HerkulesApiException : Exception
{
    public int StatusCode { get; private set; }

    public string? Response { get; private set; }

    public IReadOnlyDictionary<string, IEnumerable<string>> Headers { get; private set; }

    public HerkulesApiException(
        string message,
        int statusCode,
        string? response,
        IReadOnlyDictionary<string, IEnumerable<string>> headers,
        Exception innerException)
        : base(message + "\n\nStatus: " + statusCode + "\nResponse: \n" + ((response == null) ? "(null)" : response[..(response.Length >= 512 ? 512 : response.Length)]), innerException)
    {
        StatusCode = statusCode;
        Response = response ;
        Headers = headers;
    }

    public override string ToString()
    {
        return $"HTTP Response: \n\n{Response ?? "(null)"}\n\n{base.ToString()}";
    }
}


public partial class HerkulesApiException<TResult> : HerkulesApiException
{
    public TResult Result { get; private set; }

    public HerkulesApiException(string message, int statusCode, string response, IReadOnlyDictionary<string, IEnumerable<string>> headers, TResult result, Exception innerException)
        : base(message, statusCode, response, headers, innerException)
    {
        Result = result;
    }
}