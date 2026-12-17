namespace EA.Iws.Web.Tests.Unit.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Web;
    using System.Web.Mvc;
    using System.Web.Routing;
    using Areas.NotificationApplication.Controllers;
    using FakeItEasy;
    using Prsd.Core.Mediator;
    using Requests.Notification;
    using Web.Infrastructure;
    using Xunit;

    public class NotificationReadOnlyFilterTests
    {
        private readonly NotificationReadOnlyFilter filter;
        private readonly IMediator mediator;
        private readonly ActionDescriptor actionDescriptor;

        public NotificationReadOnlyFilterTests()
        {
            mediator = A.Fake<IMediator>();
            actionDescriptor = A.Fake<ActionDescriptor>();

            filter = new NotificationReadOnlyFilter { Mediator = mediator };
        }

        [Fact]
        public void NotificationCannotBeEdited_RedirectsToReadOnly()
        {
            A.CallTo(() => mediator.SendAsync(A<CanEditNotification>.Ignored)).Returns(false);
            var context = GetContext(new Dictionary<string, object> { { "id", Guid.NewGuid() } });

            filter.OnActionExecuting(context);

            var result = Assert.IsType<RedirectToRouteResult>(context.Result);
            Assert.Equal("ReadOnly", result.RouteValues["controller"]);
        }

        [Fact]
        public void NotificationCanBeEdited_LeavesResultUnset()
        {
            A.CallTo(() => mediator.SendAsync(A<CanEditNotification>.Ignored)).Returns(true);
            var context = GetContext(new Dictionary<string, object> { { "id", Guid.NewGuid() } });

            filter.OnActionExecuting(context);

            Assert.Null(context.Result);
        }

        [Fact]
        public void ActionMarkedToIgnoreFilter_RunsWithoutNotificationIdOrEditCheck()
        {
            A.CallTo(() => actionDescriptor.IsDefined(typeof(IgnoreNotificationReadOnlyFilterAttribute), true))
                .Returns(true);
            var context = GetContext(new Dictionary<string, object> { { "secureToken", "token" } });

            filter.OnActionExecuting(context);

            Assert.Null(context.Result);
            A.CallTo(() => mediator.SendAsync(A<CanEditNotification>.Ignored)).MustNotHaveHappened();
        }

        [Fact]
        public void PaymentReturnAction_IsMarkedToIgnoreFilter()
        {
            var action = typeof(WhatToDoNextController).GetMethod("PaymentReturn");

            Assert.NotNull(action);
            Assert.True(action.GetCustomAttributes(typeof(IgnoreNotificationReadOnlyFilterAttribute), true).Any());
        }

        private ActionExecutingContext GetContext(IDictionary<string, object> values)
        {
            var routeData = new RouteData();
            routeData.DataTokens["area"] = "NotificationApplication";

            var controller = A.Fake<Controller>();
            controller.ControllerContext = new ControllerContext(A.Fake<HttpContextBase>(), routeData, controller);
            controller.ValueProvider = new DictionaryValueProvider<object>(values, null);

            return new ActionExecutingContext
            {
                Controller = controller,
                RouteData = routeData,
                ActionDescriptor = actionDescriptor
            };
        }
    }
}
