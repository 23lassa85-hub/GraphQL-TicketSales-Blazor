using GraphQL.DataAccess.DAO;
using GraphQL.DataAccess.Entity;
using GraphQL.Services;
using HotChocolate;
using KeyNotFoundException = System.Collections.Generic.KeyNotFoundException;

namespace GraphQL.DataAccess.Data
{
    public class Query
    {
        [GraphQLName("allTrains")]
        public List<TrainListItemDto> GetAllTrains([Service] TicketSalesRepository repository)
            => GraphQLServiceCall.Run(() => repository.GetAllTrains());

        [GraphQLName("trainPassengers")]
        public List<PassengerWithTicketsDto> GetTrainPassengers([Service] TicketSalesRepository repository, int trainId)
            => GraphQLServiceCall.Run(() => repository.GetTrainPassengers(trainId));

        [GraphQLName("freeSeats")]
        public List<FreeSeatDto> GetFreeSeats([Service] TicketSalesRepository repository, int trainId)
            => GraphQLServiceCall.Run(() => repository.GetFreeSeats(trainId));

        [GraphQLName("passengerMovementReport")]
        public MovementReportDto GetPassengerMovementReport([Service] TicketSalesRepository repository, int passengerId)
            => GraphQLServiceCall.Run(() => repository.GetPassengerMovementReport(passengerId));

        [GraphQLName("soldTicketsCostByPeriod")]
        public SalesPeriodReportDto GetSoldTicketsCostByPeriod([Service] TicketSalesRepository repository, DateTime from, DateTime to)
            => GraphQLServiceCall.Run(() => repository.GetSoldTicketsCostByPeriod(from, to));

        [GraphQLName("soldTicketsCostByTrain")]
        public TrainCostReportDto GetSoldTicketsCostForTrain([Service] TicketSalesRepository repository, int trainId)
            => GraphQLServiceCall.Run(() => repository.GetSoldTicketsCostForTrain(trainId));

        [GraphQLName("unsoldTicketsCostByTrain")]
        public TrainCostReportDto GetUnsoldTicketsCostForTrain([Service] TicketSalesRepository repository, int trainId)
            => GraphQLServiceCall.Run(() => repository.GetUnsoldTicketsCostForTrain(trainId));

        [GraphQLName("passengerBySeat")]
        public SeatPassengerReportDto GetPassengerBySeat([Service] TicketSalesRepository repository, int trainId, int carriageNumber, int seatNumber)
            => GraphQLServiceCall.Run(() => repository.GetPassengerBySeat(trainId, carriageNumber, seatNumber));

        [GraphQLName("carriagePassengers")]
        public CarriagePassengersReportDto GetCarriagePassengers([Service] TicketSalesRepository repository, int trainId, int carriageNumber)
            => GraphQLServiceCall.Run(() => repository.GetCarriagePassengers(trainId, carriageNumber));

        [GraphQLName("freeSeatsByPriceRange")]
        public List<FreeSeatDto> GetFreeSeatsByPriceRange([Service] TicketSalesRepository repository, int trainId, decimal minPrice, decimal maxPrice)
            => GraphQLServiceCall.Run(() => repository.GetFreeSeatsByPriceRange(trainId, minPrice, maxPrice));

        // Вспомогательные запросы для выбора идентификаторов пассажиров и продавцов
        [GraphQLName("allPassengers")]
        public List<PassengerPersonalDataDto> GetAllPassengers([Service] TicketSalesRepository repository)
            => GraphQLServiceCall.Run(() => repository.GetAllPassengers());

        [GraphQLName("allSellers")]
        public List<Seller> GetAllSellers([Service] TicketSalesRepository repository)
            => GraphQLServiceCall.Run(repository.GetAllSellers);
    }

    internal static class GraphQLServiceCall
    {
        public static T Run<T>(Func<T> action)
        {
            try
            {
                return action();
            }
            catch (Exception ex) when (ex is KeyNotFoundException or ArgumentException or InvalidOperationException)
            {
                throw new GraphQLException(ex.Message);
            }
        }
    }
}
