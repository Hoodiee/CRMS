using CRMS.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.Authentication;
using CRMS.Api.Auth;
using CRMS.Api.Models;
using CRMS.Api.Utils;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Authorization
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireRole("Admin"));

    options.AddPolicy("UserOnly", policy =>
        policy.RequireRole("User"));
});

// Database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Authentication
builder.Services.AddAuthentication("Basic")
    .AddScheme<AuthenticationSchemeOptions, BasicAuthHandler>("Basic", null);

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// ⭐ REQUIRED for Basic Auth to work
app.UseAuthentication();
app.UseAuthorization();


// =========================
// WEATHER ENDPOINT
// =========================

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", () =>
{
    var forecast = Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast")
.WithOpenApi();


// =========================
// USERS CRUD (Admin Only)
// =========================

// GET: /users  (Admin Only)
app.MapGet("/users", async (AppDbContext db) =>
{
    var users = await db.Users
        .Select(u => new
        {
            u.Id,
            u.Username,
            u.Role
        })
        .ToListAsync();

    return Results.Ok(users);
})
.RequireAuthorization("AdminOnly")
.WithName("GetUsers");


// GET: /users/{id}  (Admin Only)
app.MapGet("/users/{id:int}", async (int id, AppDbContext db) =>
{
    var user = await db.Users
        .Where(u => u.Id == id)
        .Select(u => new
        {
            u.Id,
            u.Username,
            u.Role
        })
        .FirstOrDefaultAsync();

    return user is null
        ? Results.NotFound("User not found")
        : Results.Ok(user);
})
.RequireAuthorization("AdminOnly")
.WithName("GetUserById");


// POST: /users  (Admin Only)
app.MapPost("/users", async (UserCreateDto dto, AppDbContext db) =>
{
    var hashed = PasswordHasher.Hash(dto.Password);

    var user = new User
    {
        Username = dto.Username,
        PasswordHash = hashed,
        Role = dto.Role
    };

    db.Users.Add(user);
    await db.SaveChangesAsync();

    return Results.Created($"/users/{user.Id}", new
    {
        user.Id,
        user.Username,
        user.Role
    });
})
.RequireAuthorization("AdminOnly")
.WithName("CreateUser");


// PUT: /users/{id}  (Admin Only)
app.MapPut("/users/{id:int}", async (int id, UserUpdateDto dto, AppDbContext db) =>
{
    var user = await db.Users.FindAsync(id);
    if (user is null)
        return Results.NotFound("User not found");

    user.Username = dto.Username;
    user.Role = dto.Role;

    if (!string.IsNullOrWhiteSpace(dto.Password))
    {
        user.PasswordHash = PasswordHasher.Hash(dto.Password);
    }

    await db.SaveChangesAsync();

    return Results.Ok(new
    {
        user.Id,
        user.Username,
        user.Role
    });
})
.RequireAuthorization("AdminOnly")
.WithName("UpdateUser");


// DELETE: /users/{id}  (Admin Only)
app.MapDelete("/users/{id:int}", async (int id, AppDbContext db) =>
{
    var user = await db.Users.FindAsync(id);
    if (user is null)
        return Results.NotFound("User not found");

    db.Users.Remove(user);
    await db.SaveChangesAsync();

    return Results.Ok("User deleted");
})
.RequireAuthorization("AdminOnly")
.WithName("DeleteUser");

// =========================
// CUSTOMERS CRUD (Admin + User)
// =========================

// GET: /customers  (Admin + User)
app.MapGet("/customers", async (AppDbContext db) =>
{
    var customers = await db.Customers
        .Select(c => new
        {
            c.Id,
            c.FirstName,
            c.LastName,
            c.Email,
            c.Phone,
            c.Address
        })
        .ToListAsync();

    return Results.Ok(customers);
})
.RequireAuthorization() // both Admin + User allowed
.WithName("GetCustomers");


// GET: /customers/{id}  (Admin + User)
app.MapGet("/customers/{id:int}", async (int id, AppDbContext db) =>
{
    var customer = await db.Customers
        .Where(c => c.Id == id)
        .Select(c => new
        {
            c.Id,
            c.FirstName,
            c.LastName,
            c.Email,
            c.Phone,
            c.Address
        })
        .FirstOrDefaultAsync();

    return customer is null
        ? Results.NotFound("Customer not found")
        : Results.Ok(customer);
})
.RequireAuthorization()
.WithName("GetCustomerById");


// POST: /customers  (Admin Only)
app.MapPost("/customers", async (CustomerCreateDto dto, AppDbContext db) =>
{
    var customer = new Customer
    {
        FirstName = dto.FirstName,
        LastName = dto.LastName,
        Email = dto.Email,
        Phone = dto.Phone,
        Address = dto.Address
    };

    db.Customers.Add(customer);
    await db.SaveChangesAsync();

    return Results.Created($"/customers/{customer.Id}", new
    {
        customer.Id,
        customer.FirstName,
        customer.LastName,
        customer.Email,
        customer.Phone,
        customer.Address
    });
})
.RequireAuthorization("AdminOnly")
.WithName("CreateCustomer");


// PUT: /customers/{id}  (Admin Only)
app.MapPut("/customers/{id:int}", async (int id, CustomerUpdateDto dto, AppDbContext db) =>
{
    var customer = await db.Customers.FindAsync(id);
    if (customer is null)
        return Results.NotFound("Customer not found");

    customer.FirstName = dto.FirstName;
    customer.LastName = dto.LastName;
    customer.Email = dto.Email;
    customer.Phone = dto.Phone;
    customer.Address = dto.Address;

    await db.SaveChangesAsync();

    return Results.Ok(new
    {
        customer.Id,
        customer.FirstName,
        customer.LastName,
        customer.Email,
        customer.Phone,
        customer.Address
    });
})
.RequireAuthorization("AdminOnly")
.WithName("UpdateCustomer");


// DELETE: /customers/{id}  (Admin Only)
app.MapDelete("/customers/{id:int}", async (int id, AppDbContext db) =>
{
    var customer = await db.Customers.FindAsync(id);
    if (customer is null)
        return Results.NotFound("Customer not found");

    db.Customers.Remove(customer);
    await db.SaveChangesAsync();

    return Results.Ok("Customer deleted");
})
.RequireAuthorization("AdminOnly")
.WithName("DeleteCustomer");

// =========================
// BOOKINGS CRUD (Admin + User)
// =========================

// GET: /bookings  (Admin + User)
app.MapGet("/bookings", async (AppDbContext db) =>
{
    var bookings = await db.Bookings
        .Include(b => b.Customer)
        .Include(b => b.Car)
        .Include(b => b.ApprovedBy)
        .Select(b => new BookingResponseDto
        {
            Id = b.Id,
            CustomerId = b.CustomerId,
            CustomerName = b.Customer.Username,
            CarId = b.CarId,
            CarName = b.Car.Model,
            PickupDate = b.PickupDate,
            ReturnDate = b.ReturnDate,
            TotalAmount = b.TotalAmount,
            Status = b.Status,
            ApprovedById = b.ApprovedById,
            ApprovedByName = b.ApprovedBy != null ? b.ApprovedBy.Username : null,
            CreatedAt = b.CreatedAt
        })
        .ToListAsync();

    return Results.Ok(bookings);
})
.RequireAuthorization()
.WithName("GetBookings");


// GET: /bookings/{id}  (Admin + User)
app.MapGet("/bookings/{id:int}", async (int id, AppDbContext db) =>
{
    var booking = await db.Bookings
        .Include(b => b.Customer)
        .Include(b => b.Car)
        .Include(b => b.ApprovedBy)
        .Where(b => b.Id == id)
        .Select(b => new BookingResponseDto
        {
            Id = b.Id,
            CustomerId = b.CustomerId,
            CustomerName = b.Customer.Username,
            CarId = b.CarId,
            CarName = b.Car.Model,
            PickupDate = b.PickupDate,
            ReturnDate = b.ReturnDate,
            TotalAmount = b.TotalAmount,
            Status = b.Status,
            ApprovedById = b.ApprovedById,
            ApprovedByName = b.ApprovedBy != null ? b.ApprovedBy.Username : null,
            CreatedAt = b.CreatedAt
        })
        .FirstOrDefaultAsync();

    return booking is null
        ? Results.NotFound("Booking not found")
        : Results.Ok(booking);
})
.RequireAuthorization()
.WithName("GetBookingById");


// POST: /bookings  (Admin + User)
app.MapPost("/bookings", async (BookingCreateDto dto, AppDbContext db) =>
{
    var booking = new Booking
    {
        CustomerId = dto.CustomerId,
        CarId = dto.CarId,
        PickupDate = dto.PickupDate,
        ReturnDate = dto.ReturnDate,
        TotalAmount = dto.TotalAmount,
        Status = "Pending",
        CreatedAt = DateTime.UtcNow
    };

    db.Bookings.Add(booking);
    await db.SaveChangesAsync();

    return Results.Created($"/bookings/{booking.Id}", booking);
})
.RequireAuthorization()
.WithName("CreateBooking");


// PUT: /bookings/{id}  (Admin Only)
app.MapPut("/bookings/{id:int}", async (int id, BookingUpdateDto dto, AppDbContext db) =>
{
    var booking = await db.Bookings.FindAsync(id);
    if (booking is null)
        return Results.NotFound("Booking not found");

    booking.CarId = dto.CarId;
    booking.PickupDate = dto.PickupDate;
    booking.ReturnDate = dto.ReturnDate;
    booking.TotalAmount = dto.TotalAmount;
    booking.Status = dto.Status;
    booking.ApprovedById = dto.ApprovedById;

    await db.SaveChangesAsync();

    return Results.Ok(booking);
})
.RequireAuthorization("AdminOnly")
.WithName("UpdateBooking");


// DELETE: /bookings/{id}  (Admin Only)
app.MapDelete("/bookings/{id:int}", async (int id, AppDbContext db) =>
{
    var booking = await db.Bookings.FindAsync(id);
    if (booking is null)
        return Results.NotFound("Booking not found");

    db.Bookings.Remove(booking);
    await db.SaveChangesAsync();

    return Results.Ok("Booking deleted");
})
.RequireAuthorization("AdminOnly")
.WithName("DeleteBooking");


// all endpoints here...
