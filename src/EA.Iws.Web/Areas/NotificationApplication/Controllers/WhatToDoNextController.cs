namespace EA.Iws.Web.Areas.NotificationApplication.Controllers
{
    using System;
    using System.Linq;
    using System.Threading.Tasks;
    using System.Web.Mvc;
    using Core.Notification;
    using Infrastructure;
    using Prsd.Core;
    using Prsd.Core.Mediator;
    using Prsd.Core.Web.ApiClient;
    using Prsd.Core.Web.Mvc.Extensions;
    using Requests.Notification;
    using Requests.NotificationAssessment.Payment;
    using ViewModels.WhatToDoNext;

    [Authorize]
    [NotificationReadOnlyFilter]
    public class WhatToDoNextController : Controller
    {
        private readonly IMediator mediator;

        public WhatToDoNextController(IMediator mediator)
        {
            this.mediator = mediator;
        }

        [HttpGet]
        public async Task<ActionResult> Index(Guid id)
        {
            var response = await mediator.SendAsync(new GetWhatToDoNextDataForNotification(id));

            return View(response);
    }

        [HttpGet]
        public async Task<ActionResult> Print(Guid id)
        {
            var response = await mediator.SendAsync(new GetWhatToDoNextDataForNotification(id));

            return View(response);
        }

        [HttpGet]
        public async Task<ActionResult> ContractGuidance(Guid id)
        {
            var response = await mediator.SendAsync(new GetWhatToDoNextDataForNotification(id));

            return View(response);
        }

        [HttpGet]
        public async Task<ActionResult> PostageLabel(Guid id)
        {
            var response = await mediator.SendAsync(new GetWhatToDoNextDataForNotification(id));

            return View(response);
        }

        [HttpGet]
        public async Task<ActionResult> FinancialGuarantee(Guid id)
        {
            var response = await mediator.SendAsync(new GetWhatToDoNextDataForNotification(id));
            
            return View(response);
        }

        [HttpGet]
        public async Task<ActionResult> Payment(Guid id)
        {
            var response = await mediator.SendAsync(new GetWhatToDoNextPaymentDataForNotification(id));

            ViewBag.PaymentInProgress = TempData[PaymentInProgressKey] as bool? ?? false;

            return View(response);
        }

        [HttpGet]
        public ActionResult CardPaymentInformation(UKCompetentAuthority competentAuthority)
        {
            switch (competentAuthority)
            {
                case UKCompetentAuthority.England:
                    return PartialView("_EaCard");
                case UKCompetentAuthority.Scotland:
                    return PartialView("_SepaCard");
                case UKCompetentAuthority.Wales:
                    return PartialView("_NrwCard");
                default:
                    return new EmptyResult();
            }
        }

        [HttpGet]
        public async Task<ActionResult> GetPostageLabel(UKCompetentAuthority competentAuthority)
        {
            try
            {
                var response = await mediator.SendAsync(new GeneratePostageLabel(competentAuthority));

                var downloadName = "CompetentAuthorityPostageLabel" + SystemTime.UtcNow + ".pdf";

                return File(response, "application/pdf", downloadName);
            }
            catch (ApiBadRequestException ex)
            {
                this.HandleBadRequest(ex);
                if (ModelState.IsValid)
                {
                    throw;
                }
                return HttpNotFound();
            }
        }

        private const string PaymentInProgressKey = "GovUkPayPaymentInProgress";

        private static readonly string[] AllowedGovUkPayDomains = { "publicapi.payments.service.gov.uk", "card.payments.service.gov.uk" };

        private static bool IsValidGovUkPayUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return false;
            }

            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri))
            {
                return false;
            }

            return uri.Scheme == Uri.UriSchemeHttps &&
                   AllowedGovUkPayDomains.Any(domain => uri.Host.Equals(domain, StringComparison.OrdinalIgnoreCase));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> PayOnline(Guid id)
        {
            try
            {
                var response = await mediator.SendAsync(new CreateGovUkPayment(id));

                if (response.AlreadyPaid || response.PaymentInProgress)
                {
                    TempData[PaymentInProgressKey] = response.PaymentInProgress;

                    return RedirectToAction("Payment", new { id });
                }

                if (!IsValidGovUkPayUrl(response.NextUrl))
                {
                    throw new InvalidOperationException("GOV.UK Pay returned an unexpected redirect URL.");
                }

                return Redirect(response.NextUrl);
            }
            catch (ApiBadRequestException ex)
            {
                this.HandleBadRequest(ex);
                if (ModelState.IsValid)
                {
                    throw;
                }
                return RedirectToAction("Payment", new { id });
            }
        }

        [HttpGet]
        [IgnoreNotificationReadOnlyFilter]
        public async Task<ActionResult> PaymentReturn(string secureToken)
        {
            // The money may already have been taken, so the outcome must be recorded even if the
            // notification has stopped being editable since the user left for GOV.UK Pay.
            // The outcome is rendered here, from the payment session, so that the confirmation
            // page cannot be produced by editing a query string.
            var response = await mediator.SendAsync(new ProcessGovUkPaymentReturn(secureToken));

            var model = new PaymentResultViewModel
            {
                NotificationId = response.NotificationId,
                PaymentReference = response.PaymentReference,
                AmountPaid = response.Amount
            };

            return View(response.Success ? "PaymentSuccess" : "PaymentFailure", model);
        }
    }
}