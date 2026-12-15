namespace EA.Iws.Web.Areas.AdminExportNotificationMovements.Controllers
{
    using Core.Authorization.Permissions;
    using Core.Movement;
    using Infrastructure;
    using Infrastructure.Authorization;
    using Prsd.Core.Mediator;
    using Requests.Movement;
    using Requests.Movement.Summary;
    using Requests.NotificationMovements.Capture;
    using Requests.NotificationMovements.Create;
    using System;
    using System.Threading.Tasks;
    using System.Web.Mvc;
    using ViewModels.MovementOverride;

    [AuthorizeActivity(UserAdministrationPermissions.CanOverrideShipmentData)]
    public class MovementOverrideController : Controller
    {
        private readonly IMediator mediator;
        private readonly IAuditService auditService;

        public MovementOverrideController(IMediator mediator, IAuditService auditService)
        {
            this.mediator = mediator;
            this.auditService = auditService;
        }

        public async Task<ActionResult> Index(Guid id, Guid movementId)
        {
            var result = await mediator.SendAsync(new GetMovementReceiptAndRecoveryData(movementId));
            var model = new IndexViewModel(result);
            await UpdateSummary(model, id);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Index(Guid id, Guid movementId, IndexViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await UpdateSummary(model, id);
                return View(model);
            }

            var isRejected = model.ShipmentTypes == ShipmentType.Rejected;
            var isPartiallyRejected = model.ShipmentTypes == ShipmentType.Partially;
            var isAccepted = model.ShipmentTypes == ShipmentType.Accepted;

            var data = new MovementReceiptAndRecoveryData
            {
                Id = movementId,
                NotificationId = id,
                ActualDate = model.ActualShipmentDate.Value,
                HasNoPrenotification = model.PrenotificationDate.HasValue ? false : true,
                PrenotificationDate = model.PrenotificationDate.HasValue ? model.PrenotificationDate.Value : (DateTime?)null,
                ReceiptDate = isAccepted && model.ReceivedDate.HasValue ? model.ReceivedDate.Value : (DateTime?)null,
                ActualQuantity = model.ActualQuantity,
                ReceiptUnits = model.Units,
                RejectionDate = (isRejected || isPartiallyRejected) && model.ReceivedDate.HasValue ? model.ReceivedDate.Value : (DateTime?)null,
                OperationCompleteDate = isRejected ? null : (model.Date.HasValue ? model.Date.Value : (DateTime?)null),  // Force null for Rejected
                RejectionReason = model.RejectionReason,
                Comments = model.HasComments ? model.Comments : null,
                // StatsMarking is only set for Rejected/Partially outcomes; always NULL for Accepted
                StatsMarking = (isRejected || isPartiallyRejected) ? model.StatsMarking : null,
                RejectedQuantity = model.RejectedQuantity,
                RejectedUnit = model.RejectedUnits,
                IsReceived = isAccepted,
                IsRejected = isRejected,
                IsPartiallyRejected = isPartiallyRejected,
                ContainerReference = model.ContainerReference
            };

            await mediator.SendAsync(new SetMovementReceiptAndRecoveryData(data));

            await this.auditService.AddMovementAudit(this.mediator,
                id, model.ShipmentNumber,
                User.GetUserId(),
                MovementAuditType.Edited);
            return RedirectToAction("Edit", "CaptureMovement", new { movementId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ChangeShipment(Guid id, int? shipmentNumber = null, int? newShipmentNumber = null)
        {
            if (newShipmentNumber.HasValue)
            {
                var movementId = await mediator.SendAsync(new GetMovementIdIfExists(id, newShipmentNumber.Value));

                if (movementId.HasValue)
                {
                    return RedirectToAction("Index", new { id, movementId });
                }
                else
                {
                    return RedirectToAction("Create", "CaptureMovement", new { id, shipmentNumber = newShipmentNumber.Value });
                }
            }
            else
            {
                if (shipmentNumber.HasValue)
                {
                    var movementId = await mediator.SendAsync(new GetMovementIdIfExists(id, shipmentNumber.Value));
                    if (movementId.HasValue)
                    {
                        return RedirectToAction("Index", new { id = id, movementId = movementId.Value });
                    }
                }
                return RedirectToAction("Create", "CaptureMovement", new { id });
            }
        }

        private async Task UpdateSummary(IndexViewModel model, Guid id)
        {
            var summary = await mediator.SendAsync(new GetInternalMovementSummary(id));
            model.SetSummaryData(summary);
        }
    }
}