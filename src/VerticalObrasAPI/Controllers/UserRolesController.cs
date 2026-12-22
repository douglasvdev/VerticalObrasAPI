using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VerticalObras.Application.UserRoles;

namespace VerticalObrasAPI.Controllers;

[ApiController]
[Authorize]
[Route("api/user-roles")]
public sealed class UserRolesController(IUserRoleService userRoleService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<UserRoleResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<UserRoleResponse>>> List(CancellationToken cancellationToken)
    {
        return Ok(await userRoleService.ListAsync(cancellationToken));
    }

    [HttpGet("{userRoleId:int}")]
    [ProducesResponseType(typeof(UserRoleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserRoleResponse>> Get(int userRoleId, CancellationToken cancellationToken)
    {
        var role = await userRoleService.GetByIdAsync(userRoleId, cancellationToken);
        return role is null ? NotFound() : Ok(role);
    }

    [HttpPost]
    [ProducesResponseType(typeof(UserRoleResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserRoleResponse>> Create(CreateUserRoleRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var role = await userRoleService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(Get), new { userRoleId = role.UserRoleId }, role);
        }
        catch (DuplicateUserRoleException exception)
        {
            return Conflict(new { message = exception.Message });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }

    [HttpPut("{userRoleId:int}")]
    [ProducesResponseType(typeof(UserRoleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserRoleResponse>> Update(
        int userRoleId,
        UpdateUserRoleRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var role = await userRoleService.UpdateAsync(userRoleId, request, cancellationToken);
            return role is null ? NotFound() : Ok(role);
        }
        catch (DuplicateUserRoleException exception)
        {
            return Conflict(new { message = exception.Message });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }

    [HttpDelete("{userRoleId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int userRoleId, CancellationToken cancellationToken)
    {
        return await userRoleService.DeactivateAsync(userRoleId, cancellationToken)
            ? NoContent()
            : NotFound();
    }
}
