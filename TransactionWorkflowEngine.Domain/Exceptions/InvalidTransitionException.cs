namespace TransactionWorkflowEngine.Domain.Exceptions;

public class InvalidTransitionException : Exception
{
    public InvalidTransitionException(string message) : base(message)
    {
    }
}
