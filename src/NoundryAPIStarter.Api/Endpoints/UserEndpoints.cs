using NoundryAPIStarter.Core.DTOs;
using NoundryAPIStarter.Core.Interfaces;
using NoundryAPIStarter.Core.Models;

namespace NoundryAPIStarter.Api.Endpoints;

public static class UserEndpoints
{
    public static RouteGroupBuilder MapUserEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("/", GetAll)
            .WithName("GetUsers")
            .WithSummary("Get paginated list of users")
            .Produces<PagedApiResponse<UserSummaryDto>>()
            .Produces(StatusCodes.Status429TooManyRequests);

        group.MapGet("/{id:guid}", GetById)
            .WithName("GetUserById")
            .WithSummary("Get a user by ID")
            .Produces<ApiResponse<UserSummaryDto>>()
            .Produces(StatusCodes.Status404NotFound);

        group.MapPost("/", Create)
            .WithName("CreateUser")
            .WithSummary("Create a new user")
            .Produces<ApiResponse<UserSummaryDto>>(StatusCodes.Status201Created)
            .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
            .Produces<ApiResponse<object>>(StatusCodes.Status409Conflict);

        group.MapPut("/{id:guid}", Update)
            .WithName("UpdateUser")
            .WithSummary("Update an existing user")
            .Produces<ApiResponse<UserSummaryDto>>()
            .Produces(StatusCodes.Status404NotFound);

        group.MapDelete("/{id:guid}", Delete)
            .WithName("DeleteUser")
            .WithSummary("Soft-delete a user")
            .Produces<ApiResponse<object>>()
            .Produces(StatusCodes.Status404NotFound);

        return group;
    }

    private static async Task<IResult> GetAll(
        IUserService userService,
        int page = 1,
        int pageSize = 20)
    {
        var users = await userService.GetAllAsync(page, pageSize);
        var totalCount = await userService.GetTotalCountAsync();
        var dtos = users.Select(MapToDto);

        return Results.Ok(dtos.ToPagedSuccess(page, pageSize, totalCount));
    }

    private static async Task<IResult> GetById(Guid id, IUserService userService)
    {
        var user = await userService.GetByIdAsync(id);
        if (user == null)
            return Results.NotFound(ApiResponseExtensions.ToError<object>("User not found."));

        return Results.Ok(MapToDto(user).ToSuccess());
    }

    private static async Task<IResult> Create(UserCreateDto dto, IUserService userService)
    {
        var existing = await userService.GetByEmailAsync(dto.Email);
        if (existing != null)
            return Results.Conflict(ApiResponseExtensions.ToError<object>("A user with this email already exists."));

        var user = new User
        {
            Email = dto.Email,
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            Role = dto.Role
        };

        var created = await userService.CreateAsync(user, dto.Password);
        return Results.Created($"/api/v1/users/{created.Id}", MapToDto(created).ToSuccess("User created."));
    }

    private static async Task<IResult> Update(Guid id, UserUpdateDto dto, IUserService userService)
    {
        var user = await userService.GetByIdAsync(id);
        if (user == null)
            return Results.NotFound(ApiResponseExtensions.ToError<object>("User not found."));

        if (dto.FirstName != null) user.FirstName = dto.FirstName;
        if (dto.LastName != null) user.LastName = dto.LastName;
        if (dto.Role != null) user.Role = dto.Role;

        var updated = await userService.UpdateAsync(user);
        return Results.Ok(MapToDto(updated).ToSuccess("User updated."));
    }

    private static async Task<IResult> Delete(Guid id, IUserService userService)
    {
        var deleted = await userService.DeleteAsync(id);
        if (!deleted)
            return Results.NotFound(ApiResponseExtensions.ToError<object>("User not found."));

        return Results.Ok(new ApiResponse<object>(true, Message: "User deleted."));
    }

    private static UserSummaryDto MapToDto(User user) => new(
        user.Id,
        user.Email,
        user.FirstName,
        user.LastName,
        user.FullName,
        user.Role,
        user.IsActive,
        user.CreatedAt);
}
