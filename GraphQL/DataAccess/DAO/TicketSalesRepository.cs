using GraphQL.DataAccess.Entity;
using GraphQL.Services;
using Microsoft.EntityFrameworkCore;
using KeyNotFoundException = System.Collections.Generic.KeyNotFoundException;

namespace GraphQL.DataAccess.DAO
{
    public class TicketSalesRepository
    {
        private readonly AppDbContext _context;

        public TicketSalesRepository(AppDbContext context)
        {
            _context = context;
        }

        // 1. Выдать список всех поездов
        public List<TrainListItemDto> GetAllTrains()
        {
            return _context.Trains
                .AsNoTracking()
                .Include(t => t.Tickets)
                .OrderBy(t => t.Number)
                .AsEnumerable()
                .Select(t => new TrainListItemDto
                {
                    Id = t.Id,
                    Number = t.Number,
                    Name = t.Name,
                    RouteFrom = t.RouteFrom,
                    RouteTo = t.RouteTo,
                    DepartureTime = t.DepartureTime,
                    ArrivalTime = t.ArrivalTime,
                    TotalSeats = t.Tickets.Count,
                    SoldSeats = t.Tickets.Count(x => x.PassengerId != null),
                    FreeSeats = t.Tickets.Count(x => x.PassengerId == null)
                })
                .ToList();
        }

        // 2. Вывести список всех пассажиров заданного поезда с персональными данными
        public List<PassengerWithTicketsDto> GetTrainPassengers(int trainId)
        {
            var train = EnsureTrain(trainId);

            var tickets = _context.Tickets
                .AsNoTracking()
                .Include(t => t.Train)
                .Include(t => t.Carriage)
                .Include(t => t.Passenger)
                .Include(t => t.Seller)
                .Where(t => t.TrainId == trainId && t.PassengerId != null)
                .AsEnumerable()
                .OrderBy(t => t.Carriage.Number)
                .ThenBy(t => t.SeatNumber)
                .ToList();

            return tickets
                .GroupBy(t => t.PassengerId!.Value)
                .Select(g =>
                {
                    var first = g.First();
                    return new PassengerWithTicketsDto
                    {
                        PersonalData = ToPersonalData(first.Passenger!),
                        TicketsCount = g.Count(),
                        Tickets = g.Select(ToPassengerTicket).ToList()
                    };
                })
                .OrderBy(p => p.PersonalData.FullName)
                .ToList();
        }

        // 3. Выдать список свободных мест для заданного поезда
        public List<FreeSeatDto> GetFreeSeats(int trainId)
        {
            EnsureTrain(trainId);

            return _context.Tickets
                .AsNoTracking()
                .Include(t => t.Train)
                .Include(t => t.Carriage)
                .Where(t => t.TrainId == trainId && t.PassengerId == null)
                .AsEnumerable()
                .OrderBy(t => t.Carriage.Number)
                .ThenBy(t => t.SeatNumber)
                .Select(t => new FreeSeatDto
                {
                    TicketId = t.Id,
                    TrainId = t.TrainId,
                    TrainNumber = t.Train.Number,
                    CarriageNumber = t.Carriage.Number,
                    CarriageType = t.Carriage.Type,
                    SeatNumber = t.SeatNumber,
                    Price = t.Price
                })
                .ToList();
        }

