namespace EA.Iws.Requests.Movement
{
    using System;
    using Core.Authorization;
    using Core.Authorization.Permissions;
    using Prsd.Core.Mediator;

    [RequestAuthorization(ExportMovementPermissions.CanEditExportMovementsInternal)]
    public class SetMovementContainer : IRequest<Unit>
    {
        public SetMovementContainer(Guid movementId)
        {
            MovementId = movementId;
        }

        public Guid MovementId { get; private set; }

        public string ContainerReference { get; set; }
    }
}