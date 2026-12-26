namespace TicketSales.Blazor.Services;

public class TrainInfo
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string RouteFrom { get; set; } = string.Empty;
    public string RouteTo { get; set; } = string.Empty;
    public DateTime DepartureTime { get; set; }
    public DateTime ArrivalTime { get; set; }
    public int TotalSeats { get; set; }
    public int SoldSeats { get; set; }
    public int FreeSeats { get; set; }
}

public class PassengerData
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string Passport { get; set; } = string.Empty;
    public string Gender { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
}

public class PassengerTicket
{
    public int TicketId { get; set; }
    public int TrainId { get; set; }
    public string TrainNumber { get; set; } = string.Empty;
    public string TrainName { get; set; } = string.Empty;
    public string RouteFrom { get; set; } = string.Empty;
    public string RouteTo { get; set; } = string.Empty;
    public DateTime DepartureTime { get; set; }
    public DateTime ArrivalTime { get; set; }
    public int CarriageNumber { get; set; }
    public int SeatNumber { get; set; }
    public decimal Price { get; set; }
    public DateTime? SoldAt { get; set; }
    public string? SellerFullName { get; set; }
}

public class PassengerWithTickets
{
    public PassengerData PersonalData { get; set; } = new();
    public int TicketsCount { get; set; }
    public List<PassengerTicket> Tickets { get; set; } = new();
}

public class FreeSeat
{
    public int TicketId { get; set; }
    public int TrainId { get; set; }
    public string TrainNumber { get; set; } = string.Empty;
    public int CarriageNumber { get; set; }
    public string CarriageType { get; set; } = string.Empty;
    public int SeatNumber { get; set; }
    public decimal Price { get; set; }
}

public class MovementItem
{
    public int TicketId { get; set; }
    public string TrainNumber { get; set; } = string.Empty;
    public string TrainName { get; set; } = string.Empty;
    public string RouteFrom { get; set; } = string.Empty;
    public string RouteTo { get; set; } = string.Empty;
    public DateTime DepartureTime { get; set; }
    public DateTime ArrivalTime { get; set; }
    public int CarriageNumber { get; set; }
    public int SeatNumber { get; set; }
    public decimal Price { get; set; }
    public DateTime? SoldAt { get; set; }
    public string? SellerFullName { get; set; }
}

public class MovementReport
{
    public PassengerData Passenger { get; set; } = new();
    public int TotalMovements { get; set; }
    public decimal TotalSpent { get; set; }
    public List<MovementItem> Movements { get; set; } = new();
}

public class SoldTicket
{
    public int TicketId { get; set; }
    public string TrainNumber { get; set; } = string.Empty;
    public string TrainName { get; set; } = string.Empty;
    public string RouteFrom { get; set; } = string.Empty;
    public string RouteTo { get; set; } = string.Empty;
    public DateTime DepartureTime { get; set; }
    public int CarriageNumber { get; set; }
    public int SeatNumber { get; set; }
    public decimal Price { get; set; }
    public DateTime? SoldAt { get; set; }
    public string PassengerFullName { get; set; } = string.Empty;
    public string SellerFullName { get; set; } = string.Empty;
}

public class SellerSalesSummary
{
    public int SellerId { get; set; }
    public string SellerFullName { get; set; } = string.Empty;
    public int TicketsSold { get; set; }
    public decimal TotalCost { get; set; }
}

public class SalesPeriodReport
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public int SoldTicketsCount { get; set; }
    public decimal TotalCost { get; set; }
    public List<SoldTicket> Tickets { get; set; } = new();
    public List<SellerSalesSummary> BySellers { get; set; } = new();
}

public class TicketCostItem
{
    public int TicketId { get; set; }
    public int CarriageNumber { get; set; }
    public string CarriageType { get; set; } = string.Empty;
    public int SeatNumber { get; set; }
    public decimal Price { get; set; }
    public string? PassengerFullName { get; set; }
    public string? SellerFullName { get; set; }
    public DateTime? SoldAt { get; set; }
}

public class TrainCostReport
{
    public int TrainId { get; set; }
    public string TrainNumber { get; set; } = string.Empty;
    public string TrainName { get; set; } = string.Empty;
    public string TicketStatus { get; set; } = string.Empty;
    public int TicketsCount { get; set; }
    public decimal TotalCost { get; set; }
    public List<TicketCostItem> Tickets { get; set; } = new();
}

public class SeatPassengerReport
{
    public int TrainId { get; set; }
    public string TrainNumber { get; set; } = string.Empty;
    public string TrainName { get; set; } = string.Empty;
    public int CarriageNumber { get; set; }
    public int SeatNumber { get; set; }
    public decimal Price { get; set; }
    public DateTime? SoldAt { get; set; }
    public string? SellerFullName { get; set; }
    public PassengerData Passenger { get; set; } = new();
}

public class CarriagePassengerItem
{
    public PassengerData Passenger { get; set; } = new();
    public int TicketId { get; set; }
    public int SeatNumber { get; set; }
    public decimal Price { get; set; }
    public DateTime? SoldAt { get; set; }
    public string? SellerFullName { get; set; }
}

public class CarriagePassengersReport
{
    public int TrainId { get; set; }
    public string TrainNumber { get; set; } = string.Empty;
    public string TrainName { get; set; } = string.Empty;
    public int CarriageNumber { get; set; }
    public string CarriageType { get; set; } = string.Empty;
    public int TotalSeats { get; set; }
    public int SoldSeats { get; set; }
    public List<CarriagePassengerItem> Passengers { get; set; } = new();
}

public class TicketOperationResult
{
    public int TicketId { get; set; }
    public string TrainNumber { get; set; } = string.Empty;
    public int CarriageNumber { get; set; }
    public int SeatNumber { get; set; }
    public decimal Price { get; set; }
    public DateTime? SoldAt { get; set; }
    public string? PassengerFullName { get; set; }
    public string? SellerFullName { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class SellerInfo
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string PersonnelNumber { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

public record TicketEventItem(string Kind, string KindLabel, DateTime ReceivedAt, TicketOperationResult Data, string RawJson)
{
    public bool IsSale => Kind == "sold";
}
