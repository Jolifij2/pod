using System;
using System.Linq; // Для LINQ-методов, таких как FirstOrDefault, Any, Select, Max
using System.Collections.Generic; // Для List и Dictionary
using System.Security.Cryptography; // Может понадобиться для хеширования паролей в реальном приложении
using System.Diagnostics; // Для Debug.WriteLine

// --- СЕКЦИЯ 1: Модели Данных (Entities) ---

// Перечисление для определения ролей
public enum UserRole
{
    Parent,
    Employee,
    Director
}

// Базовая информация о пользователе (для аутентификации)
public class User
{
    public string Login { get; set; }
    // В реальном приложении используйте хеширование паролей!
    // Для примера используем простой строковый пароль.
    public string PasswordHash { get; set; } 
    public UserRole Role { get; set; }

    // Конструктор для создания копии (для базового класса)
    public User(User other)
    {
        this.Login = other.Login;
        this.PasswordHash = other.PasswordHash; // Копируем строку (неглубокое копирование)
        this.Role = other.Role;
    }

    // Пустой конструктор для использования MemberwiseClone или других целей
    public User() {}
}

// Информация о Ребенке
public class Child
{
    public int ChildId { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string ParentLogin { get; set; } // Кто привязан к ребенку

    // Конструктор копирования
    public Child(Child other)
    {
        this.ChildId = other.ChildId;
        this.FirstName = other.FirstName;
        this.LastName = other.LastName;
        this.ParentLogin = other.ParentLogin;
    }

    // Пустой конструктор
    public Child() {}
}

// Информация о Сотруднике (наследуется от User)
public class Employee : User
{
    public int EmployeeId { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string PhoneNumber { get; set; }
    public string Position { get; set; }

    // Конструктор копирования
    public Employee(Employee other) : base(other) // Вызываем конструктор базового класса
    {
        this.EmployeeId = other.EmployeeId;
        this.FirstName = other.FirstName;
        this.LastName = other.LastName;
        this.PhoneNumber = other.PhoneNumber;
        this.Position = other.Position;
    }

    // Пустой конструктор
    public Employee() : base() {}
}

// Для родителя мы можем использовать базовый класс User, 
// но ему потребуется привязка к детям.
public class ParentUser : User
{
    public List<Child> MyChildren { get; set; } = new List<Child>();

    // Конструктор копирования
    public ParentUser(ParentUser other) : base(other)
    {
        this.MyChildren = new List<Child>();
        if (other.MyChildren != null)
        {
            foreach (var child in other.MyChildren)
            {
                this.MyChildren.Add(new Child(child)); // Глубокое копирование списка детей
            }
        }
    }

    // Пустой конструктор
    public ParentUser() : base() {}
}


// --- СЕКЦИЯ 2: Сервис Данных (Data Service) ---

public static class DataService
{
    // Хранилище пользователей (имитация таблицы пользователей)
    private static readonly Dictionary<string, User> Users = new Dictionary<string, User>();

    // Хранилище детей
    private static List<Child> Children = new List<Child>();

    // Хранилище сотрудников (включая директора)
    private static List<Employee> Employees = new List<Employee>();

    static DataService()
    {
        // 1. Инициализация данных для демонстрации
        InitializeData();
    }

    private static void InitializeData()
    {
        // --- 1. Сотрудники и Директор ---
        var director = new Employee
        {
            Login = "director",
            PasswordHash = "director123", // В реальном приложении: хеш пароля!
            Role = UserRole.Director,
            EmployeeId = 1,
            FirstName = "Анна",
            LastName = "Иванова",
            PhoneNumber = "8-900-555-1111",
            Position = "Директор"
        };
        var employee = new Employee
        {
            Login = "worker",
            PasswordHash = "worker123",
            Role = UserRole.Employee,
            EmployeeId = 2,
            FirstName = "Петр",
            LastName = "Сидоров",
            PhoneNumber = "8-900-555-2222",
            Position = "Воспитатель"
        };
        Employees.Add(director);
        Employees.Add(employee);
        Users.Add(director.Login, director);
        Users.Add(employee.Login, employee);


        // --- 2. Дети и Родители ---
        var parent = new ParentUser
        {
            Login = "parent",
            PasswordHash = "parent123",
            Role = UserRole.Parent
        };
        Users.Add(parent.Login, parent);

        var child1 = new Child { ChildId = 101, FirstName = "Маша", LastName = "Петрова", ParentLogin = "parent" };
        var child2 = new Child { ChildId = 102, FirstName = "Коля", LastName = "Иванов", ParentLogin = "parent" };

        Children.Add(child1);
        Children.Add(child2);
        parent.MyChildren.Add(child1);
        parent.MyChildren.Add(child2);
    }

