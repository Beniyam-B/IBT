using AddisEats.Api.Auth;
using AddisEats.Api.Common;
using AddisEats.Api.Data;
using AddisEats.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

public partial class PhotosController
{
    /// <summary>The photo of a menu item. Public, and cacheable for seven days.</summary>
    /// <response code="200">The image. <c>Cache-Control: public, max-age=604800</c>.</response>
    /// <response code="404">MENU_ITEM_NOT_FOUND or PHOTO_NOT_FOUND.</response>
    [HttpGet("menu-items/{id:int}/photo")]
    [AllowAnonymous]
    [Produces("image/jpeg", "image/png", "image/webp")]
    [ProducesResponseType(typeof(FileStreamResult), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> GetMenuPhoto(int id, CancellationToken ct)
    {
        if (SeedData.MenuItems.All(m => m.Id != id)) return Fail(404, "MENU_ITEM_NOT_FOUND", "The menu item was not found.");
        var rec = _store.Get("menu", id);
        if (rec is null) return Fail(404, "PHOTO_NOT_FOUND", "This menu item has no photo.");
        var stream = await _storage.OpenAsync(rec.StoredName, ct);
        if (stream is null) return Fail(404, "PHOTO_NOT_FOUND", "This menu item has no photo.");

        Response.Headers.CacheControl = "public, max-age=604800";   // a menu photo belongs to nobody and rarely changes
        return File(stream, rec.ContentType);                       // the type we verified, not the one the client declared
    }

    /// <summary>Upload or replace the delivery confirmation photo of an order (couriers, delivered orders only).</summary>
    /// <remarks>Orders have no courier assignment yet, so any courier may upload; assignment arrives with the database in Module 5.</remarks>
    /// <response code="201">Stored. The Location header points at the read endpoint.</response>
    /// <response code="400">The file failed validation (same codes as the menu photo).</response>
    /// <response code="401">No valid token.</response>
    /// <response code="403">The caller is not a courier.</response>
    /// <response code="404">ORDER_NOT_FOUND.</response>
    /// <response code="409">ORDER_NOT_DELIVERED: a confirmation only exists for a delivered order.</response>
    /// <response code="413">The request body is over 5 MB plus form overhead.</response>
    /// <response code="415">The request is not multipart/form-data.</response>
    [HttpPost("orders/{id:int}/confirmation-photo")]
    [Authorize(Roles = Roles.Courier)]
    [RequestSizeLimit(RequestLimits.MaxUploadBodyBytes)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(PhotoDto), 201)]
    [ProducesResponseType(typeof(ProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 401)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    [ProducesResponseType(typeof(ProblemDetails), 413)]
    [ProducesResponseType(typeof(ProblemDetails), 415)]
    public async Task<IActionResult> UploadConfirmation(int id, IFormFile? file, CancellationToken ct)
    {
        var order = SeedData.Orders.FirstOrDefault(o => o.Id == id);
        if (order is null) return Fail(404, "ORDER_NOT_FOUND", "The order was not found.");
        if (order.Status != OrderStatus.Delivered) return Fail(409, "ORDER_NOT_DELIVERED", "A confirmation photo can only be added to a delivered order.");

        return await Store(file, "confirmation", id, $"/api/v1/orders/{id}/confirmation-photo", ct);
    }

    /// <summary>The delivery confirmation photo. Private: only someone who may read the order may see it.</summary>
    /// <response code="200">The image. <c>Cache-Control: private, no-store</c>.</response>
    /// <response code="401">No valid token.</response>
    /// <response code="403">The caller may not read this order.</response>
    /// <response code="404">ORDER_NOT_FOUND or PHOTO_NOT_FOUND.</response>
    [HttpGet("orders/{id:int}/confirmation-photo")]
    [Authorize]
    [Produces("image/jpeg", "image/png", "image/webp")]
    [ProducesResponseType(typeof(FileStreamResult), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 401)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> GetConfirmation(int id, CancellationToken ct)
    {
        var order = SeedData.Orders.FirstOrDefault(o => o.Id == id);
        if (order is null) return Fail(404, "ORDER_NOT_FOUND", "The order was not found.");

        // the same resource check as reading the order itself (Day 62)
        var can = await _auth.AuthorizeAsync(User, order, new OperationAuthorizationRequirement { Name = nameof(OrderOp.Read) });
        if (!can.Succeeded) return Forbid();

        var rec = _store.Get("confirmation", id);
        if (rec is null) return Fail(404, "PHOTO_NOT_FOUND", "This order has no confirmation photo.");
        var stream = await _storage.OpenAsync(rec.StoredName, ct);
        if (stream is null) return Fail(404, "PHOTO_NOT_FOUND", "This order has no confirmation photo.");

        Response.Headers.CacheControl = "private, no-store";   // a photo of a customer's door is never cached
        return File(stream, rec.ContentType);
    }
}