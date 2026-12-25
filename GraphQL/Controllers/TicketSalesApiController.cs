using GraphQL.DataAccess.DAO;
using Microsoft.AspNetCore.Mvc;
using KeyNotFoundException = System.Collections.Generic.KeyNotFoundException;

namespace GraphQL.Controllers
{
    [ApiController]
    [Route("api/tickets")]
    [Produces("application/json")]
    public class TicketSalesApiController : ControllerBase
    {
        private readonly TicketSalesRepository _repository;

        public TicketSalesApiController(TicketSalesRepository repository)
        {
            _repository = repository;
        }

        [HttpGet("trains")]
        public IActionResult GetAllTrains() => Execute(() => _repository.GetAllTrains());

        [HttpGet("trains/{trainId}/passengers")]
        public IActionResult GetTrainPassengers(int trainId) => Execute(() => _repository.GetTrainPassengers(trainId));

        [HttpGet("trains/{trainId}/free-seats")]
        public IActionResult GetFreeSeats(int trainId) => Execute(() => _repository.GetFreeSeats(trainId));

        [HttpGet("passengers/{passengerId}/movements")]
        public IActionResult GetPassengerMovements(int passengerId) => Execute(() => _repository.GetPassengerMovementReport(passengerId));

        [HttpGet("sales/by-period")]
        public IActionResult GetSoldTicketsByPeriod([FromQuery] DateTime from, [FromQuery] DateTime to)
            => Execute(() => _repository.GetSoldTicketsCostByPeriod(from, to));

        [HttpGet("trains/{trainId}/sold-cost")]
        public IActionResult GetSoldTicketsCost(int trainId) => Execute(() => _repository.GetSoldTicketsCostForTrain(trainId));

        [HttpGet("trains/{trainId}/unsold-cost")]
        public IActionResult GetUnsoldTicketsCost(int trainId) => Execute(() => _repository.GetUnsoldTicketsCostForTrain(trainId));

        [HttpGet("trains/{trainId}/carriages/{carriageNumber}/seats/{seatNumber}/passenger")]
        public IActionResult GetPassengerBySeat(int trainId, int carriageNumber, int seatNumber)
            => Execute(() => _repository.GetPassengerBySeat(trainId, carriageNumber, seatNumber));

        [HttpGet("trains/{trainId}/carriages/{carriageNumber}/passengers")]
        public IActionResult GetCarriagePassengers(int trainId, int carriageNumber)
            => Execute(() => _repository.GetCarriagePassengers(trainId, carriageNumber));

        [HttpGet("trains/{trainId}/free-seats-by-price")]
        public IActionResult GetFreeSeatsByPrice(int trainId, [FromQuery] decimal minPrice, [FromQuery] decimal maxPrice)
            => Execute(() => _repository.GetFreeSeatsByPriceRange(trainId, minPrice, maxPrice));

        [HttpPost("sell")]
        public IActionResult SellTicket([FromBody] SellTicketRequest request)
            => Execute(() => _repository.SellTicket(request.TrainId, request.CarriageNumber, request.SeatNumber, request.PassengerId, request.SellerId));

        [HttpPost("refund/{ticketId}")]
        public IActionResult RefundTicket(int ticketId) => Execute(() => _repository.RefundTicket(ticketId));

        private IActionResult Execute<T>(Func<T> action)
        {
            try
            {
                return Ok(action());
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { error = ex.Message });
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        public record SellTicketRequest(int TrainId, int CarriageNumber, int SeatNumber, int PassengerId, int SellerId);
    }
}
