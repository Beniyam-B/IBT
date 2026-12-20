using AddisEats.Api.Auth;
using AddisEats.Api.Common;
using AddisEats.Api.Data;
using AddisEats.Api.Models;
using AddisEats.Api.Storage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

/// <summary>What the API tells a client about a stored photo. Never the stored name or a server path.</summary>
public record PhotoDto(string OriginalName, string ContentType, long SizeBytes, string Url);

[ApiController]
[Route("api/v1")]
[Tags("Photos")]
public partial class PhotosController : ControllerBase
{
    private readonly PhotoService _photos;
    private readonly PhotoStore _store;
    private readonly IFileStorage _storage;
    private readonly IAuthorizationService _auth;

    public PhotosController(PhotoService photos, PhotoStore store, IFileStorage storage, IAuthorizationService auth)
    {
        _photos = photos; _store = store; _storage = storage; _auth = auth;
    }

    /// <summary>Upload or replace the photo of a menu item (verified owning restaurant only).</summary>
    /// <remarks>Multipart form with one field named <c>file</c>: JPEG, PNG or WebP, at most 5 MB.
    /// Uploading again replaces the photo and deletes the previous file.</remarks>
    /// <response code="201">Stored. The Location header points at the read endpoint.</response>
    /// <response code="400">The file failed validation. Switch on <c>code</c>: FILE_MISSING, FILE_EMPTY, FILE_TOO_LARGE, FILE_TYPE_NOT_ALLOWED, FILE_CONTENT_TYPE_MISMATCH or FILE_SIGNATURE_MISMATCH.</response>
    /// <response code="401">No valid token.</response>
    /// <response code="403">The caller is not the verified restaurant that owns this menu item.</response>
    /// <response code="404">MENU_ITEM_NOT_FOUND.</response>
    /// <response code="413">The request body is over 5 MB plus form overhead.</response>
    /// <response code="415">The request is not multipart/form-data.</response>
    [HttpPost("menu-items/{id:int}/photo")]
    [Authorize(Roles = Roles.Restaurant)]
    [RequestSizeLimit(RequestLimits.MaxUploadBodyBytes)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(PhotoDto), 201)]
    [ProducesResponseType(typeof(ProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 401)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 413)]
    [ProducesResponseType(typeof(ProblemDetails), 415)]
    public async Task<IActionResult> UploadMenuPhoto(int id, IFormFile? file, CancellationToken ct)
    {
        var item = SeedData.MenuItems.FirstOrDefault(m => m.Id == id);
        if (item is null) return Fail(404, "MENU_ITEM_NOT_FOUND", "The menu item was not found.");

        var can = await _auth.AuthorizeAsync(User, item, new OperationAuthorizationRequirement { Name = "UploadPhoto" });
        if (!can.Succeeded) return Forbid();

        return await Store(file, "menu", id, $"/api/v1/menu-items/{id}/photo", ct);
    }

    private async Task<IActionResult> Store(IFormFile? file, string kind, int id, string url, CancellationToken ct)
    {
        var outcome = await _photos.StoreAsync(file, kind, id, ct);
        if (outcome.Photo is null) return Fail(outcome.Status, outcome.Code!, outcome.Title!);
        var p = outcome.Photo;
        return Created(url, new PhotoDto(p.OriginalName, p.ContentType, p.Length, url));
    }

    private ObjectResult Fail(int status, string code, string title)
    {
        var pd = new ProblemDetails
        {
            Type = "https://addiseats.et/errors/" + code.ToLowerInvariant().Replace('_', '-'),
            Title = title,
            Status = status,
            Instance = Request.Path
        };
        pd.Extensions["code"] = code;
        pd.Extensions["traceId"] = HttpContext.TraceIdentifier;
        return new ObjectResult(pd) { StatusCode = status };
    }
}