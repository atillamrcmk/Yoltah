namespace Yoltah.Domain;

public sealed class YoltahException : Exception
{
    public string ErrorCode { get; }

    public YoltahException(string errorCode, string message) : base(message) => ErrorCode = errorCode;
}
