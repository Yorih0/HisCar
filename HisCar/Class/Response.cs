public class Response
{
    public string Title { get; set; }
    public string Message { get; set; }
    public bool IsSuccess { get; set; }

    public Response(string title, string message, bool issuccess)
    {
        Title = title;
        Message = message;
        IsSuccess = issuccess;
    }
    public override string ToString()
    {
        return $"Response\n[Title: {Title}, \nMessage: {Message}, \nIsSuccess: {IsSuccess}]";
    }
}