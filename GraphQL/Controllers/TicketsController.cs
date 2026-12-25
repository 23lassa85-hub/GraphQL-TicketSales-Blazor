using GraphQL.DataAccess.DAO;
using GraphQL.Services;
using Microsoft.AspNetCore.Mvc;

namespace GraphQL.Controllers
{
    public class TicketsController : Controller
    {
        private readonly TicketSalesRepository _repository;

        public TicketsController(TicketSalesRepository repository)
        {
            _repository = repository;
        }

        private void PopulateSelectors()
        {
            ViewBag.Trains = _repository.GetAllTrains();
            ViewBag.Passengers = _repository.GetAllPassengers();
            ViewBag.Sellers = _repository.GetAllSellers();
        }

        // 1
        [HttpGet]
        public IActionResult Trains()
        {
            PopulateSelectors();
            ViewBag.Title = "1. Список всех поездов";
            return View(_repository.GetAllTrains());
        }

        // 2
        [HttpGet]
        public IActionResult TrainPassengers(int trainId = 1)
        {
            PopulateSelectors();
            ViewBag.Title = "2. Пассажиры заданного поезда";
            ViewBag.TrainId = trainId;
            try
            {
                return View(_repository.GetTrainPassengers(trainId));
            }
            catch (Exception ex)
            {
                ViewBag.Error = ex.Message;
                return View(new List<PassengerWithTicketsDto>());
            }
        }

        // 3
        [HttpGet]
        public IActionResult FreeSeats(int trainId = 1)
        {
            PopulateSelectors();
            ViewBag.Title = "3. Свободные места на поезд";
            ViewBag.TrainId = trainId;
            try
            {
                return View(_repository.GetFreeSeats(trainId));
            }
            catch (Exception ex)
            {
                ViewBag.Error = ex.Message;
                return View(new List<FreeSeatDto>());
            }
        }

        // 4
        [HttpGet]
        public IActionResult PassengerReport(int passengerId = 1)
        {
            PopulateSelectors();
            ViewBag.Title = "4. Справка о передвижениях пассажира";
            ViewBag.PassengerId = passengerId;
            try
            {
                return View(_repository.GetPassengerMovementReport(passengerId));
            }
            catch (Exception ex)
            {
                ViewBag.Error = ex.Message;
                return View((MovementReportDto?)null);
            }
        }

        // 5
        [HttpGet]
        public IActionResult PeriodSales(DateTime? from = null, DateTime? to = null)
        {
            PopulateSelectors();
            ViewBag.Title = "5. Стоимость проданных билетов за период";
            var fromValue = from ?? DateTime.UtcNow.Date.AddDays(-7);
            var toValue = to ?? DateTime.UtcNow.Date.AddDays(1).AddSeconds(-1);
            ViewBag.From = fromValue;
            ViewBag.To = toValue;

            try
            {
                return View(_repository.GetSoldTicketsCostByPeriod(fromValue, toValue));
            }
            catch (Exception ex)
            {
                ViewBag.Error = ex.Message;
                return View((SalesPeriodReportDto?)null);
            }
        }

        // 6
        [HttpGet]
        public IActionResult TrainSoldSales(int trainId = 1)
        {
            PopulateSelectors();
            ViewBag.Title = "6. Стоимость проданных билетов на поезд";
            ViewBag.TrainId = trainId;
            try
            {
                return View(_repository.GetSoldTicketsCostForTrain(trainId));
            }
            catch (Exception ex)
            {
                ViewBag.Error = ex.Message;
                return View((TrainCostReportDto?)null);
            }
        }

        // 7
        [HttpGet]
        public IActionResult TrainUnsoldSales(int trainId = 1)
        {
            PopulateSelectors();
            ViewBag.Title = "7. Стоимость непроданных билетов на поезд";
            ViewBag.TrainId = trainId;
            try
            {
                return View(_repository.GetUnsoldTicketsCostForTrain(trainId));
            }
            catch (Exception ex)
            {
                ViewBag.Error = ex.Message;
                return View((TrainCostReportDto?)null);
            }
        }

        // 8
        [HttpGet]
        public IActionResult SeatPassenger(int trainId = 1, int carriageNumber = 1, int seatNumber = 1)
        {
            PopulateSelectors();
            ViewBag.Title = "8. Справка о пассажире по месту в поезде";
            ViewBag.TrainId = trainId;
            ViewBag.CarriageNumber = carriageNumber;
            ViewBag.SeatNumber = seatNumber;
            try
            {
                return View(_repository.GetPassengerBySeat(trainId, carriageNumber, seatNumber));
            }
            catch (Exception ex)
            {
                ViewBag.Error = ex.Message;
                return View((SeatPassengerReportDto?)null);
            }
        }

        // 9
        [HttpGet]
        public IActionResult CarriagePassengers(int trainId = 1, int carriageNumber = 1)
        {
            PopulateSelectors();
            ViewBag.Title = "9. Пассажиры заданного вагона";
            ViewBag.TrainId = trainId;
            ViewBag.CarriageNumber = carriageNumber;
            try
            {
                return View(_repository.GetCarriagePassengers(trainId, carriageNumber));
            }
            catch (Exception ex)
            {
                ViewBag.Error = ex.Message;
                return View((CarriagePassengersReportDto?)null);
            }
        }

        // 10
        [HttpGet]
        public IActionResult PriceRangeSeats(int trainId = 1, decimal minPrice = 5000, decimal maxPrice = 6500)
        {
            PopulateSelectors();
            ViewBag.Title = "10. Свободные места в заданном интервале цен";
            ViewBag.TrainId = trainId;
            ViewBag.MinPrice = minPrice;
            ViewBag.MaxPrice = maxPrice;
            try
            {
                return View(_repository.GetFreeSeatsByPriceRange(trainId, minPrice, maxPrice));
            }
            catch (Exception ex)
            {
                ViewBag.Error = ex.Message;
                return View(new List<FreeSeatDto>());
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SellTicket(int trainId, int carriageNumber, int seatNumber, int passengerId, int sellerId)
        {
            try
            {
                var result = _repository.SellTicket(trainId, carriageNumber, seatNumber, passengerId, sellerId);
                TempData["Success"] = $"{result.Message} {result.PassengerFullName}, поезд {result.TrainNumber}, вагон {result.CarriageNumber}, место {result.SeatNumber}, цена {result.Price:N2} ₽.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(TrainPassengers), new { trainId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RefundTicket(int ticketId, int trainId)
        {
            try
            {
                var result = _repository.RefundTicket(ticketId);
                TempData["Success"] = $"{result.Message} Вагон {result.CarriageNumber}, место {result.SeatNumber}.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(TrainPassengers), new { trainId });
        }
    }
}
