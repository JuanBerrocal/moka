
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Moka.Data;
using Moka.DTOs;
using Moka.Models;
using System.ComponentModel.DataAnnotations;

namespace Moka.Services
{
    public class UserService
    {
        private readonly MokaDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ILogger<UserService> _logger;

        public UserService(
            MokaDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            ILogger<UserService> logger)
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
            _logger = logger;
        }


        public async Task<PagedResult<UserDto>> GetUsersAsync(
            string? email,
            bool? isActive,
            string? sort,
            string? direction,
            int page = 1,
            int pageSize = 20,
            CancellationToken cancellationToken = default)
        {
            if (page < 1)
                throw new ValidationException(
                    "Page number must be 1 or greater.");

            if (pageSize < 1 || pageSize > 100)
                throw new ValidationException(
                    "Page size must be between 1 and 100.");

            _logger.LogInformation("Getting users.");

            IQueryable<ApplicationUser> query =
                _userManager.Users.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(email))
            {
                email = email.Trim().ToUpperInvariant();

                query = query.Where(u =>
                    u.Email != null &&
                    u.Email.ToUpper().Contains(email));
            }

            if (isActive.HasValue)
            {
                query = query.Where(u =>
                    u.IsActive == isActive.Value);
            }

            sort = sort?.Trim().ToLowerInvariant() ?? "email";
            direction = direction?.Trim().ToLowerInvariant() ?? "asc";

            query = (sort, direction) switch
            {
                ("id", "desc") =>
                    query.OrderByDescending(u => u.Id),

                ("id", _) =>
                    query.OrderBy(u => u.Id),

                ("phonenumber", "desc") =>
                    query.OrderByDescending(u => u.PhoneNumber),

                ("phonenumber", _) =>
                    query.OrderBy(u => u.PhoneNumber),

                ("isactive", "desc") =>
                    query.OrderByDescending(u => u.IsActive),

                ("isactive", _) =>
                    query.OrderBy(u => u.IsActive),

                (_, "desc") =>
                    query.OrderByDescending(u => u.Email),

                _ =>
                    query.OrderBy(u => u.Email)
            };

            int totalItems = await query.CountAsync(cancellationToken);

            long skip = ((long)page - 1) * pageSize;

            List<ApplicationUser> users;

            if (skip > int.MaxValue)
            {
                users = new List<ApplicationUser>();
            }
            else
            {
                users = await query
                    .Skip((int)skip)
                    .Take(pageSize)
                    .ToListAsync(cancellationToken);
            }

            var userDtos = new List<UserDto>();

            foreach (var user in users)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var roles = await _userManager.GetRolesAsync(user);

