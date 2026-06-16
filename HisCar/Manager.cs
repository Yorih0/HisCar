public class Manager
{
    public static MailService MailService { get; } = new MailService();
    public static JwtService JwtService { get; } = new JwtService();

    public static UserRepository UserRepository { get; } = new UserRepository("Users.json");
    public static CategoryRepository CategoryRepository { get; } = new CategoryRepository("Category.json");
    public static MaterialRepository MaterialRepository { get; } = new MaterialRepository("Materials.json");
    public static TypesMaterialRepository TypesMaterialRepository { get; } = new TypesMaterialRepository("TypesMaterial.json");
    public static CommentRepository CommentRepository { get; } = new CommentRepository("Comments.json");
    public static TestRepository TestRepository { get; } = new TestRepository("Test.json");
    public static UserActivityRepository UserActivityRepository { get; } = new UserActivityRepository("UserActivities.json");
    public static FeedbackRepository FeedbackRepository { get; } = new FeedbackRepository("Feedbacks.json");
    public static ResultTestRepository ResultTestRepository { get; } = new ResultTestRepository("ResultTests.json");
    public static StatisticsRepository StatisticsRepository { get; } = new StatisticsRepository("Statistics.json");
    public static TypeBodyRepository TypeBodyRepository { get; } = new TypeBodyRepository("TypeBodies.json");
}