        // 4. Сформировать справку по пассажиру обо всех его передвижениях
        public MovementReportDto GetPassengerMovementReport(int passengerId)
        {
            var passenger = _context.Passengers.AsNoTracking().FirstOrDefault(p => p.Id == passengerId)
                ?? throw new KeyNotFoundException($"Пассажир с Id={passengerId} не найден.");

            var tickets = _context.Tickets
                .AsNoTracking()
                .Include(t => t.Train)
                .Include(t => t.Carriage)
                .Include(t => t.Seller)
                .Where(t => t.PassengerId == passengerId)
                .AsEnumerable()
                .OrderBy(t => t.Train.DepartureTime)
                .ToList();

            return new MovementReportDto
            {
                Passenger = ToPersonalData(passenger),
                TotalMovements = tickets.Count,
                TotalSpent = tickets.Sum(t => t.Price),
                Movements = tickets.Select(t => new MovementItemDto
                {
                    TicketId = t.Id,
                    TrainNumber = t.Train.Number,
                    TrainName = t.Train.Name,
                    RouteFrom = t.Train.RouteFrom,
                    RouteTo = t.Train.RouteTo,
                    DepartureTime = t.Train.DepartureTime,
                    ArrivalTime = t.Train.ArrivalTime,
                    CarriageNumber = t.Carriage.Number,
                    SeatNumber = t.SeatNumber,
                    Price = t.Price,
                    SoldAt = t.SoldAt,
                    SellerFullName = t.Seller?.FullName
                }).ToList()
            };
        }

        // 5. Рассчитать стоимость всех проданных билетов за заданный период времени
        public SalesPeriodReportDto GetSoldTicketsCostByPeriod(DateTime from, DateTime to)
        {
            var fromUtc = NormalizeUtc(from);
            var toUtc = NormalizeUtc(to);

            if (fromUtc > toUtc)
            {
                throw new ArgumentException("Начало периода не может быть позже его окончания.");
            }

            var tickets = _context.Tickets
                .AsNoTracking()
                .Include(t => t.Train)
                .Include(t => t.Carriage)
                .Include(t => t.Passenger)
                .Include(t => t.Seller)
                .Where(t => t.PassengerId != null && t.SoldAt != null && t.SoldAt >= fromUtc && t.SoldAt <= toUtc)
                .AsEnumerable()
                .OrderBy(t => t.SoldAt)
                .ToList();

            return new SalesPeriodReportDto
            {
                From = fromUtc,
                To = toUtc,
                SoldTicketsCount = tickets.Count,
                TotalCost = tickets.Sum(t => t.Price),
                Tickets = tickets.Select(t => new SoldTicketDto
                {
                    TicketId = t.Id,
                    TrainNumber = t.Train.Number,
                    TrainName = t.Train.Name,
                    RouteFrom = t.Train.RouteFrom,
                    RouteTo = t.Train.RouteTo,
                    DepartureTime = t.Train.DepartureTime,
                    CarriageNumber = t.Carriage.Number,
                    SeatNumber = t.SeatNumber,
                    Price = t.Price,
                    SoldAt = t.SoldAt,
                    PassengerFullName = t.Passenger?.FullName ?? string.Empty,
                    SellerFullName = t.Seller?.FullName ?? string.Empty
                }).ToList(),
                BySellers = tickets
                    .Where(t => t.SellerId.HasValue)
                    .GroupBy(t => new { SellerId = t.SellerId!.Value, SellerName = t.Seller?.FullName ?? string.Empty })
                    .Select(g => new SellerSalesSummaryDto
                    {
                        SellerId = g.Key.SellerId,
                        SellerFullName = g.Key.SellerName,
                        TicketsSold = g.Count(),
                        TotalCost = g.Sum(x => x.Price)
                    })
                    .OrderByDescending(x => x.TotalCost)
                    .ToList()
            };
        }

        // 6. Рассчитать стоимость всех проданных билетов на заданный поезд
        public TrainCostReportDto GetSoldTicketsCostForTrain(int trainId)
        {
            return GetTrainCostReport(trainId, sold: true);
        }

        // 7. Рассчитать стоимость всех непроданных билетов на заданный поезд
        public TrainCostReportDto GetUnsoldTicketsCostForTrain(int trainId)
        {
            return GetTrainCostReport(trainId, sold: false);
        }

