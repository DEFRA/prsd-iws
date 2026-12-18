namespace EA.Iws.RequestHandlers.Tests.Unit.NotificationAssessment
{
    using System;
    using System.Threading.Tasks;
    using Core.Notification;
    using Core.NotificationAssessment;
    using Domain;
    using Domain.NotificationAssessment;
    using FakeItEasy;
    using Prsd.Core.Domain;
    using RequestHandlers.NotificationAssessment;
    using Requests.NotificationAssessment;
    using TestHelpers.DomainFakes;
    using Xunit;

    public class GetAwaitingPaymentWorklistHandlerTests
    {
        private const int PageSize = 25;

        private readonly IAwaitingPaymentWorklistRepository worklistRepository;
        private readonly GetAwaitingPaymentWorklistHandler handler;
        private readonly GetAwaitingPaymentWorklistCountHandler countHandler;

        public GetAwaitingPaymentWorklistHandlerTests()
        {
            var userId = Guid.NewGuid();
            var userContext = A.Fake<IUserContext>();
            var internalUserRepository = A.Fake<IInternalUserRepository>();
            worklistRepository = A.Fake<IAwaitingPaymentWorklistRepository>();

            A.CallTo(() => userContext.UserId).Returns(userId);
            A.CallTo(() => internalUserRepository.GetByUserId(userId))
                .Returns(new TestableInternalUser { CompetentAuthority = UKCompetentAuthority.Scotland });

            A.CallTo(() => worklistRepository.GetByCompetentAuthority(
                A<UKCompetentAuthority>._, A<string>._, A<string>._, A<decimal?>._, A<int>._, A<int>._))
                .Returns(NoRows());

            handler = new GetAwaitingPaymentWorklistHandler(worklistRepository, internalUserRepository, userContext);
            countHandler = new GetAwaitingPaymentWorklistCountHandler(worklistRepository, internalUserRepository, userContext);
        }

        // The repository cannot report the unfiltered count when it returns no rows
        private static AwaitingPaymentWorklistQueryResult NoRows()
        {
            return new AwaitingPaymentWorklistQueryResult
            {
                PagedRows = new AwaitingPaymentWorklistTableData[0],
                TotalCount = 0,
                AwaitingPaymentCount = null,
                PageNumber = 1
            };
        }

        private static AwaitingPaymentWorklistQueryResult Rows(int totalCount, int awaitingPaymentCount, int pageNumber)
        {
            return new AwaitingPaymentWorklistQueryResult
            {
                PagedRows = new[] { new AwaitingPaymentWorklistTableData { NotificationNumber = "GB 0001 000001" } },
                TotalCount = totalCount,
                AwaitingPaymentCount = awaitingPaymentCount,
                PageNumber = pageNumber
            };
        }

        [Fact]
        public async Task HandleAsync_QueriesOnlyTheUsersCompetentAuthority()
        {
            await handler.HandleAsync(new GetAwaitingPaymentWorklist { PageNumber = 1 });

            A.CallTo(() => worklistRepository.GetByCompetentAuthority(
                UKCompetentAuthority.Scotland, null, null, null, 1, PageSize))
                .MustHaveHappenedOnceExactly();
            A.CallTo(() => worklistRepository.GetByCompetentAuthority(
                A<UKCompetentAuthority>.That.Not.IsEqualTo(UKCompetentAuthority.Scotland), A<string>._, A<string>._, A<decimal?>._, A<int>._, A<int>._))
                .MustNotHaveHappened();
        }

        [Fact]
        public async Task HandleAsync_ReturnsRowsAndPagingFromRepository()
        {
            var row = new AwaitingPaymentWorklistTableData
            {
                NotificationId = Guid.NewGuid(),
                IsImport = true,
                NotificationNumber = "GB 0001 000001",
                Notifier = "Exporter Ltd",
                DateSubmitted = new DateTimeOffset(2026, 1, 15, 10, 30, 0, TimeSpan.Zero),
                NotificationCharge = 1450m,
                AmountPaid = 0m
            };

            A.CallTo(() => worklistRepository.GetByCompetentAuthority(
                UKCompetentAuthority.Scotland, null, null, null, 2, PageSize))
                .Returns(new AwaitingPaymentWorklistQueryResult { PagedRows = new[] { row }, TotalCount = 26, AwaitingPaymentCount = 26, PageNumber = 2 });

            var result = await handler.HandleAsync(new GetAwaitingPaymentWorklist { PageNumber = 2 });

            Assert.Same(row, Assert.Single(result.Results));
            Assert.Equal(26, result.TotalCount);
            Assert.Equal(26, result.AwaitingPaymentCount);
            Assert.Equal(2, result.PageNumber);
            Assert.Equal(PageSize, result.PageSize);
        }

        [Fact]
        public async Task HandleAsync_PassesFiltersToRepository()
        {
            await handler.HandleAsync(new GetAwaitingPaymentWorklist
            {
                NotificationNumber = "GB 0001",
                Notifier = "Exporter",
                NotificationCharge = 1450.50m,
                PageNumber = 3
            });

            A.CallTo(() => worklistRepository.GetByCompetentAuthority(
                UKCompetentAuthority.Scotland, "GB 0001", "Exporter", 1450.50m, 3, PageSize))
                .MustHaveHappenedOnceExactly();
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public async Task HandleAsync_PageNumberBelowOne_UsesFirstPage(int pageNumber)
        {
            var result = await handler.HandleAsync(new GetAwaitingPaymentWorklist { PageNumber = pageNumber });

            Assert.Equal(1, result.PageNumber);
            A.CallTo(() => worklistRepository.GetByCompetentAuthority(
                UKCompetentAuthority.Scotland, null, null, null, 1, PageSize))
                .MustHaveHappenedOnceExactly();
        }

        [Fact]
        public async Task HandleAsync_PagePastTheEnd_ReturnsThePageTheRepositoryFellBackTo()
        {
            A.CallTo(() => worklistRepository.GetByCompetentAuthority(
                UKCompetentAuthority.Scotland, null, null, null, 3, PageSize))
                .Returns(Rows(totalCount: 50, awaitingPaymentCount: 50, pageNumber: 2));

            var result = await handler.HandleAsync(new GetAwaitingPaymentWorklist { PageNumber = 3 });

            Assert.Equal(2, result.PageNumber);
            Assert.Equal(50, result.TotalCount);
            Assert.Equal(50, result.AwaitingPaymentCount);
        }

        [Fact]
        public async Task HandleAsync_WithFilterAndMatches_UsesUnfilteredCountFromTheSameQuery()
        {
            A.CallTo(() => worklistRepository.GetByCompetentAuthority(
                UKCompetentAuthority.Scotland, "GB 0001", null, null, 1, PageSize))
                .Returns(Rows(totalCount: 3, awaitingPaymentCount: 40, pageNumber: 1));

            var result = await handler.HandleAsync(new GetAwaitingPaymentWorklist { NotificationNumber = "GB 0001", PageNumber = 1 });

            Assert.Equal(3, result.TotalCount);
            Assert.Equal(40, result.AwaitingPaymentCount);
            A.CallTo(() => worklistRepository.GetCountByCompetentAuthority(A<UKCompetentAuthority>._))
                .MustNotHaveHappened();
        }

        [Theory]
        [InlineData("GB 0001", null, null)]
        [InlineData(null, "Exporter", null)]
        [InlineData(null, null, "0")]
        public async Task HandleAsync_WithFilterAndNoMatches_StillReturnsUnfilteredCount(string notificationNumber, string notifier, string charge)
        {
            var notificationCharge = charge == null ? (decimal?)null : decimal.Parse(charge);
            A.CallTo(() => worklistRepository.GetCountByCompetentAuthority(UKCompetentAuthority.Scotland)).Returns(40);

            var result = await handler.HandleAsync(new GetAwaitingPaymentWorklist
            {
                NotificationNumber = notificationNumber,
                Notifier = notifier,
                NotificationCharge = notificationCharge,
                PageNumber = 1
            });

            Assert.Empty(result.Results);
            Assert.Equal(0, result.TotalCount);
            Assert.Equal(40, result.AwaitingPaymentCount);
        }

        [Fact]
        public async Task HandleAsync_NoFiltersAndNoRows_CountIsZeroWithoutASecondQuery()
        {
            var result = await handler.HandleAsync(new GetAwaitingPaymentWorklist { NotificationNumber = " ", Notifier = string.Empty, PageNumber = 1 });

            Assert.Equal(0, result.AwaitingPaymentCount);
            A.CallTo(() => worklistRepository.GetCountByCompetentAuthority(A<UKCompetentAuthority>._))
                .MustNotHaveHappened();
        }

        [Fact]
        public async Task CountHandler_ReturnsCountForTheUsersCompetentAuthority()
        {
            A.CallTo(() => worklistRepository.GetCountByCompetentAuthority(UKCompetentAuthority.Scotland)).Returns(12);

            var result = await countHandler.HandleAsync(new GetAwaitingPaymentWorklistCount());

            Assert.Equal(12, result);
            A.CallTo(() => worklistRepository.GetCountByCompetentAuthority(
                A<UKCompetentAuthority>.That.Not.IsEqualTo(UKCompetentAuthority.Scotland)))
                .MustNotHaveHappened();
        }
    }
}
