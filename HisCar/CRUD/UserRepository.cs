using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

public class UserRepository
{
    private readonly string _filePath;
    private List<User> _users = new();

    // Регулярные выражения для валидации
    private static readonly Regex RegLogin = new Regex("^[a-zA-Zа-яА-ЯёЁ]{4,}$");
    private static readonly Regex RegPassword = new Regex(@"^[a-zA-Zа-яА-ЯёЁ0-9!@#$%^&*]{4,}$");
    private static readonly Regex RegEmail = new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");

    public UserRepository(string fileName)
    {
        string dataFolder = Path.Combine(AppContext.BaseDirectory, "Data");

        if (!Directory.Exists(dataFolder))
            Directory.CreateDirectory(dataFolder);

        _filePath = Path.Combine(dataFolder, fileName);

        if (!File.Exists(_filePath))
        {
            var defaultUsers = CreateDefaultUsers();

            File.WriteAllText(
                _filePath,
                JsonSerializer.Serialize(
                    defaultUsers,
                    new JsonSerializerOptions
                    {
                        WriteIndented = true
                    }));
        }

        LoadData();
    }

    private List<User> CreateDefaultUsers()
    {
        var defaultUsers = new List<User>();

        var admin = new User
        {
            Id = 1,
            Login = "admin",
            Email = "admin@example.com",
            PasswordHash = HashPassword("admin123"),
            CreatedAt = DateTime.UtcNow,
            Role = "admin",
            Favorites = new List<int>(),
        };
        defaultUsers.Add(admin);

        var user = new User
        {
            Id = 2,
            Login = "user",
            Email = "user@example.com",
            PasswordHash = HashPassword("user123"),
            CreatedAt = DateTime.UtcNow,
            Role = "user",
            Favorites = new List<int>(),
        };
        defaultUsers.Add(user);

        return defaultUsers;
    }

    private void LoadData()
    {
        string json = File.ReadAllText(_filePath);

        _users = JsonSerializer.Deserialize<List<User>>(json)
                 ?? new List<User>();
    }

    private void SaveData()
    {
        string json = JsonSerializer.Serialize(
            _users,
            new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            });

