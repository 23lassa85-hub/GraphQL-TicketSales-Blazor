namespace GraphQL.Services
{
    public class TrainListItemDto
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

    public class PassengerPersonalDataDto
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

    public class PassengerTicketDto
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

    public class PassengerWithTicketsDto
    {
        public PassengerPersonalDataDto PersonalData { get; set; } = new();
        public int TicketsCount { get; set; }
        public List<PassengerTicketDto> Tickets { get; set; } = new();
    }

    public class FreeSeatDto
    {
        public int TicketId { get; set; }
        public int TrainId { get; set; }
        public string TrainNumber { get; set; } = string.Empty;
        public int CarriageNumber { get; set; }
        public string CarriageType { get; set; } = string.Empty;
        public int SeatNumber { get; set; }
        public decimal Price { get; set; }
    }

    public class MovementItemDto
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

    public class MovementReportDto
    {
        public PassengerPersonalDataDto Passenger { get; set; } = new();
        public int TotalMovements { get; set; }
        public decimal TotalSpent { get; set; }
        public List<MovementItemDto> Movements { get; set; } = new();
    }

    public class SoldTicketDto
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

    public class SellerSalesSummaryDto
    {
        public int SellerId { get; set; }
        public string SellerFullName { get; set; } = string.Empty;
        public int TicketsSold { get; set; }
        public decimal TotalCost { get; set; }
    }

    public class SalesPeriodReportDto
    {
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public int SoldTicketsCount { get; set; }
        public decimal TotalCost { get; set; }
        public List<SoldTicketDto> Tickets { get; set; } = new();
        public List<SellerSalesSummaryDto> BySellers { get; set; } = new();
    }

    public class TicketCostItemDto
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

    public class TrainCostReportDto
    {
        public int TrainId { get; set; }
        public string TrainNumber { get; set; } = string.Empty;
        public string TrainName { get; set; } = string.Empty;
        public string TicketStatus { get; set; } = string.Empty;
        public int TicketsCount { get; set; }
        public decimal TotalCost { get; set; }
        public List<TicketCostItemDto> Tickets { get; set; } = new();
    }

    public class SeatPassengerReportDto
    {
        public int TrainId { get; set; }
        public string TrainNumber { get; set; } = string.Empty;
        public string TrainName { get; set; } = string.Empty;
        public int CarriageNumber { get; set; }
        public int SeatNumber { get; set; }
        public decimal Price { get; set; }
        public DateTime? SoldAt { get; set; }
        public string? SellerFullName { get; set; }
        public PassengerPersonalDataDto Passenger { get; set; } = new();
    }

    public class CarriagePassengerItemDto
    {
        public PassengerPersonalDataDto Passenger { get; set; } = new();
        public int TicketId { get; set; }
        public int SeatNumber { get; set; }
        public decimal Price { get; set; }
        public DateTime? SoldAt { get; set; }
        public string? SellerFullName { get; set; }
    }

    public class CarriagePassengersReportDto
    {
        public int TrainId { get; set; }
        public string TrainNumber { get; set; } = string.Empty;
        public string TrainName { get; set; } = string.Empty;
        public int CarriageNumber { get; set; }
        public string CarriageType { get; set; } = string.Empty;
        public int TotalSeats { get; set; }
        public int SoldSeats { get; set; }
        public List<CarriagePassengerItemDto> Passengers { get; set; } = new();
    }

    public class TicketOperationResultDto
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

    public class LookupItemDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }
}
