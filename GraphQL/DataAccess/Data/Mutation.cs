using GraphQL.DataAccess.DAO;
using GraphQL.Services;
using HotChocolate;
using HotChocolate.Subscriptions;

namespace GraphQL.DataAccess.Data
{
    public class Mutation
    {
        [GraphQLName("sellTicket")]
        public async Task<TicketOperationResultDto> SellTicket(
            [Service] TicketSalesRepository repository,
            [Service] ITopicEventSender eventSender,
            int trainId,
            int carriageNumber,
            int seatNumber,
            int passengerId,
            int sellerId)
        {
            var result = GraphQLServiceCall.Run(() => repository.SellTicket(trainId, carriageNumber, seatNumber, passengerId, sellerId));
            await eventSender.SendAsync("TicketSold", result);
            return result;
        }

        [GraphQLName("refundTicket")]
        public async Task<TicketOperationResultDto> RefundTicket(
            [Service] TicketSalesRepository repository,
            [Service] ITopicEventSender eventSender,
            int ticketId)
        {
            var result = GraphQLServiceCall.Run(() => repository.RefundTicket(ticketId));
            await eventSender.SendAsync("TicketRefunded", result);
            return result;
        }

        [GraphQLName("createPassenger")]
        public PassengerPersonalDataDto CreatePassenger(
            [Service] TicketSalesRepository repository,
            string fullName,
            DateTime dateOfBirth,
            string passport,
            string gender,
            string phone,
            string email,
            string address)
            => GraphQLServiceCall.Run(() => repository.CreatePassenger(fullName, dateOfBirth, passport, gender, phone, email, address));
    }
}
