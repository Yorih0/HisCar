using System.Net;
using System.Net.Mail;

public class MailService
{
    private readonly Dictionary<string, (int code, DateTime deleteDate)> _codes = new();

    public Response SendCode(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return new Response("Отправка кода", "Email не может быть пустым", false);

        if (!IsValidEmail(email))
            return new Response("Отправка кода", "Некорректный формат email", false);

        int code = Random.Shared.Next(100000, 1000000);

        if (TestData(email)) 
        {
            Console.WriteLine(code);
            _codes[email] = (code, DateTime.UtcNow.AddMinutes(7));
            return new Response("Отправка кода для тестовых почт", "Код подтверждения находиться в консоли", true); 
        }

        string smtpServer = "smtp.gmail.com";
        int smtpPort = 587;

        string from = Environment.GetEnvironmentVariable("MAIL_APP_NAME");
        string password = Environment.GetEnvironmentVariable("MAIL_APP_PASSWORD");

        Console.WriteLine(from ?? "NULL");
        Console.WriteLine(password ?? "NULL");

        if (string.IsNullOrEmpty(from) || string.IsNullOrEmpty(password))
            return new Response("Отправка кода", "Ошибка конфигурации почтового сервера", false);

        try
        {
            using MailMessage msg = new MailMessage();
            msg.From = new MailAddress(from);
            msg.To.Add(email);
            msg.Subject = "Код подтверждения";
            msg.IsBodyHtml = true;
            msg.Body = $@"<div style='font-family:Arial, sans-serif; padding:20px;'>
                            <center>
                                <div style='max-width:300px; margin:auto; background:#D9D9D9; padding:25px; border-radius:10px; box-shadow:0 2px 10px rgba(0,0,0,0.1);'>
                                    <h2 style='color: #000; text-align:center;'>Подтверждение входа</h2>
                                    <p style='font-size:16px; color:#000;'>
                                        Ваш код подтверждения входа:
                                    </p>
                                    <div style='text-align:center; margin:25px 0;'>
                                        <span style='font-size:32px; font-weight:bold; color:#075F67; border: #9d9d9d solid 4px; border-radius: 18px; padding: 10px; letter-spacing: 4px;'>
                                            {code}
                                        </span>
                                    </div>
                                    <p style='font-size:14px; color:#000;'>
                                        Код действует 7 минут.
                                    </p>
                                </div>
                            </center>
                        </div>";

            using SmtpClient smtp = new SmtpClient(smtpServer, smtpPort);
            smtp.EnableSsl = true;
            smtp.Credentials = new NetworkCredential(from, password);
            smtp.Timeout = 10000;

            smtp.Send(msg);

            _codes[email] = (code, DateTime.UtcNow.AddMinutes(7));
            RemoveExpiredCodes();

            return new Response("Отправка кода", "Код подтверждения отправлен", true);
        }
        catch (SmtpException ex)
        {
            return new Response("Отправка кода", $"Ошибка SMTP: {GetSmtpErrorMessage(ex.StatusCode)}", false);
        }
        catch (ArgumentNullException ex)
        {
            return new Response("Отправка кода", $"Ошибка в параметрах: {ex.Message}", false);
        }
        catch (InvalidOperationException ex)
        {
            return new Response("Отправка кода", $"Ошибка операции: {ex.Message}", false);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Критическая ошибка при отправке письма: {ex}");
            return new Response("Отправка кода", "Произошла ошибка при отправке. Попробуйте позже", false);
        }
    }

    public Response CheckCode(string email, int inputCode)
    {
        if (string.IsNullOrWhiteSpace(email))
            return new Response("Проверка кода", "Email не может быть пустым", false);

        if (inputCode < 100000 || inputCode > 999999)
            return new Response("Проверка кода", "Код должен быть 6-значным числом", false);

        RemoveExpiredCodes();

        bool isExistsMail = _codes.TryGetValue(email, out var tuple);

        if (isExistsMail && inputCode == tuple.code && tuple.deleteDate >= DateTime.UtcNow)
        {
            _codes.Remove(email);
            return new Response("Проверка кода", "Код подтвержден успешно", true);
        }
        else
        {
            if (isExistsMail)
                _codes.Remove(email);

            string errorMessage = !isExistsMail ? "Код не найден или истек срок действия" : "Неверный код подтверждения";
            return new Response("Проверка кода", errorMessage, false);
        }
    }

    private void RemoveExpiredCodes()
    {
        var expiredKeys = _codes
            .Where(x => x.Value.deleteDate < DateTime.UtcNow)
            .Select(x => x.Key)
            .ToList();

        foreach (var key in expiredKeys)
            _codes.Remove(key);
    }

    private bool IsValidEmail(string email)
    {
        try
        {
            var addr = new MailAddress(email);
            return addr.Address == email;
        }
        catch
        {
            return false;
        }
    }

    private string GetSmtpErrorMessage(SmtpStatusCode statusCode)
    {
        return statusCode switch
        {
            SmtpStatusCode.MailboxBusy => "Почтовый ящик занят, попробуйте позже",
            SmtpStatusCode.MailboxUnavailable => "Почтовый ящик недоступен",
            SmtpStatusCode.ExceededStorageAllocation => "Превышен лимит хранилища",
            SmtpStatusCode.TransactionFailed => "Ошибка транзакции",
            SmtpStatusCode.GeneralFailure => "Общая ошибка SMTP",
            SmtpStatusCode.ServiceNotAvailable => "Сервис недоступен",
            SmtpStatusCode.ClientNotPermitted => "Клиент не разрешен",
            _ => $"Ошибка SMTP (код: {statusCode})"
        };
    }

    public Dictionary<string, DateTime> GetActiveCodes()
    {
        RemoveExpiredCodes();
        return _codes.ToDictionary(x => x.Key, x => x.Value.deleteDate);
    }

    public bool RemoveCode(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return false;

        return _codes.Remove(email);
    }

    public bool TestData(string email) 
    {
        return email.Contains("@example.com") ? true : false;  
    }
}