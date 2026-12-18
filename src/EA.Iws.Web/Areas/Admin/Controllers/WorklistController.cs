namespace EA.Iws.Web.Areas.Admin.Controllers
{
    using System;
    using System.Globalization;
    using System.Linq;
    using System.Threading.Tasks;
    using System.Web.Mvc;
    using System.Web.Routing;
    using Core.ImportNotificationAssessment;
    using Core.NotificationAssessment;
    using Infrastructure.Authorization;
    using Prsd.Core.Mediator;
    using Requests.ImportNotificationAssessment;
    using Requests.NotificationAssessment;
    using ViewModels.Worklist;

    [AuthorizeActivity(typeof(GetExportWorklist))]
    public class WorklistController : Controller
    {
        // Amounts are stored as DECIMAL(12,2)
        private const decimal MaximumNotificationCharge = 9999999999.99m;

        private static readonly CultureInfo CurrencyCulture = CultureInfo.GetCultureInfo("en-GB");

        private readonly IMediator mediator;
        private readonly AuthorizationService authorizationService;

        // Default export statuses
        private static readonly NotificationStatus[] DefaultExportStatuses = new[]
        {
            NotificationStatus.DecisionRequiredBy,
            NotificationStatus.InAssessment
        };

        // Default import statuses
        private static readonly ImportNotificationStatus[] DefaultImportStatuses = new[]
        {
            ImportNotificationStatus.ReadyToAcknowledge,
            ImportNotificationStatus.InAssessment
        };

        public enum WorklistTab
        {
            Export,
            Import,
            AwaitingPayment
        }

        public WorklistController(IMediator mediator, AuthorizationService authorizationService)
        {
            this.mediator = mediator;
            this.authorizationService = authorizationService;
        }

        [HttpGet]
        public async Task<ActionResult> Index(
            ExportWorklistFilterViewModel exportFilter, 
            ImportWorklistFilterViewModel importFilter, 
            int page = 1,
            WorklistTab tab = WorklistTab.Export,
            AwaitingPaymentFilterViewModel awaitingPaymentFilter = null)
        {
            var model = new WorklistViewModel();

            // The class-level activity is also held by external users, who must not see awaiting payment data.
            model.ShowAwaitingPaymentTab = await authorizationService.AuthorizeActivity(typeof(GetAwaitingPaymentWorklist));

            if (tab == WorklistTab.AwaitingPayment && !model.ShowAwaitingPaymentTab)
            {
                tab = WorklistTab.Export;
            }

            // Define allowed statuses for exports
            model.ExportStatuses = new[]
            {
                NotificationStatus.NotificationReceived,
                NotificationStatus.InAssessment,
                NotificationStatus.ReadyToTransmit,
                NotificationStatus.Transmitted,
                NotificationStatus.DecisionRequiredBy,
                NotificationStatus.Withdrawn,
                NotificationStatus.Objected,
                NotificationStatus.Consented
            };

            // Define allowed statuses for imports
            model.ImportStatuses = new[]
            {
                ImportNotificationStatus.NotificationReceived,
                ImportNotificationStatus.AwaitingAssessment,
                ImportNotificationStatus.InAssessment,
                ImportNotificationStatus.ReadyToAcknowledge,
                ImportNotificationStatus.DecisionRequiredBy,
                ImportNotificationStatus.Consented,
                ImportNotificationStatus.Objected,
                ImportNotificationStatus.ConsentWithdrawn,
                ImportNotificationStatus.Withdrawn
            };

            // ONLY load data for the active tab
            if (tab == WorklistTab.AwaitingPayment)
            {
                model.AwaitingPaymentFilter = awaitingPaymentFilter ?? new AwaitingPaymentFilterViewModel();

                decimal? notificationCharge;
                if (TryParseNotificationCharge(model.AwaitingPaymentFilter.NotificationCharge, out notificationCharge))
                {
                    model.AwaitingPaymentResult = await mediator.SendAsync(new GetAwaitingPaymentWorklist
                    {
                        NotificationNumber = model.AwaitingPaymentFilter.NotificationNumber,
                        Notifier = model.AwaitingPaymentFilter.Notifier,
                        NotificationCharge = notificationCharge,
                        PageNumber = page
                    });

                    model.AwaitingPaymentCount = model.AwaitingPaymentResult.AwaitingPaymentCount;
                }
                else
                {
                    // Nothing can match an amount that is not a number, so no search is made.
                    model.HasInvalidNotificationCharge = true;
                    model.AwaitingPaymentCount = await mediator.SendAsync(new GetAwaitingPaymentWorklistCount());
                }
            }
            else if (tab == WorklistTab.Import)
            {
                // Initialize import filter
                model.ImportFilter = importFilter ?? new ImportWorklistFilterViewModel();

                // Only apply default statuses on a genuine first page load (no prior submission).
                // Once the filter form has been submitted, respect the user's selection even if
                // they've unticked every status checkbox (which posts back as null/empty).
                if (!model.ImportFilter.HasSubmitted)
                {
                    model.ImportFilter.SelectedStatuses = DefaultImportStatuses;
                }

                // Load ONLY import data
                model.ImportResult = await mediator.SendAsync(new GetImportWorklist
                {
                    NotificationNumber = model.ImportFilter.NotificationNumber,
                    Officer = model.ImportFilter.Officer,
                    Statuses = model.ImportFilter.SelectedStatuses,
                    PageNumber = page
                });

                // Initialize empty export filter (but don't load data)
                model.ExportFilter = new ExportWorklistFilterViewModel();
                model.ExportResult = null;
            }
            else
            {
                // Initialize export filter
                model.ExportFilter = exportFilter ?? new ExportWorklistFilterViewModel();

                // Only apply default statuses on a genuine first page load (no prior submission).
                // Once the filter form has been submitted, respect the user's selection even if
                // they've unticked every status checkbox (which posts back as null/empty).
                if (!model.ExportFilter.HasSubmitted)
                {
                    model.ExportFilter.SelectedStatuses = DefaultExportStatuses;
                }
                
                // Load ONLY export data
                model.ExportResult = await mediator.SendAsync(new GetExportWorklist
                {
                    NotificationNumber = model.ExportFilter.NotificationNumber,
                    Officer = model.ExportFilter.Officer,
                    Statuses = model.ExportFilter.SelectedStatuses,
                    PageNumber = page
                });

                // Initialize empty import filter (but don't load data)
                model.ImportFilter = new ImportWorklistFilterViewModel();
                model.ImportResult = null;
            }

            if (model.ShowAwaitingPaymentTab && tab != WorklistTab.AwaitingPayment)
            {
                model.AwaitingPaymentCount = await mediator.SendAsync(new GetAwaitingPaymentWorklistCount());
            }

            ViewBag.CurrentTab = tab;

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Index(WorklistViewModel model, WorklistTab tab = WorklistTab.Export)
        {
            var routeValues = new RouteValueDictionary
            {
                { "tab", tab },
                { "page", 1 }
            };

            if (tab == WorklistTab.AwaitingPayment)
            {
                if (!string.IsNullOrWhiteSpace(model.AwaitingPaymentFilter.NotificationNumber))
                {
                    routeValues.Add("awaitingPaymentFilter.NotificationNumber", model.AwaitingPaymentFilter.NotificationNumber);
                }

                if (!string.IsNullOrWhiteSpace(model.AwaitingPaymentFilter.Notifier))
                {
                    routeValues.Add("awaitingPaymentFilter.Notifier", model.AwaitingPaymentFilter.Notifier);
                }

                if (!string.IsNullOrWhiteSpace(model.AwaitingPaymentFilter.NotificationCharge))
                {
                    routeValues.Add("awaitingPaymentFilter.NotificationCharge", model.AwaitingPaymentFilter.NotificationCharge);
                }
            }
            else if (tab == WorklistTab.Import)
            {
                // Mark that the filter form has been submitted so the GET action
                // doesn't reapply the default status filters.
                routeValues.Add("importFilter.HasSubmitted", true);

                if (!string.IsNullOrWhiteSpace(model.ImportFilter.NotificationNumber))
                {
                    routeValues.Add("importFilter.NotificationNumber", model.ImportFilter.NotificationNumber);
                }

                if (!string.IsNullOrWhiteSpace(model.ImportFilter.Officer))
                {
                    routeValues.Add("importFilter.Officer", model.ImportFilter.Officer);
                }

                if (model.ImportFilter.SelectedStatuses != null && model.ImportFilter.SelectedStatuses.Length > 0)
                {
                    for (int i = 0; i < model.ImportFilter.SelectedStatuses.Length; i++)
                    {
                        routeValues.Add(string.Format("importFilter.SelectedStatuses[{0}]", i), (int)model.ImportFilter.SelectedStatuses[i]);
                    }
                }
            }
            else
            {
                // Mark that the filter form has been submitted so the GET action
                // doesn't reapply the default status filters.
                routeValues.Add("exportFilter.HasSubmitted", true);

                if (!string.IsNullOrWhiteSpace(model.ExportFilter.NotificationNumber))
                {
                    routeValues.Add("exportFilter.NotificationNumber", model.ExportFilter.NotificationNumber);
                }

                if (!string.IsNullOrWhiteSpace(model.ExportFilter.Officer))
                {
                    routeValues.Add("exportFilter.Officer", model.ExportFilter.Officer);
                }

                if (model.ExportFilter.SelectedStatuses != null && model.ExportFilter.SelectedStatuses.Length > 0)
                {
                    for (int i = 0; i < model.ExportFilter.SelectedStatuses.Length; i++)
                    {
                        routeValues.Add(string.Format("exportFilter.SelectedStatuses[{0}]", i), (int)model.ExportFilter.SelectedStatuses[i]);
                    }
                }
            }

            return RedirectToAction("Index", routeValues);
        }

        private static bool TryParseNotificationCharge(string text, out decimal? notificationCharge)
        {
            notificationCharge = null;

            if (string.IsNullOrWhiteSpace(text))
            {
                return true;
            }

            decimal amount;
            if (!decimal.TryParse(text.Trim(), NumberStyles.Currency, CurrencyCulture, out amount)
                || amount != decimal.Round(amount, 2)
                || Math.Abs(amount) > MaximumNotificationCharge)
            {
                return false;
            }

            notificationCharge = amount;
            return true;
        }
    }
}