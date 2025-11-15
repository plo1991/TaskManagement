namespace TaskManagement.API.Exceptions;

public class NotFoundException : Exception
{
    public NotFoundException(string resourceName, int id) 
        : base($"{resourceName} com ID {id} não foi encontrado.")
    {
    }

    public NotFoundException(string message) : base(message)
    {
    }
}

