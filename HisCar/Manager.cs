public class Manager
{
    public static UserRepository UserRepository { get; } = new UserRepository("Users.json");
    public static MailService MailService { get; } = new MailService();
    public static JwtService JwtService { get; } = new JwtService();
    //static MaterialRepository MaterialRepository = new MaterialRepository("Materials.json");
}