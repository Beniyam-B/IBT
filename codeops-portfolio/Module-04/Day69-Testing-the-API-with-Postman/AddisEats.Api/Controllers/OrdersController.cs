using Microsoft.AspNetCore.RateLimiting;
using AddisEats.Api.Auth;
using Microsoft.AspNetCore.Authorization;
using AddisEats.Api.Common;
using AddisEats.Api.DTOs;
using AddisEats.Api.Mappers;
using AddisEats.Api.Services.OrderServices;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

/// <summary>Placing, reading, progressing and cancelling delivery orders.</summary>
[ApiController]
[Route("api/v1/[controller]")]   // OrdersController -> api/v1/orders
[Tags("Orders")]
[Authorize]
[ProducesResponseType(typeof(ProblemDetails), 401)]
[ProducesResponseType(typeof(ProblemDetails), 403)]
public class OrdersController : ApiControllerBase
{
    private readonly IOrderService _orders;

    public OrdersController(IOrderService orders)
    {
        _orders = orders;
    }

    /// <summary>
    /// Reads one order.
    /// </summary>
    /// <param name="id">The order id, for example 3.</param>
    /// <response code="200">The order, with its current status.</response>
    /// <response code="400">The request carried a query parameter this endpoint does not accept (<c>UNKNOWN_PARAMETER</c>).</response>
    /// <response code="404">There is no order with that id (<c>ORDER_NOT_FOUND</c>).</response>
    /// <response code="500">Something went wrong on our side (<c>INTERNAL_ERROR</c>). Quote the <c>traceId</c> in the body if you contact support.</response>
    [OrderAccess(OrderOp.Read)]
    [HttpGet("{id:int}")]
    [ProducesResponseType<OrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    public ActionResult<OrderDto> GetOne(int id)
    {
        var result = _orders.GetById(id);

        if (!result.IsSuccess)
        {
            return Fail(result);
        }

        return result.Value!.ToDto();
    }

    /// <summary>
    /// Places a new order for delivery.
    /// </summary>
    /// <remarks>
    /// The server works out the total from the menu price, the quantity and the restaurant's delivery fee, so never send one.
    /// The total must reach the minimum order of 150 ETB. Every error body carries a machine-readable <c>code</c>:
    /// switch on <c>code</c>, never on the message.
    /// </remarks>
    /// <param name="request">The restaurant, the menu item, the quantity, the customer's phone number and an optional delivery time.</param>
    /// <response code="201">The order was placed. The <c>Location</c> header points at the new order.</response>
    /// <response code="400">The body failed validation (<c>VALIDATION_FAILED</c>) and the <c>errors</c> object lists every bad field at once. A field the API does not know, or an unknown query parameter, is also a 400.</response>
    /// <response code="404">Either <c>RESTAURANT_NOT_FOUND</c> or <c>MENU_ITEM_NOT_FOUND</c>: the restaurant or the menu item does not exist.</response>
    /// <response code="409">The order conflicts with the current state. <c>RESTAURANT_CLOSED</c>: the restaurant is not open now.</response>
    /// <response code="415">The body must be sent as <c>application/json</c>.</response>
    /// <response code="422">The request is well formed but breaks a business rule. <c>ITEM_NOT_ON_MENU</c>: the item belongs to another restaurant. <c>AMOUNT_INVALID</c>: the total is below the 150 ETB minimum order.</response>
    /// <response code="500">Something went wrong on our side (<c>INTERNAL_ERROR</c>). Quote the <c>traceId</c> in the body if you contact support.</response>
    [UseCallerPhone]
    [EnableRateLimiting("orders")]
    [ProducesResponseType(typeof(ProblemDetails), 429)]
    [ProducesResponseType(typeof(ProblemDetails), 413)]
    [Authorize(Roles = "Customer")]
    [HttpPost]
    [ProducesResponseType<OrderDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status415UnsupportedMediaType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    public ActionResult<OrderDto> Create([FromBody] CreateOrderDto request)
    {
        // Layers 1 to 3 already passed, or we would not be here.
        var result = _orders.Place(request);

        if (!result.IsSuccess)
        {
            return Fail(result);
        }

        // 201 Created, with a Location header that points at GET api/v1/orders/{id}
        return CreatedAtAction(nameof(GetOne), new { id = result.Value!.Id }, result.Value.ToDto());
    }

    /// <summary>
    /// Moves an order forward to its next status.
    /// </summary>
    /// <remarks>
    /// The order of statuses is Placed, Preparing, OnTheWay, Delivered. An order can only move to the next one.
    /// To cancel an order use DELETE: a cancellation is not accepted here.
    /// </remarks>
    /// <param name="id">The order id, for example 3.</param>
    /// <param name="request">The status to move to.</param>
    /// <response code="200">The order, now in its new status.</response>
    /// <response code="400">The status is not one of Placed, Preparing, OnTheWay, Delivered or Cancelled (<c>VALIDATION_FAILED</c>), or an unknown query parameter was sent.</response>
    /// <response code="404">There is no order with that id (<c>ORDER_NOT_FOUND</c>).</response>
    /// <response code="409"><c>ORDER_STATUS_CONFLICT</c>: the order cannot make that move from its current status.</response>
    /// <response code="415">The body must be sent as <c>application/json</c>.</response>
    /// <response code="500">Something went wrong on our side (<c>INTERNAL_ERROR</c>). Quote the <c>traceId</c> in the body if you contact support.</response>
    [Authorize(Roles = "Restaurant")]
    [OrderAccess(OrderOp.UpdateStatus)]
    [HttpPatch("{id:int}/status")]
    [ProducesResponseType<OrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status415UnsupportedMediaType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    public ActionResult<OrderDto> UpdateStatus(int id, [FromBody] UpdateOrderStatusDto request)
    {
        var result = _orders.ChangeStatus(id, request.Status);

        if (!result.IsSuccess)
        {
            return Fail(result);
        }

        return result.Value!.ToDto();
    }

    /// <summary>
    /// Cancels an order.
    /// </summary>
    /// <remarks>Cancelling an order that is already cancelled is not an error: the answer is 204 again.</remarks>
    /// <param name="id">The order id, for example 3.</param>
    /// <response code="204">The order is cancelled. There is no body.</response>
    /// <response code="400">The request carried a query parameter this endpoint does not accept (<c>UNKNOWN_PARAMETER</c>).</response>
    /// <response code="404">There is no order with that id (<c>ORDER_NOT_FOUND</c>).</response>
    /// <response code="409">The order can no longer be cancelled. <c>ORDER_ALREADY_DELIVERED</c>: it has been delivered. <c>ORDER_STATUS_CONFLICT</c>: it is already on its way.</response>
    /// <response code="500">Something went wrong on our side (<c>INTERNAL_ERROR</c>). Quote the <c>traceId</c> in the body if you contact support.</response>
    [OrderAccess(OrderOp.Cancel)]
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    public IActionResult Cancel(int id)
    {
        var result = _orders.Cancel(id);

        if (!result.IsSuccess)
        {
            return Fail(result);
        }

        return NoContent();   // 204: it worked and there is nothing to say
    }
}

