var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<IUserRepository, UserRepository>();

var app = builder.Build();

app.MapGet("/", (IUserRepository repository) =>
{
    var users = repository.GetAll();

    string html = "<h1>Управління користувачами</h1>";

    html += "<a href='/users'>Всі користувачі</a><br>";
    html += "<a href='/users/add'>Додати користувача</a>";

    return Results.Content(html, "text/html; charset=utf-8");
});

app.MapGet("/users", (IUserRepository repository) =>
{
    var users = repository.GetAll();

    string html = "<h1>Всі користувачі</h1>";

    if (users.Count == 0)
    {
        html += "<p>Користувачів немає.</p>";
    }
    else
    {
        foreach (var user in users)
        {
            html += "<div>";
            html += $"<b>ID:</b> {user.Id}<br>";
            html += $"<b>Ім'я:</b> {user.Name}<br>";
            html += $"<b>Вік:</b> {user.Age}<br>";
            html += $"<a href='/users/{user.Id}'>Переглянути</a> | ";
            html += $"<a href='/users/edit/{user.Id}'>Редагувати</a> | ";
            html += $"<a href='/users/delete/{user.Id}'>Видалити</a>";
            html += "</div><hr>";
        }
    }

    html += "<a href='/'>На головну</a>";

    return Results.Content(html, "text/html; charset=utf-8");
});

app.MapGet("/users/add", () =>
{
    string html = "<h1>Додати користувача</h1>";

    html += "<form method='post' action='/users/add'>";
    html += "Ім'я: <input name='name'><br><br>";
    html += "Вік: <input name='age' type='number'><br><br>";
    html += "<button type='submit'>Додати</button>";
    html += "</form>";

    html += "<br><a href='/users'>Назад</a>";

    return Results.Content(html, "text/html; charset=utf-8");
});

app.MapPost("/users/add", async (HttpRequest request, IUserRepository repository) =>
{
    var form = await request.ReadFormAsync();

    string name = form["name"].ToString();

    if (!int.TryParse(form["age"], out int age))
    {
        return Results.BadRequest("Неправильний формат віку.");
    }

    if (string.IsNullOrWhiteSpace(name))
    {
        return Results.BadRequest("Ім'я не може бути порожнім.");
    }

    var user = new User
    {
        Name = name,
        Age = age
    };

    repository.Add(user);

    return Results.Redirect("/users");
});

app.MapGet("/users/{id}", (string id, IUserRepository repository) =>
{
    if (!int.TryParse(id, out int userId))
    {
        return Results.BadRequest("ID повинен бути числом.");
    }

    var user = repository.GetById(userId);

    if (user == null)
    {
        return Results.NotFound("Користувача з таким ID не існує.");
    }

    string html = "<h1>Інформація про користувача</h1>";

    html += $"<p><b>ID:</b> {user.Id}</p>";
    html += $"<p><b>Ім'я:</b> {user.Name}</p>";
    html += $"<p><b>Вік:</b> {user.Age}</p>";

    html += $"<a href='/users/edit/{user.Id}'>Редагувати</a><br>";
    html += $"<a href='/users/delete/{user.Id}'>Видалити</a><br>";
    html += "<a href='/users'>Назад</a>";

    return Results.Content(html, "text/html; charset=utf-8");
});

app.MapGet("/users/edit/{id}", (string id, IUserRepository repository) =>
{
    if (!int.TryParse(id, out int userId))
    {
        return Results.BadRequest("ID повинен бути числом.");
    }

    var user = repository.GetById(userId);

    if (user == null)
    {
        return Results.NotFound("Користувача не знайдено.");
    }

    string html = "<h1>Редагування користувача</h1>";

    html += $"<form method='post' action='/users/edit/{user.Id}'>";
    html += $"Ім'я: <input name='name' value='{user.Name}'><br><br>";
    html += $"Вік: <input name='age' type='number' value='{user.Age}'><br><br>";
    html += "<button type='submit'>Зберегти</button>";
    html += "</form>";

    html += "<br><a href='/users'>Назад</a>";

    return Results.Content(html, "text/html; charset=utf-8");
});

app.MapPost("/users/edit/{id}", async (
    string id,
    HttpRequest request,
    IUserRepository repository) =>
{
    if (!int.TryParse(id, out int userId))
    {
        return Results.BadRequest("ID повинен бути числом.");
    }

    var user = repository.GetById(userId);

    if (user == null)
    {
        return Results.NotFound("Користувача не знайдено.");
    }

    var form = await request.ReadFormAsync();

    string name = form["name"].ToString();

    if (!int.TryParse(form["age"], out int age))
    {
        return Results.BadRequest("Неправильний формат віку.");
    }

    if (string.IsNullOrWhiteSpace(name))
    {
        return Results.BadRequest("Ім'я не може бути порожнім.");
    }

    user.Name = name;
    user.Age = age;

    repository.Update(user);

    return Results.Redirect($"/users/{user.Id}");
});

app.MapGet("/users/delete/{id}", (string id, IUserRepository repository) =>
{
    if (!int.TryParse(id, out int userId))
    {
        return Results.BadRequest("ID повинен бути числом.");
    }

    var user = repository.GetById(userId);

    if (user == null)
    {
        return Results.NotFound("Користувача не знайдено.");
    }

    repository.Delete(userId);

    return Results.Redirect("/users");
});

app.Run();

class User
{
    public int Id { get; set; }
    public string Name { get; set; } = " ";
    public int Age { get; set; }
}

interface IUserRepository
{
    void Add(User user);
    bool Delete(int id);
    User? GetById(int id);
    bool Update(User user);
    List<User> GetAll();
}

class UserRepository : IUserRepository
{
    private readonly List<User> users = new();
    private int nextId = 1;
    public void Add(User user)
    {
        user.Id = nextId++;

        users.Add(user);
    }
    public bool Delete(int id)
    {
        var user = GetById(id);
        if (user == null)
        {
            return false;
        }
        users.Remove(user);
        return true;
    }
    public User? GetById(int id)
    {
        return users.FirstOrDefault(x => x.Id == id);
    }

    public bool Update(User user)
    {
        var oldUser = GetById(user.Id);

        if (oldUser == null)
        {
            return false;
        }

        oldUser.Name = user.Name;
        oldUser.Age = user.Age;

        return true;
    }
    public List<User> GetAll()
    {
        return users;
    }
}