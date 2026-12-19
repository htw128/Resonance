namespace GUI.Models;

public class ToastMessage
{
    public enum Levels
    {
        Success,
        Warning,
        Error, 
    }
    public required string Title { get; init; }
    
    public required string Message { get; init; }
    
    public required Levels Level { get; init; }
        
}