        // 8. Выдать справку о пассажире, купившем билет на заданное место в поезде
        public SeatPassengerReportDto GetPassengerBySeat(int trainId, int carriageNumber, int seatNumber)
        {
            EnsureTrain(trainId);

            var ticket = _context.Tickets
                .AsNoTracking()
                .Include(t => t.Train)
                .Include(t => t.Carriage)
                .Include(t => t.Passenger)
                .Include(t => t.Seller)
                .FirstOrDefault(t => t.TrainId == trainId && t.Carriage.Number == carriageNumber && t.SeatNumber == seatNumber);

            if (ticket == null)
            {
                throw new KeyNotFoundException($"Вагон №{carriageNumber} с местом {seatNumber} в поезде Id={trainId} не найден.");
            }

            if (ticket.Passenger == null || ticket.PassengerId == null)
            {
                throw new InvalidOperationException($"Место {seatNumber} в вагоне №{carriageNumber} поезда {ticket.Train.Number} свободно — билет ещё не продан.");
            }

            return new SeatPassengerReportDto
            {
                TrainId = ticket.TrainId,
                TrainNumber = ticket.Train.Number,
                TrainName = ticket.Train.Name,
                CarriageNumber = ticket.Carriage.Number,
                SeatNumber = ticket.SeatNumber,
                Price = ticket.Price,
                SoldAt = ticket.SoldAt,
                SellerFullName = ticket.Seller?.FullName,
                Passenger = ToPersonalData(ticket.Passenger)
            };
        }

        // 9. Вывести список всех пассажиров заданного вагона поезда со всеми персональными данными
        public CarriagePassengersReportDto GetCarriagePassengers(int trainId, int carriageNumber)
        {
            var train = EnsureTrain(trainId);

            var carriage = _context.Carriages
                .AsNoTracking()
                .FirstOrDefault(c => c.TrainId == trainId && c.Number == carriageNumber)
                ?? throw new KeyNotFoundException($"В вагонах поезда {train.Number} не найден вагон №{carriageNumber}.");

            var allTickets = _context.Tickets
                .AsNoTracking()
                .Include(t => t.Passenger)
                .Include(t => t.Seller)
                .Where(t => t.CarriageId == carriage.Id)
                .AsEnumerable()
                .OrderBy(t => t.SeatNumber)
                .ToList();

            return new CarriagePassengersReportDto
            {
                TrainId = train.Id,
                TrainNumber = train.Number,
                TrainName = train.Name,
                CarriageNumber = carriage.Number,
                CarriageType = carriage.Type,
                TotalSeats = allTickets.Count,
                SoldSeats = allTickets.Count(t => t.PassengerId != null),
                Passengers = allTickets
                    .Where(t => t.Passenger != null)
                    .Select(t => new CarriagePassengerItemDto
                    {
                        Passenger = ToPersonalData(t.Passenger!),
                        TicketId = t.Id,
                        SeatNumber = t.SeatNumber,
                        Price = t.Price,
                        SoldAt = t.SoldAt,
                        SellerFullName = t.Seller?.FullName
                    })
                    .ToList()
            };
        }

        // 10. Выдать все свободные места в поезде, стоимость которых принадлежит заданному интервалу цен
        public List<FreeSeatDto> GetFreeSeatsByPriceRange(int trainId, decimal minPrice, decimal maxPrice)
        {
            EnsureTrain(trainId);

            if (minPrice < 0 || maxPrice < 0)
            {
                throw new ArgumentException("Цены не могут быть отрицательными.");
            }

            if (minPrice > maxPrice)
            {
                throw new ArgumentException("Минимальная цена не может превышать максимальную.");
            }

            return _context.Tickets
                .AsNoTracking()
                .Include(t => t.Train)
                .Include(t => t.Carriage)
                .Where(t => t.TrainId == trainId && t.PassengerId == null && t.Price >= minPrice && t.Price <= maxPrice)
                .AsEnumerable()
                .OrderBy(t => t.Price)
                .ThenBy(t => t.Carriage.Number)
                .ThenBy(t => t.SeatNumber)
                .Select(t => new FreeSeatDto
                {
                    TicketId = t.Id,
                    TrainId = t.TrainId,
                    TrainNumber = t.Train.Number,
                    CarriageNumber = t.Carriage.Number,
                    CarriageType = t.Carriage.Type,
                    SeatNumber = t.SeatNumber,
                    Price = t.Price
                })
                .ToList();
        }

