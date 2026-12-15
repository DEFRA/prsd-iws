namespace EA.Iws.RequestHandlers.Movement
{
    using System.Threading.Tasks;
    using DataAccess;
    using Domain.Movement;
    using Prsd.Core.Mediator;
    using Requests.Movement;

    internal class SetMovementContainerHandler : IRequestHandler<SetMovementContainer, Unit>
    {
        private readonly IwsContext context;
        private readonly IMovementRepository repository;

        public SetMovementContainerHandler(IMovementRepository repository, IwsContext context)
        {
            this.repository = repository;
            this.context = context;
        }

        public async Task<Unit> HandleAsync(SetMovementContainer message)
        {
            var movement = await repository.GetById(message.MovementId);
            if (!string.IsNullOrWhiteSpace(message.ContainerReference))
            {
                movement.SetContainer(message.ContainerReference);
            }

            await context.SaveChangesAsync();

            return Unit.Value;
        }
    }
}