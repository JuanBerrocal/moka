
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Moka.DTOs;
using Moka.Services;

namespace Moka.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Administrator")]
    public class UserController : ControllerBase
    {
        private readonly UserService _userService;

        public UserController(UserService userService)
        {
            _userService = userService;
        }

        // GET: api/user
        [HttpGet]
        public async Task<ActionResult<PagedResult<UserDto>>> GetUsers(
            [FromQuery] string? email,
            [FromQuery] bool? isActive,
            [FromQuery] string? sort,
            [FromQuery] string? direction,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var result = await _userService.GetUsersAsync(
                    email,
                    isActive,
                    sort,
                    direction,
                    page,
                    pageSize,
                    cancellationToken);

                return Ok(result);
            }
            catch (ValidationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // GET: api/user/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<UserDto>> GetUserById(
            string id,
            CancellationToken cancellationToken)
        {
            try
            {
                var user = await _userService.GetUserByIdAsync(
                    id, cancellationToken);

                if (user == null)
                    return NotFound();

                return Ok(user);
            }
            catch (ValidationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // POST: api/user
        [HttpPost]
        public async Task<ActionResult<UserDto>> CreateUser(
            [FromBody] CreateUserDto userDto,
            CancellationToken cancellationToken)
        {
            try
            {
                var user = await _userService.CreateUserAsync(
                    userDto, cancellationToken);

                return CreatedAtAction(
                    nameof(GetUserById),
                    new { id = user.Id },
                    user);
            }
            catch (ValidationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }
        }

        // PUT: api/user/{id}
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateUser(
            string id,
            [FromBody] UpdateUserDto userDto,
            CancellationToken cancellationToken)
        {
            try
            {
                var updated = await _userService.UpdateUserAsync(
                    id, userDto, cancellationToken);

                if (!updated)
                    return NotFound();

                return NoContent();
            }
            catch (ValidationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // PUT: api/user/{id}/deactivate
        [HttpPut("{id}/deactivate")]
        public async Task<IActionResult> DeactivateUser(
            string id,
            CancellationToken cancellationToken)
        {
            var administratorId =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(administratorId))
                return Unauthorized();

            try
            {
                var deactivated =
                    await _userService.DeactivateUserAsync(
                        id,
                        administratorId,
                        cancellationToken);

                if (!deactivated)
                    return NotFound();

                return NoContent();
            }
            catch (ValidationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // PUT: api/user/{id}/activate
        [HttpPut("{id}/activate")]
        public async Task<IActionResult> ActivateUser(
            string id,
            CancellationToken cancellationToken)
        {
            try
            {
                var activated = await _userService.ActivateUserAsync(
                    id, cancellationToken);

                if (!activated)
                    return NotFound();

                return NoContent();
            }
            catch (ValidationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // PUT: api/user/{id}/role
        [HttpPut("{id}/role")]
        public async Task<IActionResult> UpdateUserRole(
            string id,
            [FromBody] UpdateUserRoleDto roleDto,
            CancellationToken cancellationToken)
        {
            var administratorId =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(administratorId))
                return Unauthorized();

            try
            {
                var updated =
                    await _userService.UpdateUserRoleAsync(
                        id,
                        roleDto.Role,
                        administratorId,
                        cancellationToken);

                if (!updated)
                    return NotFound();

                return NoContent();
            }
            catch (ValidationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(
                    StatusCodes.Status403Forbidden,
                    new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }
        }
    }
}
