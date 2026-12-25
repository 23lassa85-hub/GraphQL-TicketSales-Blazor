using GraphQL.Services;
using HotChocolate;
using HotChocolate.Execution;
using HotChocolate.Subscriptions;

namespace GraphQL.DataAccess.Data
{
    public class Subscription
    {
#pragma warning disable CS0618 // Подход SubscribeAndResolve сохранён из примера преподавателя
        [SubscribeAndResolve]
        [GraphQLName("onTicketSold")]
        public async ValueTask<ISourceStream<TicketOperationResultDto>> OnTicketSold(
            [Service] ITopicEventReceiver eventReceiver,
            CancellationToken cancellationToken)
        {
            return await eventReceiver.SubscribeAsync<TicketOperationResultDto>("TicketSold", cancellationToken);
        }

        [SubscribeAndResolve]
        [GraphQLName("onTicketRefunded")]
        public async ValueTask<ISourceStream<TicketOperationResultDto>> OnTicketRefunded(
            [Service] ITopicEventReceiver eventReceiver,
            CancellationToken cancellationToken)
        {
            return await eventReceiver.SubscribeAsync<TicketOperationResultDto>("TicketRefunded", cancellationToken);
        }
#pragma warning restore CS0618
    }
}