    // --- Методы для аутентификации ---
    public static User Authenticate(string login, string password)
    {
        if (Users.TryGetValue(login, out User user))
        {
            // ВАЖНО: Здесь должно быть сравнение хешей!
            // Для примера сравниваем строки напрямую.
            if (user.PasswordHash == password)
            {
                return user;
            }
        }
        return null;
    }

    // --- Методы для получения данных (Только для чтения) ---

    // Исправленная версия: создает копии объектов Employee
    public static List<Employee> GetAllEmployees()
    {
        List<Employee> copiedEmployees = new List<Employee>();
        foreach (var emp in Employees)
        {
            copiedEmployees.Add(new Employee(emp)); // Используем конструктор копирования
        }
        return copiedEmployees;
    }

    // Исправленная версия: создает копии объектов Child
    public static List<Child> GetAllChildren()
    {
        List<Child> copiedChildren = new List<Child>();
        foreach (var child in Children)
        {
            copiedChildren.Add(new Child(child)); // Используем конструктор копирования
        }
        return copiedChildren;
    }

    public static ParentUser GetParentByLogin(string login)
    {
        if (Users.ContainsKey(login) && Users[login] is ParentUser parent)
        {
            // Важно: Возвращаем именно ParentUser, который содержит список детей.
            // Мы создаем глубокую копию, чтобы избежать модификации исходных данных
            // через копию родителя, если она будет изменена.
            return new ParentUser(parent); 
        }
        return null; // Или можно выбросить исключение, если родитель не найден
    }

    // --- Методы для Директора (Изменение данных) ---

    public static void Director_UpdateChildName(int childId, string newFirstName)
    {
        var child = Children.FirstOrDefault(c => c.ChildId == childId);
        if (child != null)
        {
            child.FirstName = newFirstName;
            Console.WriteLine($"[DB LOG] Имя ребенка {childId} обновлено на '{newFirstName}'.");
        }
    }

    public static void Director_AddChild(string firstName, string lastName, string parentLogin)
    {
        var newChild = new Child
        {
            ChildId = Children.Count > 0 ? Children.Max(c => c.ChildId) + 1 : 1,
            FirstName = firstName,
            LastName = lastName,
            ParentLogin = parentLogin
        };
        Children.Add(newChild);

        // Привязываем к родителю, если он существует
        if (Users.ContainsKey(parentLogin) && Users[parentLogin] is ParentUser parent)
        {
            parent.MyChildren.Add(newChild);
        }
        else
        {
            Console.WriteLine($"[DB LOG] ВНИМАНИЕ: Родитель с логином '{parentLogin}' не найден. Ребенок добавлен без привязки.");
        }
        Console.WriteLine($"[DB LOG] Добавлен новый ребенок: {firstName} {lastName}.");
    }

