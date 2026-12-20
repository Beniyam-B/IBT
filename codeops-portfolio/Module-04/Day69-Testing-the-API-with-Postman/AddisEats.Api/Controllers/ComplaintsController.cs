using System.ComponentModel.DataAnnotations;
using AddisEats.Api.Common;
using AddisEats.Api.Ai;
using AddisEats.Api.Auth;
using AddisEats.Api.Events;
using AddisEats.Api.Models;
using AddisEats.Api.Services.OrderServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

public class CreateComplaintDto
{
    /// <summary>What went wrong, in the customer's own words.</summary>
    /// <example>The food arrived more than an hour late and was cold.</example>
    [Required, StringLength(2000, MinimumLength = 5)]
    public string Text { get; set; } = "";
}

/// <summary>What the customer sees: that it was received. The routing is internal and never shown.</summary>
public record ComplaintDto(int Id, int OrderId, string Status, DateTime CreatedUtc);

/// <summary>Complaints about an order, from the customer who placed it.</summary>
[ApiController]
[Route("api/v1/orders/{id:int}/complaints")]
[Tags("Complaints")]
[Authorize(Roles = Roles.Customer)]
[ProducesResponseType(typeof(ProblemDetails), 401)]
[ProducesResponseType(typeof(ProblemDetails), 403)]
public class ComplaintsController(ComplaintStore store, IEventBus events, IOrderService orders, IAuthorizationService auth, UserStore users) : ApiControllerBase
{
    /// <summary>Raises a complaint about one of the caller's orders.</summary>
    /// <remarks>The complaint is stored first and 201 is returned straight away. It is classified afterwards, in the background, and the customer never waits for that.</remarks>
    /// <response code="201">Received. The <c>Location</c> header points at the complaint.</response>
    /// <response code="400">The text is missing, shorter than 5 or longer than 2000 characters, or the body has a field this endpoint does not accept (<c>VALIDATION_FAILED</c>).</response>
    /// <response code="404">There is no such order (<c>ORDER_NOT_FOUND</c>).</response>
    /// <response code="415">The body must be sent as <c>application/json</c>.</response>
    [HttpPost]
    [ProducesResponseType<ComplaintDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status415UnsupportedMediaType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ComplaintDto>> Create(int id, [FromBody] CreateComplaintDto request)
    {
        var order = orders.GetById(id);
        if (!order.IsSuccess) return Fail(order);

        // the same resource check as reading the order (Day 62): only the customer who placed it
        var can = await auth.AuthorizeAsync(User, order.Value!, new OperationAuthorizationRequirement { Name = nameof(OrderOp.Read) });
        if (!can.Succeeded) return Forbid();

        var me = Caller.Find(User, users);
        var complaint = store.Add(id, me?.Id, request.Text.Trim());   // safe in storage before the model is contacted
        events.Raise(new ComplaintRaised(complaint.Id));              // nothing here waits for a model
        return CreatedAtAction(nameof(GetOne), new { id, complaintId = complaint.Id }, ToDto(complaint));
    }

    /// <summary>Reads one complaint's status.</summary>
    /// <response code="200">The complaint, always with the status <c>Received</c>.</response>
    /// <response code="404">There is no such order or complaint.</response>
    [HttpGet("{complaintId:int}")]
    [ProducesResponseType<ComplaintDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ComplaintDto>> GetOne(int id, int complaintId)
    {
        var order = orders.GetById(id);
        if (!order.IsSuccess) return Fail(order);
        var can = await auth.AuthorizeAsync(User, order.Value!, new OperationAuthorizationRequirement { Name = nameof(OrderOp.Read) });
        if (!can.Succeeded) return Forbid();

        var complaint = store.Find(complaintId);
        if (complaint is null || complaint.OrderId != id) return Fail(ErrorCatalogue.ComplaintNotFound, $"Complaint {complaintId} does not exist.");
        return ToDto(complaint);
    }

    private static ComplaintDto ToDto(Complaint c) => new(c.Id, c.OrderId, "Received", c.CreatedUtc);
}