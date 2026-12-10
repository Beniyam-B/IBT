namespace AddisEats.Api.Common;

// The error catalogue from the README, in code. The code is for machines, the title for people.
public static class ErrorCatalogue
{
    public static readonly ApiError ValidationFailed     = new("VALIDATION_FAILED", 400, "One or more validation errors occurred.");
    public static readonly ApiError InvalidPaging        = new("INVALID_PAGING", 400, "The page or limit is out of range.");
    public static readonly ApiError UnknownParameter     = new("UNKNOWN_PARAMETER", 400, "The request has a query parameter this endpoint does not accept.");
    public static readonly ApiError RestaurantNotFound   = new("RESTAURANT_NOT_FOUND", 404, "The restaurant was not found.");
    public static readonly ApiError MenuItemNotFound     = new("MENU_ITEM_NOT_FOUND", 404, "The menu item was not found.");
    public static readonly ApiError OrderNotFound        = new("ORDER_NOT_FOUND", 404, "The order was not found.");
    public static readonly ApiError RestaurantClosed     = new("RESTAURANT_CLOSED", 409, "This restaurant is closed.");
    public static readonly ApiError OrderStatusConflict  = new("ORDER_STATUS_CONFLICT", 409, "The order cannot make that move.");
    public static readonly ApiError OrderAlreadyDelivered = new("ORDER_ALREADY_DELIVERED", 409, "This order cannot be cancelled.");
    public static readonly ApiError AmountInvalid        = new("AMOUNT_INVALID", 422, "The order total is below the minimum order.");
    public static readonly ApiError ItemNotOnMenu        = new("ITEM_NOT_ON_MENU", 422, "That item is not on this restaurant's menu.");
    public static readonly ApiError Unauthenticated      = new("UNAUTHENTICATED", 401, "A valid API key is required.");
    public static readonly ApiError UnsupportedMediaType = new("UNSUPPORTED_MEDIA_TYPE", 415, "The body must be sent as application/json.");
    public static readonly ApiError InternalError        = new("INTERNAL_ERROR", 500, "Something went wrong on our side.");
    // Day 67: complaints and the AI provider
    public static readonly ApiError ComplaintNotFound    = new("COMPLAINT_NOT_FOUND", 404, "The complaint was not found.");
    public static readonly ApiError AiUnparseable        = new("AI_UNPARSEABLE", 502, "The AI provider returned a response we could not read.");
    public static readonly ApiError AiProviderRejected   = new("AI_PROVIDER_REJECTED", 502, "The AI provider rejected the request.");
    public static readonly ApiError AiUnavailable        = new("AI_UNAVAILABLE", 503, "The AI provider is not available right now.");
    public static readonly ApiError AiDisabled           = new("AI_DISABLED", 503, "AI features are switched off.");
}




