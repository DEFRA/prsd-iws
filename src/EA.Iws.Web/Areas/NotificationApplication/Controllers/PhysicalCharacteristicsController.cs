namespace EA.Iws.Web.Areas.NotificationApplication.Controllers
{
    using System;
    using System.Linq;
    using System.Threading.Tasks;
    using System.Web.Mvc;
    using Core.Notification.Audit;
    using Core.WasteType;
    using EA.Iws.Core.PackagingType;
    using Infrastructure;
    using Prsd.Core.Mediator;
    using Prsd.Core.Web.ApiClient;
    using Prsd.Core.Web.Mvc.Extensions;
    using Requests.WasteType;
    using ViewModels.PhysicalCharacteristics;
    using Web.ViewModels.Shared;

    [Authorize]
    [NotificationReadOnlyFilter]
    public class PhysicalCharacteristicsController : Controller
    {
        private readonly IMediator mediator;
        private readonly IAuditService auditService;

        public PhysicalCharacteristicsController(IMediator mediator, IAuditService auditService)
        {
            this.mediator = mediator;
            this.auditService = auditService;
        }

        [HttpGet]
        public async Task<ActionResult> Index(Guid id, bool? backToOverview = null)
        {
            var physicalCharacteristics = CheckBoxCollectionViewModel.CreateFromEnum<PhysicalCharacteristicType>();
            physicalCharacteristics.ShowEnumValue = true;

            //We need to exclude 'other' as this will be handled separately
            physicalCharacteristics.PossibleValues = physicalCharacteristics.PossibleValues
                                                                            .Where(p => (PhysicalCharacteristicType)Enum.Parse(typeof(PhysicalCharacteristicType), p.Value) != PhysicalCharacteristicType.Other)
                                                                            .ToList();

            var model = new PhysicalCharacteristicsViewModel
            {
                PhysicalCharacteristics = physicalCharacteristics,
                NotificationId = id
            };

            var physicalCharacteristicsData =
                await mediator.SendAsync(new GetPhysicalCharacteristics(id));

            if (physicalCharacteristicsData != null)
            {
                model.PhysicalCharacteristics.SetSelectedValues(physicalCharacteristicsData.PhysicalCharacteristics);
                if (!string.IsNullOrWhiteSpace(physicalCharacteristicsData.OtherDescription))
                {
                    model.OtherSelected = true;
                    model.OtherDescription = physicalCharacteristicsData.OtherDescription;
                }
            }
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Index(PhysicalCharacteristicsViewModel model, bool? backToOverview = null)
        {
            // EnumType is not posted back with the form, and the view needs it to show the enum numbers when it is re-rendered.
            model.PhysicalCharacteristics.EnumType = typeof(PhysicalCharacteristicType);

            if (!ModelState.IsValid)
            {
                if (ModelState[string.Empty] != null && ModelState[string.Empty].Errors.Count == 1)
                {
                    ModelState[string.Empty].Errors.Clear();
                    ModelState.AddModelError("PhysicalCharacteristics", "Please choose at least one physical characteristic");
                }
                return View(model);
            }

            try
            {
                var selectedPackagingTypes = model.PhysicalCharacteristics.PossibleValues
                                                                          .Where(p => p.Selected)
                                                                          .Select(p => (PhysicalCharacteristicType)Enum.Parse(typeof(PhysicalCharacteristicType), p.Value))
                                                                          .ToList();

                if (model.OtherSelected)
                {
                    selectedPackagingTypes.Add(PhysicalCharacteristicType.Other);
                }

                var existingPhysicalCharacteristicsData = await mediator.SendAsync(new GetPhysicalCharacteristics(model.NotificationId));

                await
                    mediator.SendAsync(new SetPhysicalCharacteristics(selectedPackagingTypes, model.NotificationId,
                            model.OtherDescription));

                await this.auditService.AddAuditEntry(this.mediator,
                   model.NotificationId,
                   User.GetUserId(),
                   existingPhysicalCharacteristicsData.PhysicalCharacteristics.Count == 0 ? NotificationAuditType.Added : NotificationAuditType.Updated,
                   NotificationAuditScreenType.PhysicalCharacteristics);

                if (backToOverview.GetValueOrDefault())
                {
                    return RedirectToAction("Index", "Home", new { id = model.NotificationId });
                }

                return RedirectToAction("Index", "BaselOecdCode", new { id = model.NotificationId });
            }
            catch (ApiBadRequestException ex)
            {
                this.HandleBadRequest(ex);
                if (ModelState.IsValid)
                {
                    throw;
                }
            }
            return View(model);
        }
    }
}