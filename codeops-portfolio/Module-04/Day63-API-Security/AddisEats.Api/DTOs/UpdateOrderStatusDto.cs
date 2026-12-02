using System.ComponentModel.DataAnnotations;
using AddisEats.Api.Models;

namespace AddisEats.Api.DTOs;

/// <summary>The body of a request to move an order forward.</summary>
public class UpdateOrderStatusDto
{
    /// <summary>The status to move to. An order moves one step at a time: Placed, Preparing, OnTheWay, Delivered. To cancel an order use DELETE.</summary>
    /// <example>Preparing</example>
    [EnumDataType(typeof(OrderStatus), ErrorMessage = "Status must be one of Placed, Preparing, OnTheWay, Delivered or Cancelled.")]
    public OrderStatus Status { get; set; }
}