        public List<PassengerPersonalDataDto> GetAllPassengers()
        {
            return _context.Passengers
                .AsNoTracking()
                .OrderBy(p => p.FullName)
                .AsEnumerable()
                .Select(ToPersonalData)
                .ToList();
        }

        public List<Seller> GetAllSellers()
        {
            return _context.Sellers.AsNoTracking().OrderBy(s => s.Id).ToList();
        }

        public TicketOperationResultDto SellTicket(int trainId, int carriageNumber, int seatNumber, int passengerId, int sellerId)
        {
            var ticket = _context.Tickets
                .Include(t => t.Train)
                .Include(t => t.Carriage)
                .Include(t => t.Passenger)
                .Include(t => t.Seller)
                .FirstOrDefault(t => t.TrainId == trainId && t.Carriage.Number == carriageNumber && t.SeatNumber == seatNumber)
                ?? throw new KeyNotFoundException($"Место {seatNumber} в вагоне №{carriageNumber} поезда Id={trainId} не найдено.");

            if (ticket.PassengerId.HasValue)
            {
                throw new InvalidOperationException($"Место {seatNumber} в вагоне №{carriageNumber} уже занято пассажиром {ticket.Passenger?.FullName}.");
            }

            var passenger = _context.Passengers.Find(passengerId)
                ?? throw new KeyNotFoundException($"Пассажир с Id={passengerId} не найден.");
            var seller = _context.Sellers.Find(sellerId)
                ?? throw new KeyNotFoundException($"Продавец с Id={sellerId} не найден.");

            ticket.PassengerId = passenger.Id;
            ticket.Passenger = passenger;
            ticket.SellerId = seller.Id;
            ticket.Seller = seller;
            ticket.SoldAt = DateTime.UtcNow;
            _context.SaveChanges();

            return new TicketOperationResultDto
            {
                TicketId = ticket.Id,
                TrainNumber = ticket.Train.Number,
                CarriageNumber = ticket.Carriage.Number,
                SeatNumber = ticket.SeatNumber,
                Price = ticket.Price,
                SoldAt = ticket.SoldAt,
                PassengerFullName = passenger.FullName,
                SellerFullName = seller.FullName,
                Message = "Билет успешно продан."
            };
        }

        public TicketOperationResultDto RefundTicket(int ticketId)
        {
            var ticket = _context.Tickets
                .Include(t => t.Train)
                .Include(t => t.Carriage)
                .Include(t => t.Passenger)
                .Include(t => t.Seller)
                .FirstOrDefault(t => t.Id == ticketId)
                ?? throw new KeyNotFoundException($"Билет с Id={ticketId} не найден.");

            if (!ticket.PassengerId.HasValue)
            {
                throw new InvalidOperationException($"Билет с Id={ticketId} на это место ещё не продан.");
            }

            var passengerName = ticket.Passenger?.FullName;
            var sellerName = ticket.Seller?.FullName;
            var soldAt = ticket.SoldAt;

            ticket.PassengerId = null;
            ticket.Passenger = null;
            ticket.SellerId = null;
            ticket.Seller = null;
            ticket.SoldAt = null;
            _context.SaveChanges();

            return new TicketOperationResultDto
            {
                TicketId = ticket.Id,
                TrainNumber = ticket.Train.Number,
                CarriageNumber = ticket.Carriage.Number,
                SeatNumber = ticket.SeatNumber,
                Price = ticket.Price,
                SoldAt = soldAt,
                PassengerFullName = passengerName,
                SellerFullName = sellerName,
                Message = "Билет возвращён. Место снова свободно."
            };
        }

