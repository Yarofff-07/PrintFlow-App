using PrintFlow.Models.Entities;

namespace PrintFlow.Pages.Shared;

/// <param name="ShowCustomer">False on a customer's page, where every order has the same customer.</param>
public record OrderTableModel(IReadOnlyList<Order> Orders, bool ShowCustomer = true);