    public static void Director_UpdateEmployeeContact(string login, string newPhone)
    {
        var employee = Employees.FirstOrDefault(e => e.Login == login);
        if (employee != null)
        {
            employee.PhoneNumber = newPhone;
            Console.WriteLine($"[DB LOG] Телефон сотрудника '{login}' обновлен.");
        }
    }
}

// --- СЕКЦИЯ 3: Приложение (UI Logic) ---

public class Program
{
    public static void Main(string[] args)
    {
        Console.WriteLine("--- Система управления Детским Садом ---");

        User currentUser = LoginScreen();

        if (currentUser == null)
        {
            Console.WriteLine("Ошибка аутентификации. Неверный логин или пароль.");
            Console.WriteLine("Нажмите Enter для выхода.");
            Console.ReadLine();
            return;
        }

        Console.WriteLine($"\nУспешный вход! Ваша роль: {currentUser.Role}");
        Console.WriteLine("-------------------------------------");

        // Маршрутизация в зависимости от роли
        switch (currentUser.Role)
        {
            case UserRole.Parent:
                HandleParentView(currentUser.Login);
                break;
            case UserRole.Employee:
                HandleEmployeeView(currentUser.Login);
                break;
            case UserRole.Director:
                HandleDirectorView(currentUser.Login);
                break;
            default:
                Console.WriteLine("Неизвестная роль пользователя.");
                break;
        }

        Console.WriteLine("\nНажмите Enter для завершения.");
        Console.ReadLine();
    }

    // Экран входа
    static User LoginScreen()
    {
        Console.Write("Введите логин: ");
        string login = Console.ReadLine();
        Console.Write("Введите пароль: ");
        string password = Console.ReadLine();

        return DataService.Authenticate(login, password);
    }

    // --- Логика для Родителя (Только чтение) ---
    static void HandleParentView(string parentLogin)
    {
        var parent = DataService.GetParentByLogin(parentLogin);

        if (parent == null)
        {
            Console.WriteLine("Ошибка: Не удалось найти информацию о родителе.");
            return;
        }

        Console.WriteLine("\n--- Информация о Ваших детях ---");
        if (parent.MyChildren.Any())
        {
            foreach (var child in parent.MyChildren)
            {
                Console.WriteLine($"- {child.FirstName} {child.LastName} (ID: {child.ChildId})");
            }
        }
        else
        {
            Console.WriteLine("У вас не привязано детей.");
        }

        // Родитель видит общую информацию о работниках (без личных данных)
        Console.WriteLine("\n--- Список сотрудников (Общая информация) ---");
        // Фильтруем, чтобы директор не отображался как простой работник
        var visibleEmployees = DataService.GetAllEmployees().Where(e => e.Role != UserRole.Director);
        if (visibleEmployees.Any())
        {
            foreach (var emp in visibleEmployees)
            {
                Console.WriteLine($"[Работник] {emp.FirstName} {emp.LastName}, Должность: {emp.Position}");
            }
        }
        else
        {
            Console.WriteLine("Нет доступных сотрудников.");
        }
    }

    // --- Логика для Работника (Только чтение) ---
    static void HandleEmployeeView(string employeeLogin)
    {
        // Работник видит ту же информацию, что и родитель, плюс список всех детей
        Console.WriteLine("\n--- Список ВСЕХ детей в саду ---");
        var allChildren = DataService.GetAllChildren();
        if (allChildren.Any())
        {
            foreach (var child in allChildren)
            {
                Console.WriteLine($"- {child.FirstName} {child.LastName} (ID: {child.ChildId})");
            }
        }
        else
        {
            Console.WriteLine("В саду пока нет детей.");
        }

        Console.WriteLine("\n--- Список всех сотрудников ---");
        var allEmployees = DataService.GetAllEmployees();
        if (allEmployees.Any())
        {
            foreach (var emp in allEmployees)
            {
                Console.WriteLine($"* {emp.FirstName} {emp.LastName} ({emp.Role}) | ID: {emp.EmployeeId} | Должность: {emp.Position}");
            }
        }
        else
        {
            Console.WriteLine("Нет зарегистрированных сотрудников.");
        }
        
        // Работник не может редактировать данные
        Console.WriteLine("\nВНИМАНИЕ: Редактирование данных для вашей роли запрещено.");
    }