        public PassengerPersonalDataDto CreatePassenger(string fullName, DateTime dateOfBirth, string passport, string gender, string phone, string email, string address)
        {
            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(passport))
            {
                throw new ArgumentException("ФИО и номер паспорта обязательны.");
            }

            if (_context.Passengers.Any(p => p.Passport == passport))
            {
                throw new InvalidOperationException($"Пассажир с паспортом {passport} уже существует.");
            }

            var passenger = new Passenger
            {
                FullName = fullName.Trim(),
                DateOfBirth = NormalizeUtc(dateOfBirth),
                Passport = passport.Trim(),
                Gender = gender,
                Phone = phone,
                Email = email,
                Address = address
            };

            _context.Passengers.Add(passenger);
            _context.SaveChanges();
            return ToPersonalData(passenger);
        }

        private TrainCostReportDto GetTrainCostReport(int trainId, bool sold)
        {
            var train = EnsureTrain(trainId);

            var query = _context.Tickets
                .AsNoTracking()
                .Include(t => t.Carriage)
                .Include(t => t.Passenger)
                .Include(t => t.Seller)
                .Where(t => t.TrainId == trainId);

            var tickets = (sold
                    ? query.Where(t => t.PassengerId != null)
                    : query.Where(t => t.PassengerId == null))
                .AsEnumerable()
                .OrderBy(t => t.Carriage.Number)
                .ThenBy(t => t.SeatNumber)
                .ToList();

            return new TrainCostReportDto
            {
                TrainId = train.Id,
                TrainNumber = train.Number,
                TrainName = train.Name,
                TicketStatus = sold ? "Проданные" : "Непроданные",
                TicketsCount = tickets.Count,
                TotalCost = tickets.Sum(t => t.Price),
                Tickets = tickets.Select(t => new TicketCostItemDto
                {
                    TicketId = t.Id,
                    CarriageNumber = t.Carriage.Number,
                    CarriageType = t.Carriage.Type,
                    SeatNumber = t.SeatNumber,
                    Price = t.Price,
                    PassengerFullName = t.Passenger?.FullName,
                    SellerFullName = t.Seller?.FullName,
                    SoldAt = t.SoldAt
                }).ToList()
            };
        }

        private Train EnsureTrain(int trainId)
        {
            return _context.Trains.AsNoTracking().FirstOrDefault(t => t.Id == trainId)
                ?? throw new KeyNotFoundException($"Поезд с Id={trainId} не найден.");
        }

        private static DateTime NormalizeUtc(DateTime value)
        {
            return value.Kind switch
            {
                DateTimeKind.Utc => value,
                DateTimeKind.Local => value.ToUniversalTime(),
                _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
            };
        }

        private static PassengerPersonalDataDto ToPersonalData(Passenger passenger) => new()
        {
            Id = passenger.Id,
            FullName = passenger.FullName,
            DateOfBirth = passenger.DateOfBirth,
            Passport = passenger.Passport,
            Gender = passenger.Gender,
            Phone = passenger.Phone,
            Email = passenger.Email,
            Address = passenger.Address
        };

        private static PassengerTicketDto ToPassengerTicket(Ticket t) => new()
        {
            TicketId = t.Id,
            TrainId = t.TrainId,
            TrainNumber = t.Train.Number,
            TrainName = t.Train.Name,
            RouteFrom = t.Train.RouteFrom,
            RouteTo = t.Train.RouteTo,
            DepartureTime = t.Train.DepartureTime,
            ArrivalTime = t.Train.ArrivalTime,
            CarriageNumber = t.Carriage.Number,
            SeatNumber = t.SeatNumber,
            Price = t.Price,
            SoldAt = t.SoldAt,
            SellerFullName = t.Seller?.FullName
        };
    }
}