                userDtos.Add(new UserDto
                {
                    Id = user.Id,
                    Email = user.Email ?? string.Empty,
                    PhoneNumber = user.PhoneNumber ?? string.Empty,
                    IsActive = user.IsActive,
                    Roles = roles.ToList()
                });
            }

            return new PagedResult<UserDto>
            {
                TotalItems = totalItems,
                Page = page,
                PageSize = pageSize,
                Items = userDtos
            };
        }


        public async Task<UserDto?> GetUserByIdAsync(
            string id,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ValidationException("Invalid user ID.");

            cancellationToken.ThrowIfCancellationRequested();

            _logger.LogInformation("Getting user {UserId}.", id);

            var user = await _userManager.FindByIdAsync(id);

            if (user == null)
                return null;

            cancellationToken.ThrowIfCancellationRequested();

            var roles = await _userManager.GetRolesAsync(user);

            return new UserDto
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                PhoneNumber = user.PhoneNumber ?? string.Empty,
                IsActive = user.IsActive,
                Roles = roles.ToList()
            };
        }

        public async Task<UserDto> CreateUserAsync(
            CreateUserDto userDto,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            _logger.LogInformation("Creating a new user.");

            if (userDto == null)
                throw new ValidationException("User information is required.");

            var email = userDto.Email?.Trim().ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(email))
                throw new ValidationException("Email is required.");

            var existingUser = await _userManager.FindByEmailAsync(email);

            if (existingUser != null)
                throw new ValidationException(
                    "A user with this email address already exists.");

            const string defaultRole = "Worker";

            if (!await _roleManager.RoleExistsAsync(defaultRole))
                throw new InvalidOperationException(
                    $"The required role '{defaultRole}' does not exist.");

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                PhoneNumber = string.IsNullOrWhiteSpace(userDto.PhoneNumber)
                    ? null
                    : userDto.PhoneNumber.Trim(),
                IsActive = true
            };

            var createResult = await _userManager.CreateAsync(
                user,
                userDto.Password);

            if (!createResult.Succeeded)
            {
                var errors = string.Join(
                    "; ",
                    createResult.Errors.Select(e => e.Description));

                throw new ValidationException(errors);
            }

            cancellationToken.ThrowIfCancellationRequested();

            var roleResult = await _userManager.AddToRoleAsync(
                user,
                defaultRole);

            if (!roleResult.Succeeded)
            {
                var errors = string.Join(
                    "; ",
                    roleResult.Errors.Select(e => e.Description));

                var deleteResult = await _userManager.DeleteAsync(user);

                if (!deleteResult.Succeeded)
                {
                    _logger.LogError(
                        "Failed to assign the Worker role and roll back user {UserId}.",
                        user.Id);

                    throw new InvalidOperationException(
                        "The user was created but role assignment and rollback both failed.");
                }

                throw new InvalidOperationException(
                    $"Could not assign the default role. {errors}");
            }

            _logger.LogInformation(
                "User {UserId} created with the Worker role.",
                user.Id);

            return new UserDto
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                PhoneNumber = user.PhoneNumber ?? string.Empty,
                IsActive = user.IsActive,
                Roles = new List<string> { defaultRole }
            };
        }

        public async Task<bool> UpdateUserAsync(
            string id,
            UpdateUserDto updatedUserDto,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ValidationException("Invalid user ID.");

            if (updatedUserDto == null)
                throw new ValidationException("User information is required.");

            cancellationToken.ThrowIfCancellationRequested();

            _logger.LogInformation("Updating user {UserId}.", id);

            var user = await _userManager.FindByIdAsync(id);

            if (user == null)
            {
                _logger.LogWarning(
                    "User {UserId} to be updated was not found.", id);

                return false;
            }

            var email = updatedUserDto.Email?.Trim().ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(email))
                throw new ValidationException("Email is required.");

            // Check whether another user already uses this email.
            var existingUser = await _userManager.FindByEmailAsync(email);

            if (existingUser != null && existingUser.Id != id)
                throw new ValidationException(
                    "Another user already uses this email address.");

            user.Email = email;
            user.UserName = email;

            user.PhoneNumber =
                string.IsNullOrWhiteSpace(updatedUserDto.PhoneNumber)
                    ? null
                    : updatedUserDto.PhoneNumber.Trim();

            cancellationToken.ThrowIfCancellationRequested();

            var result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                var errors = string.Join(
                    "; ",
                    result.Errors.Select(e => e.Description));

                throw new ValidationException(errors);
            }

            _logger.LogInformation("User {UserId} updated.", id);

            return true;
        }

        public async Task<bool> DeactivateUserAsync(
            string id,
            string performedByUserId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ValidationException("Invalid user ID.");

            if (string.IsNullOrWhiteSpace(performedByUserId))
                throw new ValidationException(
                    "The administrator performing this operation could not be identified.");

            if (id == performedByUserId)
                throw new ValidationException(
                    "You cannot deactivate your own account.");

            cancellationToken.ThrowIfCancellationRequested();

            _logger.LogInformation(
                "Deactivating user {UserId}.", id);

            var user = await _userManager.FindByIdAsync(id);

            if (user == null)
            {
                _logger.LogWarning(
                    "User {UserId} to be deactivated was not found.", id);

                return false;
            }

            if (!user.IsActive)
                return true;

            var roles = await _userManager.GetRolesAsync(user);

            if (roles.Contains("Administrator"))
            {
                var administrators =
                    await _userManager.GetUsersInRoleAsync("Administrator");

                var activeAdministrators = administrators.Count(
                    administrator => administrator.IsActive);

                if (activeAdministrators <= 1)
                    throw new ValidationException(
                        "The last active administrator cannot be deactivated.");
            }

            cancellationToken.ThrowIfCancellationRequested();

            user.IsActive = false;

            var result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                var errors = string.Join(
                    "; ",
                    result.Errors.Select(e => e.Description));

                throw new ValidationException(errors);
            }

            _logger.LogInformation(
                "User {UserId} deactivated by administrator {AdministratorId}.",
                id,
                performedByUserId);

            return true;
        }

        public async Task<bool> ActivateUserAsync(
            string id,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ValidationException("Invalid user ID.");

            cancellationToken.ThrowIfCancellationRequested();

            _logger.LogInformation(
                "Activating user {UserId}.", id);

            var user = await _userManager.FindByIdAsync(id);

            if (user == null)
            {
                _logger.LogWarning(
                    "User {UserId} to be activated was not found.", id);

                return false;
            }

            if (user.IsActive)
                return true;

            user.IsActive = true;

            var result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                var errors = string.Join(
                    "; ",
                    result.Errors.Select(e => e.Description));

                throw new ValidationException(errors);
            }

            _logger.LogInformation(
                "User {UserId} activated.", id);

            return true;
        }

        public async Task<bool> UpdateUserRoleAsync(
            string id,
            string newRole,
            string performedByUserId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ValidationException("Invalid user ID.");

            if (string.IsNullOrWhiteSpace(performedByUserId))
                throw new ValidationException(
                    "The administrator performing this operation could not be identified.");

            if (string.IsNullOrWhiteSpace(newRole))
                throw new ValidationException("Role is required.");

            newRole = newRole.Trim();

            if (newRole != "Administrator" && newRole != "Worker")
                throw new ValidationException(
                    "Role must be Administrator or Worker.");

            cancellationToken.ThrowIfCancellationRequested();

            var administrator =
                await _userManager.FindByIdAsync(performedByUserId);

            if (administrator == null ||
                !administrator.IsActive ||
                !await _userManager.IsInRoleAsync(
                    administrator, "Administrator"))
            {
                throw new UnauthorizedAccessException(
                    "Only an active administrator can change user roles.");
            }

            var user = await _userManager.FindByIdAsync(id);

            if (user == null)
                return false;

            if (id == performedByUserId && newRole == "Worker")
                throw new ValidationException(
                    "You cannot remove your own Administrator role.");

            if (!await _roleManager.RoleExistsAsync(newRole))
                throw new InvalidOperationException(
                    $"The role '{newRole}' does not exist.");

            var currentRoles = await _userManager.GetRolesAsync(user);

            if (currentRoles.Count == 1 &&
                currentRoles.Contains(newRole))
            {
                return true;
            }

            if (currentRoles.Contains("Administrator") &&
                newRole == "Worker" &&
                user.IsActive)
            {
                var administrators =
                    await _userManager.GetUsersInRoleAsync("Administrator");

                var activeAdministrators = administrators.Count(
                    administrator => administrator.IsActive);

                if (activeAdministrators <= 1)
                    throw new ValidationException(
                        "The last active administrator cannot be demoted.");
            }

            cancellationToken.ThrowIfCancellationRequested();

            // Begin a database transaction.
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            try
            {
                if (currentRoles.Count > 0)
                {
                    var removeResult =
                        await _userManager.RemoveFromRolesAsync(
                            user,
                            currentRoles);

                    if (!removeResult.Succeeded)
                    {
                        var errors = string.Join(
                            "; ",
                            removeResult.Errors.Select(e => e.Description));

                        throw new InvalidOperationException(
                            $"Could not remove existing roles. {errors}");
                    }
                }

                cancellationToken.ThrowIfCancellationRequested();

                var addResult = await _userManager.AddToRoleAsync(
                    user,
                    newRole);

                if (!addResult.Succeeded)
                {
                    var errors = string.Join(
                        "; ",
                        addResult.Errors.Select(e => e.Description));

                    throw new InvalidOperationException(
                        $"Could not assign the new role. {errors}");
                }

                // Both operations succeeded. Commit the transaction.
                await transaction.CommitAsync(cancellationToken);

                _logger.LogInformation(
                    "User {UserId} role changed to {Role} by administrator {AdministratorId}.",
                    id,
                    newRole,
                    performedByUserId);

                return true;
            }
            catch
            {
                // Any failure restores the original database state.
                await transaction.RollbackAsync(CancellationToken.None);

                throw;
            }
        }



    }
}
