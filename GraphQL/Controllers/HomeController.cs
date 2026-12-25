using GraphQL.DataAccess.DAO;
using Microsoft.AspNetCore.Mvc;

namespace GraphQL.Controllers
{
    public class HomeController : Controller
    {
        private readonly TicketSalesRepository _repository;

        public HomeController(TicketSalesRepository repository)
        {
            _repository = repository;
        }

        public IActionResult Index()
        {
            ViewBag.Trains = _repository.GetAllTrains();
            ViewBag.Passengers = _repository.GetAllPassengers();
            ViewBag.Sellers = _repository.GetAllSellers();
            return View();
        }
    }
}
