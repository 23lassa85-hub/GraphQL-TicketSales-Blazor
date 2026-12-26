namespace TicketSales.Blazor.Services;

/// <summary>
/// Типизированные обращения к 10 сервисам и мутациям GraphQL.
/// </summary>
public class TicketSalesService
{
    private readonly GraphQlClient _gql;

    public TicketSalesService(GraphQlClient gql) => _gql = gql;

    public GraphQlClient Client => _gql;

    // Кэш справочников для выпадающих списков
    private List<TrainInfo>? _trainsCache;
    private List<PassengerData>? _passengersCache;
    private List<SellerInfo>? _sellersCache;
    public void InvalidateCaches()
    {
        _trainsCache = null;
        _passengersCache = null;
        _sellersCache = null;
    }

    // 1. Все поезда
    public async Task<List<TrainInfo>> GetAllTrainsAsync(bool force = false)
    {
        if (!force && _trainsCache is not null) return _trainsCache;
        var res = await _gql.SendAsync<TrainsResponse>("AllTrains", """
            query AllTrains {
              allTrains {
                id number name routeFrom routeTo departureTime arrivalTime
                totalSeats soldSeats freeSeats
              }
            }
            """);
        _trainsCache = res.AllTrains;
        return res.AllTrains;
    }

    // 2. Все пассажиры заданного поезда
    public Task<TrainPassengersResponse> GetTrainPassengersAsync(int trainId) =>
        _gql.SendAsync<TrainPassengersResponse>("TrainPassengers", """
            query TrainPassengers($trainId: Int!) {
              trainPassengers(trainId: $trainId) {
                ticketsCount
                personalData { id fullName dateOfBirth passport gender phone email address }
                tickets { ticketId trainId trainNumber trainName routeFrom routeTo departureTime arrivalTime carriageNumber seatNumber price soldAt sellerFullName }
              }
            }
            """, new { trainId });

    // 3. Свободные места поезда
    public async Task<List<FreeSeat>> GetFreeSeatsAsync(int trainId)
    {
        var res = await _gql.SendAsync<FreeSeatsResponse>("FreeSeats", """
            query FreeSeats($trainId: Int!) {
              freeSeats(trainId: $trainId) {
                ticketId trainId trainNumber carriageNumber carriageType seatNumber price
              }
            }
            """, new { trainId });
        return res.FreeSeats;
    }

    // 4. Справка по пассажиру обо всех его передвижениях
    public Task<MovementReportResponse> GetPassengerMovementReportAsync(int passengerId) =>
        _gql.SendAsync<MovementReportResponse>("PassengerMovementReport", """
            query PassengerMovementReport($passengerId: Int!) {
              passengerMovementReport(passengerId: $passengerId) {
                passenger { id fullName dateOfBirth passport gender phone email address }
                totalMovements totalSpent
                movements {
                  ticketId trainNumber trainName routeFrom routeTo
                  departureTime arrivalTime carriageNumber seatNumber price soldAt sellerFullName
                }
              }
            }
            """, new { passengerId });