    // --- Логика для Директора (Чтение и Запись) ---
    static void HandleDirectorView(string directorLogin)
    {
        // 1. Чтение: Видит ВСЕ
        Console.WriteLine("\n--- Сводная информация для Директора ---");
        
        // Информация о Детях
        Console.WriteLine("\n[ДЕТИ]");
        var children = DataService.GetAllChildren();
        if (children.Any())
        {
            foreach (var child in children)
            {
                Console.WriteLine($"- ID {child.ChildId}: {child.FirstName} {child.LastName} (Привязан к родителю: {child.ParentLogin})");
            }
        }
        else
        {
            Console.WriteLine("В саду пока нет детей.");
        }

        // Информация о Сотрудниках (с личными данными)
        Console.WriteLine("\n[СОТРУДНИКИ - Личные данные]");
        var employees = DataService.GetAllEmployees();
        if (employees.Any())
        {
            foreach (var emp in employees)
            {
                Console.WriteLine($"* {emp.FirstName} {emp.LastName} ({emp.Role}) | ID: {emp.EmployeeId} | Телефон: {emp.PhoneNumber}");
            }
        }
        else
        {
            Console.WriteLine("Нет зарегистрированных сотрудников.");
        }

        // 2. Редактирование
        Console.WriteLine("\n--- Редактирование данных ---");
        
        // --- Пример редактирования ребенка ---
        Console.Write("Хотите изменить имя ребенка? (да/нет): ");
        if (Console.ReadLine()?.Trim().ToLower() == "да")
        {
            Console.Write("Введите ID ребенка, чье имя нужно изменить (например, 101): ");
            if (int.TryParse(Console.ReadLine(), out int childIdToChange) && children.Any(c => c.ChildId == childIdToChange))
            {
                Console.Write("Введите новое имя: ");
                string newName = Console.ReadLine();
                if (!string.IsNullOrWhiteSpace(newName))
                {
                    DataService.Director_UpdateChildName(childIdToChange, newName);
                }
                else
                {
                    Console.WriteLine("Имя не может быть пустым.");
                }
            }
            else
            {
                Console.WriteLine("Неверный ID или ребенок не найден.");
            }
        }
        
        // --- Пример редактирования сотрудника ---
        Console.Write("\nХотите изменить телефон сотрудника? (да/нет): ");
        if (Console.ReadLine()?.Trim().ToLower() == "да")
        {
            Console.Write("Введите логин сотрудника, чей телефон нужно обновить (например, worker): ");
            string empLoginToChange = Console.ReadLine();
            if (employees.Any(e => e.Login == empLoginToChange))
            {
                Console.Write("Введите новый номер телефона: ");
                string newPhone = Console.ReadLine();
                if (!string.IsNullOrWhiteSpace(newPhone))
                {
                    DataService.Director_UpdateEmployeeContact(empLoginToChange, newPhone);
                }
                else
                {
                    Console.WriteLine("Телефон не может быть пустым.");
                }
            }
            else
            {
                 Console.WriteLine("Сотрудник с таким логином не найден.");
            }
        }
        
        // --- Пример добавления нового ребенка ---
        Console.Write("\nХотите добавить нового ребенка? (да/нет): ");
        if (Console.ReadLine()?.Trim().ToLower() == "да")
        {
            Console.Write("Введите имя нового ребенка: ");
            string newChildFirstName = Console.ReadLine();
            Console.Write("Введите фамилию нового ребенка: ");
            string newChildLastName = Console.ReadLine();
            Console.Write("Введите логин родителя, к которому привязать ребенка (например, parent): ");
            string newChildParentLogin = Console.ReadLine();

            if (!string.IsNullOrWhiteSpace(newChildFirstName) && !string.IsNullOrWhiteSpace(newChildLastName) && !string.IsNullOrWhiteSpace(newChildParentLogin))
            {
                DataService.Director_AddChild(newChildFirstName, newChildLastName, newChildParentLogin);
            }
            else
            {
                Console.WriteLine("Имя, фамилия и логин родителя не могут быть пустыми.");
            }
        }
        
        // Проверим изменения, вызвав метод еще раз
        Console.WriteLine("\n--- Данные после попытки изменений ---");
        HandleDirectorView(directorLogin); // Выводим еще раз, чтобы увидеть изменения
    }
}
