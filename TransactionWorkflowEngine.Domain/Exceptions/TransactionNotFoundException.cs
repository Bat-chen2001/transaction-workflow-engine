namespace TransactionWorkflowEngine.Domain.Exceptions;

public class TransactionNotFoundException : Exception
{
    public TransactionNotFoundException(int transactionId) 
        : base($"Transaction with ID {transactionId} was not found.")
    {
    }
}
