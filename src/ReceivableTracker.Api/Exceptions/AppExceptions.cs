namespace ReceivableTracker.Api.Exceptions;

/// <summary>找不到資源 → 404</summary>
public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
}

/// <summary>違反商業規則，例如修改已開立的請款單 → 400</summary>
public class BusinessRuleException : Exception
{
    public BusinessRuleException(string message) : base(message) { }
}