        File.WriteAllText(_filePath, json);
    }

    private string HashPassword(string password)
    {
        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(password);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToBase64String(hash);
    }

    // Валидация логина
    public Response ValidateLogin(string login)
    {
        if (string.IsNullOrWhiteSpace(login))
            return new Response("Валидация логина: Ошибка", "Логин не может быть пустым", false);

        if (!RegLogin.IsMatch(login))
            return new Response("Валидация логина: Ошибка", "Логин должен содержать минимум 4 буквы (только буквы, включая русские)", false);

        return new Response("Валидация логина: Успех", "Логин корректен", true);
    }

    // Валидация пароля
    public Response ValidatePassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password))
            return new Response("Валидация пароля: Ошибка", "Пароль не может быть пустым", false);

        if (!RegPassword.IsMatch(password))
            return new Response("Валидация пароля: Ошибка", "Пароль должен содержать минимум 4 символов (буквы, цифры, спецсимволы !@#$%^&*)", false);

        return new Response("Валидация пароля: Успех", "Пароль корректен", true);
    }

    // Валидация email
    public Response ValidateEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return new Response("Валидация email: Ошибка", "Email не может быть пустым", false);

        if (!RegEmail.IsMatch(email))
            return new Response("Валидация email: Ошибка", "Некорректный формат email", false);

        return new Response("Валидация email: Успех", "Email корректен", true);
    }

    // Проверка уникальности логина
    public Response ValidateUniqueLogin(string login, int? excludeUserId = null)
    {
        var existingUser = _users.FirstOrDefault(u =>
            u.Login.Equals(login, StringComparison.OrdinalIgnoreCase) &&
            (excludeUserId == null || u.Id != excludeUserId));

        if (existingUser != null)
            return new Response("Проверка уникальности логина: Ошибка", $"Пользователь с логином '{login}' уже существует", false);

        return new Response("Проверка уникальности логина: Успех", "Логин уникален", true);
    }

    // Проверка уникальности email
    public Response ValidateUniqueEmail(string email, int? excludeUserId = null)
    {
        var existingUser = _users.FirstOrDefault(u =>
            u.Email.Equals(email, StringComparison.OrdinalIgnoreCase) &&
            (excludeUserId == null || u.Id != excludeUserId));

        if (existingUser != null)
            return new Response("Проверка уникальности email: Ошибка", $"Пользователь с email '{email}' уже существует", false);

        return new Response("Проверка уникальности email: Успех", "Email уникален", true);
    }

    // Получение всех пользователей
    public Response GetAll()
    {
        try
        {
            return new Response("Получение всех пользователей: Успех", JsonSerializer.Serialize(_users), true);
        }
        catch (Exception ex)
        {
            return new Response("Получение всех пользователей: Ошибка", $"Ошибка при получении пользователей: {ex.Message}", false);
        }
    }

    // Получение пользователя по ID
    public Response GetById(int id)
    {
        try
        {
            var user = _users.FirstOrDefault(u => u.Id == id);
            if (user != null)
                return new Response("Получение пользователя по ID: Успех", JsonSerializer.Serialize(user), true);
            else
                return new Response("Получение пользователя по ID: Ошибка", $"Пользователь с ID {id} не найден", false);
        }
        catch (Exception ex)
        {
            return new Response("Получение пользователя по ID: Ошибка", $"Ошибка при получении пользователя: {ex.Message}", false);
        }
    }

    // Получение пользователя по логину
    public Response GetByLogin(string login)
    {
        try
        {
            var user = _users.FirstOrDefault(u => u.Login.Equals(login, StringComparison.OrdinalIgnoreCase));
            if (user != null)
                return new Response("Получение пользователя по логину: Успех", JsonSerializer.Serialize(user), true);
            else
                return new Response("Получение пользователя по логину: Ошибка", $"Пользователь с логином '{login}' не найден", false);
        }
        catch (Exception ex)
        {
            return new Response("Получение пользователя по логину: Ошибка", $"Ошибка при получении пользователя: {ex.Message}", false);
        }
    }

    // Получение пользователя по email
    public Response GetByEmail(string email)
    {
        try
        {
            var user = _users.FirstOrDefault(u => u.Email.Equals(email, StringComparison.OrdinalIgnoreCase));
            if (user != null)
                return new Response("Получение пользователя по email: Успех", JsonSerializer.Serialize(user), true);
            else
                return new Response("Получение пользователя по email: Ошибка", $"Пользователь с email '{email}' не найден", false);
        }
        catch (Exception ex)
        {
            return new Response("Получение пользователя по email: Ошибка", $"Ошибка при получении пользователя: {ex.Message}", false);
        }
    }

    // Аутентификация пользователя
    public Response Authenticate(string login, string password)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
                return new Response("Аутентификация: Ошибка", "Логин и пароль не могут быть пустыми", false);

            var user = _users.FirstOrDefault(u => u.Login.Equals(login, StringComparison.OrdinalIgnoreCase));
            if (user != null && user.PasswordHash == HashPassword(password))
                return new Response("Аутентификация: Успех", JsonSerializer.Serialize(user), true);
            else
                return new Response("Аутентификация: Ошибка", "Неверный логин или пароль", false);
        }
        catch (Exception ex)
        {
            return new Response("Аутентификация: Ошибка", $"Ошибка при аутентификации: {ex.Message}", false);
        }
    }

    // Добавление пользователя
    public Response Add(User user, string plainPassword)
    {
        try
        {
            var loginValidation = ValidateLogin(user.Login);
            if (!loginValidation.IsSuccess)
                return loginValidation;

            var emailValidation = ValidateEmail(user.Email);
            if (!emailValidation.IsSuccess)
                return emailValidation;

            var passwordValidation = ValidatePassword(plainPassword);
            if (!passwordValidation.IsSuccess)
                return passwordValidation;

            var uniqueLoginValidation = ValidateUniqueLogin(user.Login);
            if (!uniqueLoginValidation.IsSuccess)
                return uniqueLoginValidation;

            var uniqueEmailValidation = ValidateUniqueEmail(user.Email);
            if (!uniqueEmailValidation.IsSuccess)
                return uniqueEmailValidation;

            user.Id = _users.Any() ? _users.Max(u => u.Id) + 1 : 1;
            user.PasswordHash = HashPassword(plainPassword);
            user.CreatedAt = DateTime.UtcNow;
            user.Role = "user";
            user.Favorites = new List<int>();
            _users.Add(user);
            SaveData();

            return new Response("Добавление пользователя: Успех", $"Пользователь '{user.Login}' добавлен", true);
        }
        catch (Exception ex)
        {
            return new Response("Добавление пользователя: Ошибка", $"Ошибка при добавлении пользователя: {ex.Message}", false);
        }
    }

    // Обновление пользователя
    public Response Update(User user)
    {
        try
        {
            if (user == null)
                return new Response("Обновление пользователя: Ошибка", "Пользователь не может быть null", false);

            if (user.Id <= 0)
                return new Response("Обновление пользователя: Ошибка", "Некорректный ID пользователя", false);

            var loginValidation = ValidateLogin(user.Login);
            if (!loginValidation.IsSuccess)
                return loginValidation;

            var emailValidation = ValidateEmail(user.Email);
            if (!emailValidation.IsSuccess)
                return emailValidation;

            var uniqueLoginValidation = ValidateUniqueLogin(user.Login, user.Id);
            if (!uniqueLoginValidation.IsSuccess)
                return uniqueLoginValidation;

            var uniqueEmailValidation = ValidateUniqueEmail(user.Email, user.Id);
            if (!uniqueEmailValidation.IsSuccess)
                return uniqueEmailValidation;

            var existing = _users.FirstOrDefault(u => u.Id == user.Id);
            if (existing != null)
            {
                existing.Login = user.Login;
                existing.Email = user.Email;
                SaveData();
                return new Response("Обновление пользователя: Успех", $"Пользователь с ID {user.Id} обновлён", true);
            }
            else
            {
                return new Response("Обновление пользователя: Ошибка", $"Пользователь с ID {user.Id} не найден", false);
            }
        }
        catch (Exception ex)
        {
            return new Response("Обновление пользователя: Ошибка", $"Ошибка при обновлении пользователя: {ex.Message}", false);
        }
    }

    // Изменение пароля
    public Response ChangePassword(int userId, string newPassword)
    {
        try
        {
            if (userId <= 0)
                return new Response("Изменение пароля: Ошибка", "Некорректный ID пользователя", false);

            var passwordValidation = ValidatePassword(newPassword);
            if (!passwordValidation.IsSuccess)
                return passwordValidation;

            var user = _users.FirstOrDefault(u => u.Id == userId);
            if (user != null)
            {
                user.PasswordHash = HashPassword(newPassword);
                SaveData();
                return new Response("Изменение пароля: Успех", $"Пароль для пользователя с ID {userId} изменён", true);
            }
            else
            {
                return new Response("Изменение пароля: Ошибка", $"Пользователь с ID {userId} не найден", false);
            }
        }
        catch (Exception ex)
        {
            return new Response("Изменение пароля: Ошибка", $"Ошибка при изменении пароля: {ex.Message}", false);
        }
    }

    // Удаление пользователя
    public Response Delete(int id)
    {
        try
        {
            if (id <= 0)
                return new Response("Удаление пользователя: Ошибка", "Некорректный ID пользователя", false);

            var user = _users.FirstOrDefault(u => u.Id == id);
            if (user != null)
            {
                _users.Remove(user);
                SaveData();
                return new Response("Удаление пользователя: Успех", $"Пользователь с ID {id} удалён", true);
            }
            else
            {
                return new Response("Удаление пользователя: Ошибка", $"Пользователь с ID {id} не найден", false);
            }
        }
        catch (Exception ex)
        {
            return new Response("Удаление пользователя: Ошибка", $"Ошибка при удалении пользователя: {ex.Message}", false);
        }
    }

    // Добавление в избранное
    public Response AddFavorite(int userId, int materialId)
    {
        try
        {
            if (userId <= 0)
                return new Response("Добавление в избранное: Ошибка", "Некорректный ID пользователя", false);

            if (materialId <= 0)
                return new Response("Добавление в избранное: Ошибка", "Некорректный ID материала", false);

            var user = _users.FirstOrDefault(u => u.Id == userId);
            if (user == null)
                return new Response("Добавление в избранное: Ошибка", $"Пользователь с ID {userId} не найден", false);

            if (!user.Favorites.Contains(materialId))
            {
                user.Favorites.Add(materialId);
                SaveData();
                return new Response("Добавление в избранное: Успех", $"Материал {materialId} добавлен в избранное пользователя {userId}", true);
            }
            else
            {
                return new Response("Добавление в избранное: Ошибка", $"Материал {materialId} уже есть в избранном у пользователя {userId}", false);
            }
        }
        catch (Exception ex)
        {
            return new Response("Добавление в избранное: Ошибка", $"Ошибка при добавлении в избранное: {ex.Message}", false);
        }
    }

    // Удаление из избранного
    public Response RemoveFavorite(int userId, int materialId)
    {
        try
        {
            if (userId <= 0)
                return new Response("Удаление из избранного: Ошибка", "Некорректный ID пользователя", false);

            if (materialId <= 0)
                return new Response("Удаление из избранного: Ошибка", "Некорректный ID материала", false);

            var user = _users.FirstOrDefault(u => u.Id == userId);
            if (user != null && user.Favorites.Contains(materialId))
            {
                user.Favorites.Remove(materialId);
                SaveData();
                return new Response("Удаление из избранного: Успех", $"Материал {materialId} удалён из избранного пользователя {userId}", true);
            }
            else
            {
                return new Response("Удаление из избранного: Ошибка", $"Материал {materialId} не найден в избранном у пользователя {userId}", false);
            }
        }
        catch (Exception ex)
        {
            return new Response("Удаление из избранного: Ошибка", $"Ошибка при удалении из избранного: {ex.Message}", false);
        }
    }

    // Получение избранного
    public Response GetFavorites(int userId)
    {
        try
        {
            if (userId <= 0)
                return new Response("Получение избранного: Ошибка", "Некорректный ID пользователя", false);

            var user = _users.FirstOrDefault(u => u.Id == userId);
            if (user != null)
                return new Response("Получение избранного: Успех", JsonSerializer.Serialize(user.Favorites), true);
            else
                return new Response("Получение избранного: Ошибка", $"Пользователь с ID {userId} не найден", false);
        }
        catch (Exception ex)
        {
            return new Response("Получение избранного: Ошибка", $"Ошибка при получении избранного: {ex.Message}", false);
        }
    }

    // Изменение роли пользователя
    public Response SetRole(int userId, string role)
    {
        try
        {
            if (userId <= 0)
                return new Response("Изменение роли: Ошибка", "Некорректный ID пользователя", false);

            if (string.IsNullOrWhiteSpace(role))
                return new Response("Изменение роли: Ошибка", "Роль не может быть пустой", false);

            var validRoles = new[] { "user", "admin", "moderator" };
            if (!validRoles.Contains(role.ToLower()))
                return new Response("Изменение роли: Ошибка", $"Роль должна быть одной из: {string.Join(", ", validRoles)}", false);

            var user = _users.FirstOrDefault(u => u.Id == userId);
            if (user != null)
            {
                user.Role = role.ToLower();
                SaveData();
                return new Response("Изменение роли: Успех", $"Роль пользователя {userId} изменена на '{role}'", true);
            }
            else
            {
                return new Response("Изменение роли: Ошибка", $"Пользователь с ID {userId} не найден", false);
            }
        }
        catch (Exception ex)
        {
            return new Response("Изменение роли: Ошибка", $"Ошибка при изменении роли: {ex.Message}", false);
        }
    }
}