    // 5. Стоимость проданных билетов за период
    public static DateTime ToUtc(DateTime value) =>
        value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Local).ToUniversalTime();

    public Task<PeriodSalesResponse> GetSoldTicketsCostByPeriodAsync(DateTime from, DateTime to) =>
        _gql.SendAsync<PeriodSalesResponse>("SoldTicketsCostByPeriod", """
            query SoldTicketsCostByPeriod($from: DateTime!, $to: DateTime!) {
              soldTicketsCostByPeriod(from: $from, to: $to) {
                from to soldTicketsCount totalCost
                bySellers { sellerId sellerFullName ticketsSold totalCost }
                tickets {
                  ticketId trainNumber trainName routeFrom routeTo departureTime
                  carriageNumber seatNumber price soldAt passengerFullName sellerFullName
                }
              }
            }
            """, new { from = ToUtc(from), to = ToUtc(to) });

    // 6. Стоимость проданных билетов на поезд
    public Task<TrainCostResponse> GetSoldTicketsCostByTrainAsync(int trainId) =>
        _gql.SendAsync<TrainCostResponse>("SoldTicketsCostByTrain", """
            query SoldTicketsCostByTrain($trainId: Int!) {
              soldTicketsCostByTrain(trainId: $trainId) {
                trainId trainNumber trainName ticketStatus ticketsCount totalCost
                tickets { ticketId carriageNumber carriageType seatNumber price passengerFullName sellerFullName soldAt }
              }
            }
            """, new { trainId });

    // 7. Стоимость непроданных билетов на поезд
    public Task<TrainCostResponse> GetUnsoldTicketsCostByTrainAsync(int trainId) =>
        _gql.SendAsync<TrainCostResponse>("UnsoldTicketsCostByTrain", """
            query UnsoldTicketsCostByTrain($trainId: Int!) {
              unsoldTicketsCostByTrain(trainId: $trainId) {
                trainId trainNumber trainName ticketStatus ticketsCount totalCost
                tickets { ticketId carriageNumber carriageType seatNumber price passengerFullName sellerFullName soldAt }
              }
            }
            """, new { trainId });

    // 8. Справка о пассажире по месту
    public Task<SeatPassengerResponse> GetPassengerBySeatAsync(int trainId, int carriageNumber, int seatNumber) =>
        _gql.SendAsync<SeatPassengerResponse>("PassengerBySeat", """
            query PassengerBySeat($trainId: Int!, $carriageNumber: Int!, $seatNumber: Int!) {
              passengerBySeat(trainId: $trainId, carriageNumber: $carriageNumber, seatNumber: $seatNumber) {
                trainNumber trainName carriageNumber seatNumber price soldAt sellerFullName
                passenger { id fullName dateOfBirth passport gender phone email address }
              }
            }
            """, new { trainId, carriageNumber, seatNumber });

    // 9. Все пассажиры вагона
    public Task<CarriagePassengersResponse> GetCarriagePassengersAsync(int trainId, int carriageNumber) =>
        _gql.SendAsync<CarriagePassengersResponse>("CarriagePassengers", """
            query CarriagePassengers($trainId: Int!, $carriageNumber: Int!) {
              carriagePassengers(trainId: $trainId, carriageNumber: $carriageNumber) {
                trainNumber carriageNumber carriageType totalSeats soldSeats
                passengers {
                  seatNumber price soldAt sellerFullName ticketId
                  passenger { id fullName dateOfBirth passport gender phone email address }
                }
              }
            }
            """, new { trainId, carriageNumber });

    // 10. Свободные места в интервале цен
    public Task<FreeSeatsByPriceResponse> GetFreeSeatsByPriceRangeAsync(int trainId, decimal minPrice, decimal maxPrice) =>
        _gql.SendAsync<FreeSeatsByPriceResponse>("FreeSeatsByPriceRange", """
            query FreeSeatsByPriceRange($trainId: Int!, $minPrice: Decimal!, $maxPrice: Decimal!) {
              freeSeatsByPriceRange(trainId: $trainId, minPrice: $minPrice, maxPrice: $maxPrice) {
                ticketId trainId trainNumber carriageNumber carriageType seatNumber price
              }
            }
            """, new { trainId, minPrice, maxPrice });

    public async Task<List<PassengerData>> GetAllPassengersAsync(bool force = false)
    {
        if (!force && _passengersCache is not null) return _passengersCache;
        var res = await _gql.SendAsync<PassengersResponse>("AllPassengers", """
            query AllPassengers {
              allPassengers { id fullName dateOfBirth passport gender phone email address }
            }
            """);
        _passengersCache = res.AllPassengers;
        return res.AllPassengers;
    }

    public async Task<List<SellerInfo>> GetAllSellersAsync(bool force = false)
    {
        if (!force && _sellersCache is not null) return _sellersCache;
        var res = await _gql.SendAsync<SellersResponse>("AllSellers", """
            query AllSellers {
              allSellers { id fullName personnelNumber position phone email }
            }
            """);
        _sellersCache = res.AllSellers;
        return res.AllSellers;
    }

    public async Task<TicketOperationResult> SellTicketAsync(int trainId, int carriageNumber, int seatNumber, int passengerId, int sellerId)
    {
        var res = await _gql.SendAsync<SellTicketResponse>("SellTicket", """
            mutation SellTicket($trainId: Int!, $carriageNumber: Int!, $seatNumber: Int!, $passengerId: Int!, $sellerId: Int!) {
              sellTicket(trainId: $trainId, carriageNumber: $carriageNumber, seatNumber: $seatNumber, passengerId: $passengerId, sellerId: $sellerId) {
                ticketId trainNumber carriageNumber seatNumber price soldAt passengerFullName sellerFullName message
              }
            }
            """, new { trainId, carriageNumber, seatNumber, passengerId, sellerId });
        InvalidateCaches();
        return res.SellTicket;
    }

    public async Task<TicketOperationResult> RefundTicketAsync(int ticketId)
    {
        var res = await _gql.SendAsync<RefundTicketResponse>("RefundTicket", """
            mutation RefundTicket($ticketId: Int!) {
              refundTicket(ticketId: $ticketId) {
                ticketId trainNumber carriageNumber seatNumber price soldAt passengerFullName sellerFullName message
              }
            }
            """, new { ticketId });
        InvalidateCaches();
        return res.RefundTicket;
    }

    public async Task<PassengerData> CreatePassengerAsync(
        string fullName, DateTime dateOfBirth, string passport, string gender, string phone, string email, string address)
    {
        var res = await _gql.SendAsync<CreatePassengerResponse>("CreatePassenger", """
            mutation CreatePassenger($fullName: String!, $dateOfBirth: DateTime!, $passport: String!, $gender: String!, $phone: String!, $email: String!, $address: String!) {
              createPassenger(fullName: $fullName, dateOfBirth: $dateOfBirth, passport: $passport, gender: $gender, phone: $phone, email: $email, address: $address) {
                id fullName dateOfBirth passport gender phone email address
              }
            }
            """, new
        {
            fullName,
            dateOfBirth = new DateTime(dateOfBirth.Year, dateOfBirth.Month, dateOfBirth.Day, 0, 0, 0, DateTimeKind.Utc),
            passport,
            gender,
            phone,
            email,
            address
        });
        _passengersCache = null;
        return res.CreatePassenger;
    }

    // Обёртки корневых полей GraphQL
    public sealed class TrainsResponse { public List<TrainInfo> AllTrains { get; set; } = new(); }
    public sealed class TrainPassengersResponse { public List<PassengerWithTickets> TrainPassengers { get; set; } = new(); }
    public sealed class FreeSeatsResponse { public List<FreeSeat> FreeSeats { get; set; } = new(); }
    public sealed class FreeSeatsByPriceResponse { public List<FreeSeat> FreeSeatsByPriceRange { get; set; } = new(); }
    public sealed class MovementReportResponse { public MovementReport PassengerMovementReport { get; set; } = new(); }
    public sealed class PeriodSalesResponse { public SalesPeriodReport SoldTicketsCostByPeriod { get; set; } = new(); }
    public sealed class TrainCostResponse
    {
        public TrainCostReport? SoldTicketsCostByTrain { get; set; }
        public TrainCostReport? UnsoldTicketsCostByTrain { get; set; }
        public TrainCostReport Report => SoldTicketsCostByTrain ?? UnsoldTicketsCostByTrain ?? new();
    }
    public sealed class SeatPassengerResponse { public SeatPassengerReport? PassengerBySeat { get; set; } }
    public sealed class CarriagePassengersResponse { public CarriagePassengersReport CarriagePassengers { get; set; } = new(); }
    public sealed class PassengersResponse { public List<PassengerData> AllPassengers { get; set; } = new(); }
    public sealed class SellersResponse { public List<SellerInfo> AllSellers { get; set; } = new(); }
    public sealed class SellTicketResponse { public TicketOperationResult SellTicket { get; set; } = new(); }
    public sealed class RefundTicketResponse { public TicketOperationResult RefundTicket { get; set; } = new(); }
    public sealed class CreatePassengerResponse { public PassengerData CreatePassenger { get; set; } = new(); }
}
